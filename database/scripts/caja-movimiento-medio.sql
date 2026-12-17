-- =====================================================================
-- Caja: medio de pago en ingresos y egresos manuales (2026-11-02)
-- SOLO BASE DE DATOS. Es repetible: se puede ejecutar mas de una vez.
--
-- ORDEN DE EJECUCION: caja.sql -> caja-detalle.sql -> cambio-prenda.sql -> caja-nombre-usuario.sql
--                     -> ESTE SCRIPT (el ultimo; redefine funciones de los anteriores).
--   Si se vuelve a ejecutar alguno de los anteriores, volver a ejecutar este despues.
--
-- Reglas acordadas con el usuario:
--   * Cada ingreso/egreso guarda un medio de pago (tipo_pago). Por defecto EFECTIVO ('01'), asi que
--     los movimientos ya registrados quedan como efectivo.
--   * Solo los movimientos en EFECTIVO afectan el efectivo esperado y el arqueo. Los digitales
--     (Yape, Plin, tarjeta, transferencia) se registran y se ven por medio, pero no estan en el cajon.
--   * El selector va en ingresos Y egresos.
--   * El medio de un movimiento vigente se puede CORREGIR mientras su caja siga abierta (igual que la
--     anulacion). Se guarda quien y cuando lo cambio, y el medio original.
--   * En fn_caja_resumen, `ingresos` y `egresos` pasan a ser SOLO EFECTIVO (asi la formula
--     inicial + ventas efectivo + ingresos - egresos sigue cuadrando); los digitales salen en
--     `ingresos_digital` y `egresos_digital` (columnas nuevas al final).
--   * fn_caja_ventas_por_medio devuelve por medio: ventas (cantidad, total), ingresos y egresos.
--
-- Codigo de error: U0015 = operacion de caja invalida (el mensaje dice cual)
-- =====================================================================


-- ---------------------------------------------------------------------
-- 0) Requisitos
-- ---------------------------------------------------------------------
DO $$
BEGIN
    IF to_regprocedure('fn_usuario_nombre_corto(character varying)') IS NULL THEN
        RAISE EXCEPTION 'Falta fn_usuario_nombre_corto: ejecute primero Scripts\caja-nombre-usuario.sql';
    END IF;
    IF to_regclass('public.venta_cambio') IS NULL THEN
        RAISE EXCEPTION 'Falta la tabla venta_cambio: ejecute primero Scripts\cambio-prenda.sql';
    END IF;
END
$$;

DROP FUNCTION IF EXISTS fn_caja_resumen(BIGINT);
DROP FUNCTION IF EXISTS fn_caja_ventas_por_medio(BIGINT);
DROP FUNCTION IF EXISTS fn_caja_movimientos(BIGINT);
DROP FUNCTION IF EXISTS fn_caja_movimiento_registrar(CHAR, NUMERIC, VARCHAR, VARCHAR, TIMESTAMP);


-- ---------------------------------------------------------------------
-- 1) Columnas nuevas en caja_movimiento
-- ---------------------------------------------------------------------
ALTER TABLE public.caja_movimiento ADD COLUMN IF NOT EXISTS codtipopago        char(2)     NOT NULL DEFAULT '01';
ALTER TABLE public.caja_movimiento ADD COLUMN IF NOT EXISTS medio_original     char(2)     NULL;   -- solo si se corrigio
ALTER TABLE public.caja_movimiento ADD COLUMN IF NOT EXISTS usuario_medio      varchar(20) NULL;   -- quien lo corrigio
ALTER TABLE public.caja_movimiento ADD COLUMN IF NOT EXISTS fecha_medio        timestamp   NULL;   -- cuando

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_cm_tipopago') THEN
        ALTER TABLE public.caja_movimiento
            ADD CONSTRAINT fk_cm_tipopago FOREIGN KEY (codtipopago) REFERENCES public.tipo_pago (codigo);
    END IF;
END
$$;


