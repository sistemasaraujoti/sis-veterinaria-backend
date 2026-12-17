-- =====================================================================
-- Caja: apertura/cierre, ingresos y egresos, resumen por medio de pago (2026-10-28)
-- SOLO BASE DE DATOS. Es repetible: se puede ejecutar mas de una vez.
-- Requiere: documento_venta_cabecera (ventas-tablas.sql), tipo_pago (tipo-pago-tabla.sql),
--           anulacion de ventas (sunat-baja.sql) y las tablas menu / usuario_perfil.
--
-- Decisiones (acordadas con el usuario):
--   * Una sola caja para todos los usuarios; solo puede haber UNA abierta a la vez.
--   * Una venta pertenece a la caja por su fecharegistro (fecha y hora reales del registro, hora
--     de Peru), NO por fecha_emision (puede ser de dias anteriores).
--   * Vender sin caja abierta NO se bloquea (solo habra un aviso en el front); esas ventas no
--     entran a ninguna caja (las hechas entre un cierre y la siguiente apertura tampoco).
--   * Efectivo esperado = monto inicial + ventas en EFECTIVO + ingresos - egresos.
--     Se suma el TOTAL de la venta (el vuelto no se queda en la caja). Efectivo = tipo_pago '01'.
--   * Ventas anuladas ANTES del cierre no cuentan. Una venta anulada DESPUES del cierre no corrige
--     el cierre (queda tal como se cerro): se informa aparte (anuladas_cantidad / anuladas_monto)
--     para mostrarla en el historial como observacion.
--   * Ingresos/egresos no se borran: se anulan con motivo, y solo mientras la caja sigue abierta.
--   * Si al cerrar hay diferencia entre lo contado y lo esperado, la observacion es obligatoria.
--   * ORDEN DE EJECUCION: caja.sql, luego cambio-prenda.sql, que vuelve a crear fn_caja_resumen y
--     fn_caja_ventas_por_medio para sumar la diferencia cobrada en los cambios de prenda (venta_cambio).
--     Si se ejecuta caja.sql de nuevo, hay que ejecutar cambio-prenda.sql despues.
--
-- Codigo de error (ERRCODE) que el backend debera capturar:
--   U0015 = operacion de caja invalida (el mensaje dice cual)
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) Caja (una fila por apertura)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS public.caja_sesion
(
    idcaja              bigint GENERATED ALWAYS AS IDENTITY,

    -- Apertura
    monto_inicial       numeric(12,2) NOT NULL,
    fecha_apertura      timestamp     NOT NULL,
    usuario_apertura    varchar(20)   NOT NULL,

    -- Estado: 'A' abierta, 'C' cerrada
    estado              char(1)       NOT NULL DEFAULT 'A',

    -- Cierre (foto de lo que el sistema esperaba al cerrar)
    fecha_cierre        timestamp     NULL,
    usuario_cierre      varchar(20)   NULL,
    efectivo_esperado   numeric(12,2) NULL,
    efectivo_contado    numeric(12,2) NULL,
    diferencia          numeric(12,2) NULL,   -- contado - esperado (negativo = falta plata)
    observacion_cierre  varchar(250)  NULL,

    -- Control (igual que las otras tablas)
    fecharegistro       timestamp     NULL DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion   timestamp     NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_caja_sesion PRIMARY KEY (idcaja),
    CONSTRAINT ck_caja_estado CHECK (estado IN ('A', 'C')),
    CONSTRAINT ck_caja_inicial CHECK (monto_inicial >= 0),
    CONSTRAINT ck_caja_cierre CHECK (
        estado = 'A'
        OR (fecha_cierre IS NOT NULL AND usuario_cierre IS NOT NULL AND efectivo_esperado IS NOT NULL
            AND efectivo_contado IS NOT NULL AND diferencia IS NOT NULL
            AND fecha_cierre >= fecha_apertura))
);

-- Solo una caja abierta a la vez
CREATE UNIQUE INDEX IF NOT EXISTS ux_caja_abierta ON public.caja_sesion (estado) WHERE estado = 'A';
CREATE INDEX IF NOT EXISTS ix_caja_fecha_apertura ON public.caja_sesion (fecha_apertura);