-- ---------------------------------------------------------------------
-- 2) fn_caja_movimiento_registrar: ahora con medio de pago (ultimo parametro, por defecto '01')
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_movimiento_registrar(
    p_tipo        CHAR,
    p_monto       NUMERIC,
    p_concepto    VARCHAR,
    p_codusuario  VARCHAR,
    p_fecha       TIMESTAMP,
    p_codtipopago CHAR DEFAULT '01')
RETURNS BIGINT
LANGUAGE plpgsql
AS $function$
DECLARE
    v_idcaja   BIGINT;
    v_id       BIGINT;
    v_concepto VARCHAR := btrim(COALESCE(p_concepto, ''));
    v_medio    CHAR(2) := COALESCE(NULLIF(btrim(p_codtipopago), ''), '01');
BEGIN
    IF p_tipo IS NULL OR p_tipo NOT IN ('I', 'E') THEN
        RAISE EXCEPTION 'El tipo debe ser I (ingreso) o E (egreso)' USING ERRCODE = 'U0015';
    END IF;
    IF p_monto IS NULL OR round(p_monto, 2) <= 0 THEN
        RAISE EXCEPTION 'El monto debe ser mayor a cero' USING ERRCODE = 'U0015';
    END IF;
    IF v_concepto = '' THEN
        RAISE EXCEPTION 'Falta el concepto' USING ERRCODE = 'U0015';
    END IF;
    IF length(v_concepto) > 150 THEN
        RAISE EXCEPTION 'El concepto no puede pasar de 150 caracteres' USING ERRCODE = 'U0015';
    END IF;
    IF p_codusuario IS NULL OR btrim(p_codusuario) = '' THEN
        RAISE EXCEPTION 'Falta el usuario' USING ERRCODE = 'U0015';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM tipo_pago t WHERE t.codigo = v_medio AND t.estado = '1') THEN
        RAISE EXCEPTION 'El medio de pago no existe o esta deshabilitado' USING ERRCODE = 'U0015';
    END IF;

    SELECT s.idcaja INTO v_idcaja FROM caja_sesion s WHERE s.estado = 'A';
    IF v_idcaja IS NULL THEN
        RAISE EXCEPTION 'No hay una caja abierta' USING ERRCODE = 'U0015';
    END IF;

    INSERT INTO caja_movimiento (idcaja, tipo, monto, concepto, fecha, codusuario, codtipopago)
    VALUES (v_idcaja, p_tipo, round(p_monto, 2), v_concepto, p_fecha, p_codusuario, v_medio)
    RETURNING idmovimiento INTO v_id;

    RETURN v_id;
END;
$function$;


-- ---------------------------------------------------------------------
-- 3) fn_caja_movimiento_cambiar_medio: corrige el medio de un movimiento VIGENTE de la caja ABIERTA.
--    Guarda el medio original (la primera vez), quien lo cambio y cuando.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_movimiento_cambiar_medio(
    p_idmovimiento BIGINT,
    p_codtipopago  CHAR,
    p_codusuario   VARCHAR,
    p_fecha        TIMESTAMP)
RETURNS VOID
LANGUAGE plpgsql
AS $function$
DECLARE
    v_mov    caja_movimiento%ROWTYPE;
    v_estado CHAR(1);
    v_medio  CHAR(2) := btrim(COALESCE(p_codtipopago, ''));
BEGIN
    IF p_codusuario IS NULL OR btrim(p_codusuario) = '' THEN
        RAISE EXCEPTION 'Falta el usuario' USING ERRCODE = 'U0015';
    END IF;
    IF v_medio = '' OR NOT EXISTS (SELECT 1 FROM tipo_pago t WHERE t.codigo = v_medio AND t.estado = '1') THEN
        RAISE EXCEPTION 'El medio de pago no existe o esta deshabilitado' USING ERRCODE = 'U0015';
    END IF;

    SELECT m.* INTO v_mov FROM caja_movimiento m WHERE m.idmovimiento = p_idmovimiento FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'El movimiento no existe' USING ERRCODE = 'U0015';
    END IF;
    IF v_mov.estado = 'A' THEN
        RAISE EXCEPTION 'El movimiento esta anulado: no se puede cambiar su medio' USING ERRCODE = 'U0015';
    END IF;

    SELECT s.estado INTO v_estado FROM caja_sesion s WHERE s.idcaja = v_mov.idcaja;
    IF v_estado <> 'A' THEN
        RAISE EXCEPTION 'La caja de este movimiento ya esta cerrada' USING ERRCODE = 'U0015';
    END IF;

    IF v_mov.codtipopago = v_medio THEN
        RAISE EXCEPTION 'El movimiento ya tiene ese medio de pago' USING ERRCODE = 'U0015';
    END IF;

    UPDATE caja_movimiento
       SET medio_original = COALESCE(medio_original, codtipopago),
           codtipopago    = v_medio,
           usuario_medio  = p_codusuario,
           fecha_medio    = p_fecha
     WHERE idmovimiento = p_idmovimiento;