-- ---------------------------------------------------------------------
-- 2) Ingresos y egresos manuales
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS public.caja_movimiento
(
    idmovimiento        bigint GENERATED ALWAYS AS IDENTITY,
    idcaja              bigint        NOT NULL,

    tipo                char(1)       NOT NULL,   -- 'I' ingreso, 'E' egreso
    monto               numeric(12,2) NOT NULL,
    concepto            varchar(150)  NOT NULL,
    fecha               timestamp     NOT NULL,
    codusuario          varchar(20)   NOT NULL,

    -- Estado: 'E' vigente, 'A' anulado
    estado              char(1)       NOT NULL DEFAULT 'E',
    fecha_anulacion     timestamp     NULL,
    usuario_anulacion   varchar(20)   NULL,
    motivo_anulacion    varchar(250)  NULL,

    CONSTRAINT pk_caja_movimiento PRIMARY KEY (idmovimiento),
    CONSTRAINT fk_cm_caja FOREIGN KEY (idcaja) REFERENCES public.caja_sesion (idcaja),
    CONSTRAINT ck_cm_tipo   CHECK (tipo IN ('I', 'E')),
    CONSTRAINT ck_cm_monto  CHECK (monto > 0),
    CONSTRAINT ck_cm_estado CHECK (estado IN ('E', 'A')),
    CONSTRAINT ck_cm_anulacion CHECK (
        estado = 'E'
        OR (fecha_anulacion IS NOT NULL AND usuario_anulacion IS NOT NULL AND motivo_anulacion IS NOT NULL))
);

CREATE INDEX IF NOT EXISTS ix_cm_caja ON public.caja_movimiento (idcaja);


-- ---------------------------------------------------------------------
-- 3) fn_caja_actual: id de la caja abierta (NULL si no hay)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_actual()
RETURNS BIGINT
LANGUAGE sql
AS $function$
    SELECT s.idcaja FROM caja_sesion s WHERE s.estado = 'A';
$function$;


-- ---------------------------------------------------------------------
-- 4) fn_caja_abrir: abre la caja con el monto inicial. Devuelve el idcaja.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_abrir(
    p_monto_inicial NUMERIC,
    p_codusuario    VARCHAR,
    p_fecha         TIMESTAMP)
RETURNS BIGINT
LANGUAGE plpgsql
AS $function$
DECLARE
    v_idcaja BIGINT;
BEGIN
    IF p_monto_inicial IS NULL OR p_monto_inicial < 0 THEN
        RAISE EXCEPTION 'El monto inicial no puede ser negativo' USING ERRCODE = 'U0015';
    END IF;
    IF p_codusuario IS NULL OR btrim(p_codusuario) = '' THEN
        RAISE EXCEPTION 'Falta el usuario que abre la caja' USING ERRCODE = 'U0015';
    END IF;
    IF EXISTS (SELECT 1 FROM caja_sesion s WHERE s.estado = 'A') THEN
        RAISE EXCEPTION 'Ya hay una caja abierta' USING ERRCODE = 'U0015';
    END IF;

    BEGIN
        INSERT INTO caja_sesion (monto_inicial, fecha_apertura, usuario_apertura, fecharegistro, fechamodificacion)
        VALUES (round(p_monto_inicial, 2), p_fecha, p_codusuario, p_fecha, p_fecha)
        RETURNING idcaja INTO v_idcaja;
    EXCEPTION WHEN unique_violation THEN
        -- dos aperturas casi simultaneas: gana la primera
        RAISE EXCEPTION 'Ya hay una caja abierta' USING ERRCODE = 'U0015';
    END;

    RETURN v_idcaja;
END;
$function$;


-- ---------------------------------------------------------------------
-- 5) fn_caja_movimiento_registrar: ingreso ('I') o egreso ('E') en la caja abierta.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_movimiento_registrar(
    p_tipo       CHAR,
    p_monto      NUMERIC,
    p_concepto   VARCHAR,
    p_codusuario VARCHAR,
    p_fecha      TIMESTAMP)