END;
$function$;


-- ---------------------------------------------------------------------
-- 4) fn_caja_resumen: igual que la de cambio-prenda.sql, pero ingresos/egresos = solo EFECTIVO y
--    dos columnas nuevas al final con los digitales.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_resumen(p_idcaja BIGINT)
RETURNS TABLE (
    idcaja                BIGINT,
    estado                CHAR(1),
    monto_inicial         NUMERIC,
    ventas_efectivo       NUMERIC,
    total_ventas          NUMERIC,
    cantidad_ventas       BIGINT,
    ingresos              NUMERIC,
    egresos               NUMERIC,
    efectivo_esperado     NUMERIC,
    anuladas_cantidad     BIGINT,
    anuladas_monto        NUMERIC,
    devoluciones_cantidad BIGINT,
    devoluciones_monto    NUMERIC,
    devoluciones_efectivo NUMERIC,
    cambios_cantidad      BIGINT,
    cambios_monto         NUMERIC,
    ingresos_digital      NUMERIC,
    egresos_digital       NUMERIC
)
LANGUAGE sql
AS $function$
    SELECT c.idcaja,
           c.estado,
           c.monto_inicial,
           COALESCE(v.ventas_efectivo, 0)  + COALESCE(k.cambios_efectivo, 0),
           COALESCE(v.total_ventas, 0)     + COALESCE(k.cambios_monto, 0),
           COALESCE(v.cantidad_ventas, 0)  + COALESCE(k.cambios_cantidad, 0),
           COALESCE(m.ingresos, 0),
           COALESCE(m.egresos, 0),
           c.monto_inicial + COALESCE(v.ventas_efectivo, 0) + COALESCE(k.cambios_efectivo, 0)
                           + COALESCE(m.ingresos, 0) - COALESCE(m.egresos, 0),
           COALESCE(v.anuladas_cantidad, 0),
           COALESCE(v.anuladas_monto, 0),
           COALESCE(v.devoluciones_cantidad, 0),
           COALESCE(v.devoluciones_monto, 0),
           COALESCE(v.devoluciones_efectivo, 0),
           COALESCE(k.cambios_cantidad, 0),
           COALESCE(k.cambios_monto, 0),
           COALESCE(m.ingresos_digital, 0),
           COALESCE(m.egresos_digital, 0)
      FROM caja_sesion c
      LEFT JOIN LATERAL (
            SELECT sum(d.total) FILTER (WHERE d.codtipopago = '01' AND d.estado = 'E'
                                          OR (d.codtipopago = '01' AND d.estado = 'A'
                                              AND c.fecha_cierre IS NOT NULL AND d.fecha_anulacion > c.fecha_cierre))
                                                                         AS ventas_efectivo,
                   sum(d.total) FILTER (WHERE d.estado = 'E'
                                          OR (c.fecha_cierre IS NOT NULL AND d.fecha_anulacion > c.fecha_cierre))
                                                                         AS total_ventas,
                   count(*)     FILTER (WHERE d.estado = 'E'
                                          OR (c.fecha_cierre IS NOT NULL AND d.fecha_anulacion > c.fecha_cierre))
                                                                         AS cantidad_ventas,
                   count(*)     FILTER (WHERE d.estado = 'A' AND c.fecha_cierre IS NOT NULL
                                          AND d.fecha_anulacion > c.fecha_cierre)
                                                                         AS anuladas_cantidad,
                   sum(d.total) FILTER (WHERE d.estado = 'A' AND c.fecha_cierre IS NOT NULL
                                          AND d.fecha_anulacion > c.fecha_cierre)
                                                                         AS anuladas_monto,
                   count(*)     FILTER (WHERE d.estado = 'A'
                                          AND (c.fecha_cierre IS NULL OR d.fecha_anulacion <= c.fecha_cierre))
                                                                         AS devoluciones_cantidad,
                   sum(d.total) FILTER (WHERE d.estado = 'A'
                                          AND (c.fecha_cierre IS NULL OR d.fecha_anulacion <= c.fecha_cierre))
                                                                         AS devoluciones_monto,
                   sum(d.total) FILTER (WHERE d.estado = 'A' AND d.codtipopago = '01'
                                          AND (c.fecha_cierre IS NULL OR d.fecha_anulacion <= c.fecha_cierre))
                                                                         AS devoluciones_efectivo
              FROM documento_venta_cabecera d
             WHERE d.fecharegistro >= c.fecha_apertura
               AND (c.fecha_cierre IS NULL OR d.fecharegistro <= c.fecha_cierre)
           ) v ON TRUE
      LEFT JOIN LATERAL (
            SELECT sum(vc.diferencia) FILTER (WHERE vc.codtipopago = '01') AS cambios_efectivo,
                   sum(vc.diferencia)                                      AS cambios_monto,
                   count(*)                                                AS cambios_cantidad
              FROM venta_cambio vc
             WHERE vc.idcaja = c.idcaja
           ) k ON TRUE
      LEFT JOIN LATERAL (
            SELECT sum(mm.monto) FILTER (WHERE mm.tipo = 'I' AND mm.codtipopago = '01')  AS ingresos,
                   sum(mm.monto) FILTER (WHERE mm.tipo = 'E' AND mm.codtipopago = '01')  AS egresos,
                   sum(mm.monto) FILTER (WHERE mm.tipo = 'I' AND mm.codtipopago <> '01') AS ingresos_digital,
                   sum(mm.monto) FILTER (WHERE mm.tipo = 'E' AND mm.codtipopago <> '01') AS egresos_digital
              FROM caja_movimiento mm
             WHERE mm.idcaja = c.idcaja AND mm.estado = 'E'
           ) m ON TRUE
     WHERE c.idcaja = p_idcaja;