RETURNS BIGINT
LANGUAGE plpgsql
AS $function$
DECLARE
    v_idcaja BIGINT;
    v_id     BIGINT;
    v_concepto VARCHAR := btrim(COALESCE(p_concepto, ''));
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

    SELECT s.idcaja INTO v_idcaja FROM caja_sesion s WHERE s.estado = 'A';
    IF v_idcaja IS NULL THEN
        RAISE EXCEPTION 'No hay una caja abierta' USING ERRCODE = 'U0015';
    END IF;

    INSERT INTO caja_movimiento (idcaja, tipo, monto, concepto, fecha, codusuario)
    VALUES (v_idcaja, p_tipo, round(p_monto, 2), v_concepto, p_fecha, p_codusuario)
    RETURNING idmovimiento INTO v_id;

    RETURN v_id;
END;
$function$;


-- ---------------------------------------------------------------------
-- 6) fn_caja_movimiento_anular: anula un ingreso/egreso (solo si su caja sigue abierta).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_movimiento_anular(
    p_idmovimiento BIGINT,
    p_motivo       VARCHAR,
    p_codusuario   VARCHAR,
    p_fecha        TIMESTAMP)
RETURNS VOID
LANGUAGE plpgsql
AS $function$
DECLARE
    v_mov    caja_movimiento%ROWTYPE;
    v_estado CHAR(1);
    v_motivo VARCHAR := btrim(COALESCE(p_motivo, ''));
BEGIN
    IF v_motivo = '' THEN
        RAISE EXCEPTION 'Falta el motivo de la anulacion' USING ERRCODE = 'U0015';
    END IF;
    IF length(v_motivo) > 250 THEN
        RAISE EXCEPTION 'El motivo no puede pasar de 250 caracteres' USING ERRCODE = 'U0015';
    END IF;
    IF p_codusuario IS NULL OR btrim(p_codusuario) = '' THEN
        RAISE EXCEPTION 'Falta el usuario' USING ERRCODE = 'U0015';
    END IF;

    SELECT m.* INTO v_mov FROM caja_movimiento m WHERE m.idmovimiento = p_idmovimiento FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'El movimiento no existe' USING ERRCODE = 'U0015';
    END IF;
    IF v_mov.estado = 'A' THEN
        RAISE EXCEPTION 'El movimiento ya esta anulado' USING ERRCODE = 'U0015';
    END IF;

    SELECT s.estado INTO v_estado FROM caja_sesion s WHERE s.idcaja = v_mov.idcaja;
    IF v_estado <> 'A' THEN
        RAISE EXCEPTION 'La caja de este movimiento ya esta cerrada' USING ERRCODE = 'U0015';
    END IF;

    UPDATE caja_movimiento
       SET estado            = 'A',
           fecha_anulacion   = p_fecha,
           usuario_anulacion = p_codusuario,
           motivo_anulacion  = v_motivo
     WHERE idmovimiento = p_idmovimiento;
END;
$function$;


-- ---------------------------------------------------------------------
-- 7) fn_caja_resumen: totales de una caja (abierta o cerrada).
--    Ventas de la caja = las registradas (fecharegistro) entre la apertura y el cierre
--    (o hasta ahora si sigue abierta). Cuentan las vigentes y, en una caja ya cerrada, tambien
--    las anuladas DESPUES del cierre (asi el cierre queda como se hizo); estas ultimas se
--    informan ademas en anuladas_cantidad / anuladas_monto.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS fn_caja_resumen(BIGINT);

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
    devoluciones_efectivo NUMERIC
)
LANGUAGE sql
AS $function$
    SELECT c.idcaja,
           c.estado,
           c.monto_inicial,
           COALESCE(v.ventas_efectivo, 0),
           COALESCE(v.total_ventas, 0),
           COALESCE(v.cantidad_ventas, 0),
           COALESCE(m.ingresos, 0),
           COALESCE(m.egresos, 0),
           c.monto_inicial + COALESCE(v.ventas_efectivo, 0) + COALESCE(m.ingresos, 0) - COALESCE(m.egresos, 0),
           COALESCE(v.anuladas_cantidad, 0),
           COALESCE(v.anuladas_monto, 0),
           COALESCE(v.devoluciones_cantidad, 0),
           COALESCE(v.devoluciones_monto, 0),
           COALESCE(v.devoluciones_efectivo, 0)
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
            SELECT sum(mm.monto) FILTER (WHERE mm.tipo = 'I') AS ingresos,
                   sum(mm.monto) FILTER (WHERE mm.tipo = 'E') AS egresos
              FROM caja_movimiento mm
             WHERE mm.idcaja = c.idcaja AND mm.estado = 'E'
           ) m ON TRUE
     WHERE c.idcaja = p_idcaja;
$function$;


-- ---------------------------------------------------------------------
-- 8) fn_caja_ventas_por_medio: ventas de la caja agrupadas por medio de pago (mismas reglas).
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS fn_caja_ventas_por_medio(BIGINT);

CREATE OR REPLACE FUNCTION fn_caja_ventas_por_medio(p_idcaja BIGINT)
RETURNS TABLE (
    codtipopago VARCHAR,
    descripcion VARCHAR,
    cantidad    BIGINT,
    total       NUMERIC
)
LANGUAGE sql
AS $function$
    SELECT d.codtipopago::VARCHAR,
           tp.descripcion::VARCHAR,
           count(*),
           sum(d.total)
      FROM caja_sesion c
      JOIN documento_venta_cabecera d
        ON d.fecharegistro >= c.fecha_apertura
       AND (c.fecha_cierre IS NULL OR d.fecharegistro <= c.fecha_cierre)
       AND (d.estado = 'E'
            OR (c.fecha_cierre IS NOT NULL AND d.fecha_anulacion > c.fecha_cierre))
      JOIN tipo_pago tp ON tp.codigo = d.codtipopago
     WHERE c.idcaja = p_idcaja
     GROUP BY d.codtipopago, tp.descripcion
     ORDER BY d.codtipopago;
$function$;


-- ---------------------------------------------------------------------
-- 9) fn_caja_movimientos: ingresos/egresos de una caja (incluye anulados).
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS fn_caja_movimientos(BIGINT);

CREATE OR REPLACE FUNCTION fn_caja_movimientos(p_idcaja BIGINT)
RETURNS TABLE (
    idmovimiento     BIGINT,
    tipo             CHAR(1),
    monto            NUMERIC,
    concepto         VARCHAR,
    fecha            TIMESTAMP,
    codusuario       VARCHAR,
    estado           CHAR(1),
    motivo_anulacion VARCHAR
)
LANGUAGE sql
AS $function$
    SELECT m.idmovimiento, m.tipo, m.monto, m.concepto::VARCHAR, m.fecha,
           m.codusuario::VARCHAR, m.estado, m.motivo_anulacion::VARCHAR
      FROM caja_movimiento m
     WHERE m.idcaja = p_idcaja
     ORDER BY m.fecha, m.idmovimiento;
$function$;


-- ---------------------------------------------------------------------
-- 10) fn_caja_cerrar: cierra la caja con el efectivo contado. Guarda la foto del cierre.
--     Si hay diferencia, la observacion es obligatoria.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_cerrar(
    p_idcaja           BIGINT,
    p_efectivo_contado NUMERIC,
    p_observacion      VARCHAR,
    p_codusuario       VARCHAR,
    p_fecha            TIMESTAMP)
RETURNS TABLE (
    efectivo_esperado NUMERIC,
    efectivo_contado  NUMERIC,
    diferencia        NUMERIC
)
LANGUAGE plpgsql
AS $function$
DECLARE
    v_estado   CHAR(1);
    v_esperado NUMERIC;
    v_contado  NUMERIC;
    v_dif      NUMERIC;
    v_obs      VARCHAR := NULLIF(btrim(COALESCE(p_observacion, '')), '');