$function$;


-- ---------------------------------------------------------------------
-- 5) fn_caja_ventas_por_medio: por medio, las ventas (cantidad y total, incluye la diferencia de los
--    cambios, como antes) y los ingresos y egresos manuales vigentes. Un medio que solo tiene
--    ingresos/egresos tambien aparece (con cantidad y total en 0).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_ventas_por_medio(p_idcaja BIGINT)
RETURNS TABLE (
    codtipopago VARCHAR,
    descripcion VARCHAR,
    cantidad    BIGINT,
    total       NUMERIC,
    ingresos    NUMERIC,
    egresos     NUMERIC
)
LANGUAGE sql
AS $function$
    SELECT x.codtipopago::VARCHAR,
           tp.descripcion::VARCHAR,
           sum(x.cantidad)::BIGINT,
           sum(x.total),
           sum(x.ingresos),
           sum(x.egresos)
      FROM (
            SELECT d.codtipopago::CHAR(2) AS codtipopago, count(*) AS cantidad, sum(d.total) AS total,
                   0::NUMERIC AS ingresos, 0::NUMERIC AS egresos
              FROM caja_sesion c
              JOIN documento_venta_cabecera d
                ON d.fecharegistro >= c.fecha_apertura
               AND (c.fecha_cierre IS NULL OR d.fecharegistro <= c.fecha_cierre)
               AND (d.estado = 'E'
                    OR (c.fecha_cierre IS NOT NULL AND d.fecha_anulacion > c.fecha_cierre))
             WHERE c.idcaja = p_idcaja
             GROUP BY d.codtipopago
            UNION ALL
            SELECT vc.codtipopago::CHAR(2), count(*), sum(vc.diferencia), 0::NUMERIC, 0::NUMERIC
              FROM venta_cambio vc
             WHERE vc.idcaja = p_idcaja
             GROUP BY vc.codtipopago
            UNION ALL
            SELECT mm.codtipopago::CHAR(2), 0::BIGINT, 0::NUMERIC,
                   COALESCE(sum(mm.monto) FILTER (WHERE mm.tipo = 'I'), 0),
                   COALESCE(sum(mm.monto) FILTER (WHERE mm.tipo = 'E'), 0)
              FROM caja_movimiento mm
             WHERE mm.idcaja = p_idcaja AND mm.estado = 'E'
             GROUP BY mm.codtipopago
           ) x
      JOIN tipo_pago tp ON tp.codigo = x.codtipopago
     GROUP BY x.codtipopago, tp.descripcion
     ORDER BY x.codtipopago;