BEGIN
    IF p_efectivo_contado IS NULL OR p_efectivo_contado < 0 THEN
        RAISE EXCEPTION 'El efectivo contado no puede ser negativo' USING ERRCODE = 'U0015';
    END IF;
    IF p_codusuario IS NULL OR btrim(p_codusuario) = '' THEN
        RAISE EXCEPTION 'Falta el usuario que cierra la caja' USING ERRCODE = 'U0015';
    END IF;
    IF v_obs IS NOT NULL AND length(v_obs) > 250 THEN
        RAISE EXCEPTION 'La observacion no puede pasar de 250 caracteres' USING ERRCODE = 'U0015';
    END IF;

    SELECT s.estado INTO v_estado FROM caja_sesion s WHERE s.idcaja = p_idcaja FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La caja no existe' USING ERRCODE = 'U0015';
    END IF;
    IF v_estado <> 'A' THEN
        RAISE EXCEPTION 'La caja ya esta cerrada' USING ERRCODE = 'U0015';
    END IF;

    SELECT r.efectivo_esperado INTO v_esperado FROM fn_caja_resumen(p_idcaja) r;
    v_contado := round(p_efectivo_contado, 2);
    v_dif     := v_contado - v_esperado;

    IF v_dif <> 0 AND v_obs IS NULL THEN
        RAISE EXCEPTION 'Hay una diferencia de %: indique el motivo en la observacion', v_dif
            USING ERRCODE = 'U0015';
    END IF;

    UPDATE caja_sesion
       SET estado             = 'C',
           fecha_cierre       = p_fecha,
           usuario_cierre     = p_codusuario,
           efectivo_esperado  = v_esperado,
           efectivo_contado   = v_contado,
           diferencia         = v_dif,
           observacion_cierre = v_obs,
           fechamodificacion  = p_fecha
     WHERE idcaja = p_idcaja;

    RETURN QUERY SELECT v_esperado, v_contado, v_dif;
END;
$function$;


-- ---------------------------------------------------------------------
-- 11) fn_caja_listar: historial de cajas (por fecha de apertura) con su foto de cierre y las
--     ventas anuladas despues del cierre. Siempre se filtra por fechas.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS fn_caja_listar(DATE, DATE);

CREATE OR REPLACE FUNCTION fn_caja_listar(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    idcaja                BIGINT,
    estado                CHAR(1),
    fecha_apertura        TIMESTAMP,
    usuario_apertura      VARCHAR,
    monto_inicial         NUMERIC,
    fecha_cierre          TIMESTAMP,
    usuario_cierre        VARCHAR,
    total_ventas          NUMERIC,
    ventas_efectivo       NUMERIC,
    ingresos              NUMERIC,
    egresos               NUMERIC,
    efectivo_esperado     NUMERIC,
    efectivo_contado      NUMERIC,
    diferencia            NUMERIC,
    observacion_cierre    VARCHAR,
    anuladas_cantidad     BIGINT,
    anuladas_monto        NUMERIC,
    devoluciones_cantidad BIGINT,
    devoluciones_monto    NUMERIC
)
LANGUAGE sql
AS $function$
    SELECT c.idcaja, c.estado, c.fecha_apertura, c.usuario_apertura::VARCHAR, c.monto_inicial,
           c.fecha_cierre, c.usuario_cierre::VARCHAR, r.total_ventas, r.ventas_efectivo, r.ingresos, r.egresos,
           COALESCE(c.efectivo_esperado, r.efectivo_esperado), c.efectivo_contado, c.diferencia,
           c.observacion_cierre::VARCHAR, r.anuladas_cantidad, r.anuladas_monto,
           r.devoluciones_cantidad, r.devoluciones_monto
      FROM caja_sesion c
     CROSS JOIN LATERAL fn_caja_resumen(c.idcaja) r
     WHERE c.fecha_apertura::date BETWEEN p_desde AND p_hasta
     ORDER BY c.fecha_apertura DESC;
$function$;




-- ---------------------------------------------------------------------
-- 11b) fn_caja_devoluciones: ventas anuladas de la caja (devolucion = anulada dentro de la caja;
--      despues_cierre = anulada despues de cerrar). Ver caja-detalle.sql.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS fn_caja_devoluciones(BIGINT);

CREATE OR REPLACE FUNCTION fn_caja_devoluciones(p_idcaja BIGINT)
RETURNS TABLE (
    idventa          BIGINT,
    comprobante      VARCHAR,
    cliente_nombre   VARCHAR,
    codtipopago      VARCHAR,
    descripcion      VARCHAR,
    total            NUMERIC,
    fecharegistro    TIMESTAMP,
    fecha_anulacion  TIMESTAMP,
    usuario_anulacion VARCHAR,
    motivo_anulacion VARCHAR,
    despues_cierre   BOOLEAN
)
LANGUAGE sql
AS $function$
    SELECT d.idventa,
           (d.serie || '-' || lpad(d.numero::text, 8, '0'))::VARCHAR,
           d.cliente_nombre::VARCHAR,
           d.codtipopago::VARCHAR,
           tp.descripcion::VARCHAR,
           d.total,
           d.fecharegistro,
           d.fecha_anulacion,
           d.usuario_anulacion::VARCHAR,
           d.motivo_anulacion::VARCHAR,
           (c.fecha_cierre IS NOT NULL AND d.fecha_anulacion > c.fecha_cierre)
      FROM caja_sesion c
      JOIN documento_venta_cabecera d
        ON d.fecharegistro >= c.fecha_apertura
       AND (c.fecha_cierre IS NULL OR d.fecharegistro <= c.fecha_cierre)
       AND d.estado = 'A'
      JOIN tipo_pago tp ON tp.codigo = d.codtipopago
     WHERE c.idcaja = p_idcaja
     ORDER BY d.fecha_anulacion, d.idventa;
$function$;


-- ---------------------------------------------------------------------
-- 12) Menu: dos hijos dentro del padre A01 "Caja" (la relacion sale de la letra del codmenu).
--     A02 Caja del dia  /app/caja
--     A03 Historial     /app/caja/historial
--     Otros usuarios necesitan su propia fila en usuario_perfil para ver las opciones.
-- ---------------------------------------------------------------------
INSERT INTO menu
VALUES ('A02', 'Caja del dia', '2', '/app/caja', '12345678', NULL, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT (codmenu) DO NOTHING;

INSERT INTO menu
VALUES ('A03', 'Historial de cajas', '2', '/app/caja/historial', '12345678', NULL, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT (codmenu) DO NOTHING;

INSERT INTO usuario_perfil
VALUES ('01', 'A02', 'A', '12345678', '01')
ON CONFLICT (codusuario, codmenu) DO NOTHING;

INSERT INTO usuario_perfil
VALUES ('01', 'A03', 'A', '12345678', '01')
ON CONFLICT (codusuario, codmenu) DO NOTHING;


-- =====================================================================
-- PRUEBAS (ejecutar una por una; usar un usuario que exista, ej. 12345678)
-- =====================================================================
-- SELECT fn_caja_actual();                                          -- NULL (no hay caja abierta)
-- SELECT fn_caja_abrir(100, '12345678', localtimestamp);            -- devuelve el idcaja
-- SELECT fn_caja_abrir(50,  '12345678', localtimestamp);            -- debe fallar: ya hay una abierta
-- SELECT fn_caja_movimiento_registrar('E', 15.50, 'Almuerzo', '12345678', localtimestamp);
-- SELECT fn_caja_movimiento_registrar('I', 20,    'Sencillo', '12345678', localtimestamp);
-- SELECT * FROM fn_caja_movimientos(fn_caja_actual());
-- SELECT * FROM fn_caja_resumen(fn_caja_actual());                  -- esperado = 100 + ventas efectivo + 20 - 15.50
-- SELECT * FROM fn_caja_ventas_por_medio(fn_caja_actual());         -- ventas hechas despues de abrir
-- SELECT fn_caja_movimiento_anular(1, 'Error de digitacion', '12345678', localtimestamp);
-- SELECT * FROM fn_caja_cerrar(fn_caja_actual(), 0, NULL, '12345678', localtimestamp);   -- falla si hay diferencia sin observacion
-- SELECT * FROM fn_caja_cerrar(fn_caja_actual(), 104.50, 'Cuadra', '12345678', localtimestamp);
-- SELECT * FROM fn_caja_listar(CURRENT_DATE - 30, CURRENT_DATE);
-- SELECT * FROM menu WHERE codmenu LIKE 'A%' ORDER BY codmenu;      -- A01, A02, A03
--
-- Para dar las opciones a otro usuario (cambiar el DNI):
-- INSERT INTO usuario_perfil VALUES ('01', 'A02', 'A', '12345678', '01') ON CONFLICT (codusuario, codmenu) DO NOTHING;
-- INSERT INTO usuario_perfil VALUES ('01', 'A03', 'A', '12345678', '01') ON CONFLICT (codusuario, codmenu) DO NOTHING;