$function$;


-- ---------------------------------------------------------------------
-- 6) fn_caja_movimientos: igual que la de caja-nombre-usuario.sql (usuario con nombre) mas el medio:
--    codtipopago, medio_descripcion y medio_corregido (true si se cambio el medio original).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_movimientos(p_idcaja BIGINT)
RETURNS TABLE (
    idmovimiento      BIGINT,
    tipo              CHAR(1),
    monto             NUMERIC,
    concepto          VARCHAR,
    fecha             TIMESTAMP,
    codusuario        VARCHAR,
    estado            CHAR(1),
    motivo_anulacion  VARCHAR,
    codtipopago       VARCHAR,
    medio_descripcion VARCHAR,
    medio_corregido   BOOLEAN
)
LANGUAGE sql
AS $function$
    SELECT m.idmovimiento, m.tipo, m.monto, m.concepto::VARCHAR, m.fecha,
           fn_usuario_nombre_corto(m.codusuario::VARCHAR), m.estado, m.motivo_anulacion::VARCHAR,
           m.codtipopago::VARCHAR, tp.descripcion::VARCHAR, (m.medio_original IS NOT NULL)
      FROM caja_movimiento m
      JOIN tipo_pago tp ON tp.codigo = m.codtipopago
     WHERE m.idcaja = p_idcaja
     ORDER BY m.fecha, m.idmovimiento;
$function$;


-- =====================================================================
-- PRUEBAS (una por una; usar un usuario que exista, ej. 12345678; abrir una caja antes)
-- =====================================================================
-- SELECT fn_caja_abrir(100, '12345678', localtimestamp);
-- SELECT fn_caja_movimiento_registrar('I', 20, 'Sencillo', '12345678', localtimestamp);                 -- efectivo (por defecto)
-- SELECT fn_caja_movimiento_registrar('I', 50, 'Adelanto cliente', '12345678', localtimestamp, '02');   -- Yape
-- SELECT fn_caja_movimiento_registrar('E', 30, 'Flete', '12345678', localtimestamp, '02');              -- egreso por Yape
-- SELECT fn_caja_movimiento_registrar('E', 5, 'Prueba', '12345678', localtimestamp, '99');              -- debe fallar: medio inexistente
-- SELECT * FROM fn_caja_movimientos(fn_caja_actual());
-- SELECT * FROM fn_caja_resumen(fn_caja_actual());          -- esperado = 100 + ventas efectivo + 20 (los de Yape NO suman)
-- SELECT * FROM fn_caja_ventas_por_medio(fn_caja_actual()); -- Yape: ingresos 50, egresos 30
-- SELECT fn_caja_movimiento_cambiar_medio(2, '01', '12345678', localtimestamp);   -- el ingreso de Yape pasa a efectivo: el esperado sube 50
-- SELECT fn_caja_movimiento_cambiar_medio(2, '01', '12345678', localtimestamp);   -- debe fallar: ya tiene ese medio
-- SELECT idmovimiento, codtipopago, medio_original, usuario_medio, fecha_medio FROM caja_movimiento ORDER BY 1;
