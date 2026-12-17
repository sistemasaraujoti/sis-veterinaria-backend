-- =====================================================================
-- Cambio de prenda (2026-10-30) - Fase A: SOLO BASE DE DATOS
-- Requiere: ventas-tablas.sql, caja.sql y caja-detalle.sql ya ejecutados.
-- Es repetible: se puede ejecutar mas de una vez (los DROP van primero).
--
-- Decisiones (acordadas con el usuario):
--   * Un cambio NO anula la venta ni toca el comprobante (la boleta queda como esta).
--   * Se cambia una linea de la venta (item) por otra prenda, MISMA cantidad.
--     La prenda nueva la elige el usuario (otra talla, color, material o modelo).
--   * La prenda nueva debe costar IGUAL O MAS que la devuelta (precio unitario cobrado en la venta).
--     Si cuesta mas, el cliente paga la diferencia = cantidad x (precio nuevo - precio devuelto).
--     Nunca se devuelve dinero.
--   * Plazo: hasta 7 dias despues del dia en que se registro la venta (fecharegistro).
--   * La diferencia se paga con cualquier medio (efectivo, yape, plin, tarjeta, transferencia) y
--     entra DIRECTO a la caja ABIERTA (no hay comprobante por la diferencia). Se cuenta como una
--     venta mas de esa caja: suma a ventas_efectivo (si fue efectivo) y por ende al efectivo
--     esperado, a total_ventas y a "ventas por medio de pago". Sin caja abierta, un cambio con
--     diferencia no se puede registrar. Un cambio sin diferencia no necesita caja.
--   * Stock: ENTRA la prenda devuelta (origen 'CAMBIO ENTRADA') y SALE la prenda nueva
--     (origen 'CAMBIO SALIDA'); idreferencia = numero legible de la venta (B001-00000012).
--   * Una venta con cambios NO se puede anular (trigger): el stock de la linea cambiada ya
--     no corresponde al de la venta original.
--   * Los cambios no se borran ni se anulan (por ahora).
--
-- Codigo de error (ERRCODE) que el backend debera capturar:
--   U0016 = cambio de prenda invalido (el mensaje dice por que)
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) Tabla de cambios
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS public.venta_cambio
(
    idcambio          bigint GENERATED ALWAYS AS IDENTITY,

    -- Venta y linea de origen
    idventa           bigint        NOT NULL,
    item              smallint      NOT NULL,

    -- Prenda que VUELVE (la de la venta)
    dev_idproducto    varchar(8)    NOT NULL,
    dev_idcategoria   char(3)       NOT NULL,
    dev_idmaterial    char(3)       NOT NULL,
    dev_idtalla       char(3)       NOT NULL,
    dev_precio        numeric(12,2) NOT NULL,   -- precio unitario cobrado en la venta

    -- Prenda que SE LLEVA
    ent_idproducto    varchar(8)    NOT NULL,
    ent_idcategoria   char(3)       NOT NULL,
    ent_idmaterial    char(3)       NOT NULL,
    ent_idtalla       char(3)       NOT NULL,
    ent_precio        numeric(12,2) NOT NULL,   -- precio unitario de la prenda nueva

    cantidad          integer       NOT NULL,
    diferencia        numeric(12,2) NOT NULL,   -- cantidad x (ent_precio - dev_precio), nunca negativa

    -- Cobro de la diferencia (solo si diferencia > 0)
    codtipopago       char(2)       NULL,
    idcaja            bigint        NULL,

    motivo            varchar(250)  NOT NULL,

    -- Kardex generado
    idmov_entrada     bigint        NOT NULL,
    idmov_salida      bigint        NOT NULL,

    fecha             timestamp     NOT NULL,
    codusuario        varchar(20)   NOT NULL,

    CONSTRAINT pk_venta_cambio PRIMARY KEY (idcambio),
    CONSTRAINT fk_vc_detalle  FOREIGN KEY (idventa, item) REFERENCES public.documento_venta_detalle (idventa, item),
    CONSTRAINT fk_vc_pago     FOREIGN KEY (codtipopago)   REFERENCES public.tipo_pago (codigo),
    CONSTRAINT fk_vc_caja     FOREIGN KEY (idcaja)        REFERENCES public.caja_sesion (idcaja),
    CONSTRAINT fk_vc_mov_ent  FOREIGN KEY (idmov_entrada) REFERENCES public.movimiento_stock (idmovimiento),
    CONSTRAINT fk_vc_mov_sal  FOREIGN KEY (idmov_salida)  REFERENCES public.movimiento_stock (idmovimiento),
    CONSTRAINT ck_vc_cantidad CHECK (cantidad > 0),
    CONSTRAINT ck_vc_precios  CHECK (dev_precio > 0 AND ent_precio >= dev_precio),
    CONSTRAINT ck_vc_dif      CHECK (diferencia >= 0 AND diferencia = round(cantidad * (ent_precio - dev_precio), 2)),
    CONSTRAINT ck_vc_cobro    CHECK ((diferencia = 0 AND codtipopago IS NULL AND idcaja IS NULL)
                                  OR (diferencia > 0 AND codtipopago IS NOT NULL AND idcaja IS NOT NULL))
);

CREATE INDEX IF NOT EXISTS ix_vc_venta ON public.venta_cambio (idventa, item);
CREATE INDEX IF NOT EXISTS ix_vc_caja  ON public.venta_cambio (idcaja);
CREATE INDEX IF NOT EXISTS ix_vc_fecha ON public.venta_cambio (fecha);


-- ---------------------------------------------------------------------
-- 2) Una venta con cambios no se puede anular (vale para la anulacion interna y la baja SUNAT)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION tg_venta_con_cambios_no_anular()
RETURNS trigger
LANGUAGE plpgsql
AS $function$
BEGIN
    IF NEW.estado = 'A' AND OLD.estado <> 'A'
       AND EXISTS (SELECT 1 FROM venta_cambio c WHERE c.idventa = NEW.idventa) THEN
        RAISE EXCEPTION 'No se puede anular una venta que tiene cambios de prenda' USING ERRCODE = 'U0014';
    END IF;
    RETURN NEW;
END;
$function$;

DROP TRIGGER IF EXISTS tg_dvc_con_cambios_no_anular ON public.documento_venta_cabecera;

CREATE TRIGGER tg_dvc_con_cambios_no_anular
    BEFORE UPDATE OF estado ON public.documento_venta_cabecera
    FOR EACH ROW EXECUTE FUNCTION tg_venta_con_cambios_no_anular();


-- ---------------------------------------------------------------------
-- 3) fn_registrar_cambio: registra el cambio, mueve el stock y deja la diferencia en la caja.
--    Todo en UNA transaccion: si algo falla no queda nada.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS fn_registrar_cambio(BIGINT, SMALLINT, INTEGER, VARCHAR, VARCHAR, VARCHAR, NUMERIC, VARCHAR, VARCHAR, VARCHAR, TIMESTAMP);

CREATE OR REPLACE FUNCTION fn_registrar_cambio(
    p_idventa       BIGINT,
    p_item          SMALLINT,
    p_cantidad      INTEGER,
    p_idproducto    VARCHAR,     -- prenda nueva
    p_idmaterial    VARCHAR,
    p_idtalla       VARCHAR,
    p_precio_nuevo  NUMERIC,     -- precio unitario de la prenda nueva
    p_codtipopago   VARCHAR,     -- medio con el que paga la diferencia (se ignora si no hay diferencia)
    p_motivo        VARCHAR,
    p_codusuario    VARCHAR,
    p_fecha         TIMESTAMP)
RETURNS TABLE (
    out_idcambio   BIGINT,
    out_diferencia NUMERIC,
    out_idcaja     BIGINT)
LANGUAGE plpgsql
AS $function$
DECLARE
    c_dias CONSTANT INTEGER := 7;

    v_motivo     VARCHAR(250) := NULLIF(btrim(COALESCE(p_motivo, '')), '');
    v_venta      RECORD;
    v_det        RECORD;
    v_ya         INTEGER;
    v_precio     NUMERIC(12,2) := round(p_precio_nuevo, 2);
    v_dif        NUMERIC(12,2);
    v_pago       CHAR(2);
    v_idcaja     BIGINT;
    v_ref        VARCHAR(20);

    v_dev        RECORD;
    v_ent        RECORD;
    v_stock_dev  INTEGER;
    v_stock_ent  INTEGER;
    v_mov_ent    BIGINT;
    v_mov_sal    BIGINT;
    v_idcambio   BIGINT;
BEGIN
    -- ---- Datos obligatorios -----------------------------------------------------------------
    IF v_motivo IS NULL THEN
        RAISE EXCEPTION 'Falta el motivo del cambio' USING ERRCODE = 'U0016';
    END IF;
    IF length(v_motivo) > 250 THEN
        RAISE EXCEPTION 'El motivo del cambio no puede pasar de 250 caracteres' USING ERRCODE = 'U0016';
    END IF;
    IF NULLIF(btrim(COALESCE(p_codusuario, '')), '') IS NULL THEN
        RAISE EXCEPTION 'Falta el usuario que registra el cambio' USING ERRCODE = 'U0016';
    END IF;
    IF p_cantidad IS NULL OR p_cantidad <= 0 THEN
        RAISE EXCEPTION 'La cantidad debe ser mayor a cero' USING ERRCODE = 'U0016';
    END IF;
    IF p_idproducto IS NULL OR p_idmaterial IS NULL OR p_idtalla IS NULL THEN
        RAISE EXCEPTION 'Falta indicar la prenda nueva (código, material y talla)' USING ERRCODE = 'U0016';
    END IF;
    IF v_precio IS NULL OR v_precio <= 0 THEN
        RAISE EXCEPTION 'El precio de la prenda nueva debe ser mayor a cero' USING ERRCODE = 'U0016';
    END IF;

    -- ---- La venta (se bloquea para que dos cambios no pasen a la vez) ------------------------
    SELECT v.idventa, v.codigo, v.serie, v.numero, v.estado, v.fecharegistro
      INTO v_venta
      FROM documento_venta_cabecera v
     WHERE v.idventa = p_idventa
       FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La venta no existe' USING ERRCODE = 'U0016';
    END IF;
    IF v_venta.estado <> 'E' THEN
        RAISE EXCEPTION 'La venta está anulada: no se puede cambiar una prenda' USING ERRCODE = 'U0016';
    END IF;
    IF p_fecha::date - v_venta.fecharegistro::date > c_dias THEN
        RAISE EXCEPTION 'Pasaron más de % días desde la venta: ya no admite cambios', c_dias USING ERRCODE = 'U0016';
    END IF;
    v_ref := v_venta.serie || '-' || lpad(v_venta.numero::TEXT, 8, '0');

    -- ---- La linea y lo que ya se cambio de ella ---------------------------------------------
    SELECT d.item, d.idproducto, d.idcategoria, d.idmaterial, d.idtalla, d.cantidad, d.precio_unitario
      INTO v_det
      FROM documento_venta_detalle d
     WHERE d.idventa = p_idventa AND d.item = p_item;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La venta no tiene esa línea' USING ERRCODE = 'U0016';
    END IF;

    SELECT COALESCE(sum(c.cantidad), 0) INTO v_ya
      FROM venta_cambio c
     WHERE c.idventa = p_idventa AND c.item = p_item;
    IF p_cantidad > v_det.cantidad - v_ya THEN
        RAISE EXCEPTION 'Solo se pueden cambiar % unidad(es) de esa línea (se vendieron %, ya se cambiaron %)',
            v_det.cantidad - v_ya, v_det.cantidad, v_ya USING ERRCODE = 'U0016';
    END IF;

    -- La prenda nueva PUEDE ser la misma que se devuelve (falla de produccion: se entrega otra unidad igual).

    -- ---- Regla de precio: igual o mayor, nunca menor -----------------------------------------
    IF v_precio < v_det.precio_unitario THEN
        RAISE EXCEPTION 'La prenda nueva (S/ %) cuesta menos que la devuelta (S/ %): no se permite',
            v_precio, v_det.precio_unitario USING ERRCODE = 'U0016';
    END IF;
    v_dif := round(p_cantidad * (v_precio - v_det.precio_unitario), 2);

    -- ---- Cobro de la diferencia: medio de pago y caja abierta --------------------------------
    IF v_dif > 0 THEN
        v_pago := NULLIF(btrim(COALESCE(p_codtipopago, '')), '');
        IF v_pago IS NULL THEN
            RAISE EXCEPTION 'Hay una diferencia de S/ %: falta el medio de pago', v_dif USING ERRCODE = 'U0016';
        END IF;
        IF NOT EXISTS (SELECT 1 FROM tipo_pago WHERE codigo = v_pago AND estado = '1') THEN
            RAISE EXCEPTION 'El tipo de pago no existe o está deshabilitado' USING ERRCODE = 'U0016';
        END IF;
        SELECT s.idcaja INTO v_idcaja FROM caja_sesion s WHERE s.estado = 'A';
        IF v_idcaja IS NULL THEN
            RAISE EXCEPTION 'Hay una diferencia de S/ % por cobrar: abra la caja para registrar el cambio', v_dif
                USING ERRCODE = 'U0016';
        END IF;
    ELSE
        v_pago   := NULL;
        v_idcaja := NULL;
    END IF;

    -- ---- Stock: se bloquean ambas prendas (en orden fijo) ------------------------------------
    PERFORM 1
       FROM productos p
      WHERE (p.idproducto, p.idmaterial, p.idtalla) IN ((v_det.idproducto, v_det.idmaterial, v_det.idtalla),
                                                       (p_idproducto, p_idmaterial, p_idtalla))
      ORDER BY p.idproducto, p.idmaterial, p.idtalla
        FOR UPDATE;

    SELECT p.idcategoria, COALESCE(p.stock, 0) AS stock
      INTO v_dev
      FROM productos p
     WHERE p.idproducto = v_det.idproducto AND p.idmaterial = v_det.idmaterial AND p.idtalla = v_det.idtalla;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'No existe la prenda devuelta para reponer su stock' USING ERRCODE = 'U0016';
    END IF;

    SELECT p.idcategoria, COALESCE(p.stock, 0) AS stock,
           (COALESCE(p.estado::TEXT, 'true') IN ('true', 't', '1')) AS habilitado
      INTO v_ent
      FROM productos p
     WHERE p.idproducto = p_idproducto AND p.idmaterial = p_idmaterial AND p.idtalla = p_idtalla;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'No existe la prenda nueva (producto %, material %, talla %)',
            p_idproducto, p_idmaterial, p_idtalla USING ERRCODE = 'U0016';
    END IF;
    IF NOT v_ent.habilitado THEN
        RAISE EXCEPTION 'La prenda nueva está deshabilitada' USING ERRCODE = 'U0016';
    END IF;
    IF v_ent.stock < p_cantidad THEN
        RAISE EXCEPTION 'Stock insuficiente de la prenda nueva: hay %, se piden %', v_ent.stock, p_cantidad
            USING ERRCODE = 'U0016';
    END IF;

    -- Entra la devuelta
    UPDATE productos
       SET stock = v_dev.stock + p_cantidad, fechamodificacion = p_fecha, codusuario = p_codusuario
     WHERE idproducto = v_det.idproducto AND idmaterial = v_det.idmaterial AND idtalla = v_det.idtalla
    RETURNING stock INTO v_stock_dev;

    INSERT INTO movimiento_stock
        (idproducto, idcategoria, idmaterial, idtalla, tipo, cantidad, origen, idreferencia,
         stockanterior, stockposterior, fecha, codusuario)
    VALUES
        (v_det.idproducto, v_det.idcategoria, v_det.idmaterial, v_det.idtalla, 'E', p_cantidad,
         'CAMBIO ENTRADA', v_ref, v_stock_dev - p_cantidad, v_stock_dev, p_fecha, p_codusuario)
    RETURNING idmovimiento INTO v_mov_ent;

    -- Sale la nueva
    UPDATE productos
       SET stock = stock - p_cantidad, fechamodificacion = p_fecha, codusuario = p_codusuario
     WHERE idproducto = p_idproducto AND idmaterial = p_idmaterial AND idtalla = p_idtalla
    RETURNING stock INTO v_stock_ent;

    INSERT INTO movimiento_stock
        (idproducto, idcategoria, idmaterial, idtalla, tipo, cantidad, origen, idreferencia,
         stockanterior, stockposterior, fecha, codusuario)
    VALUES
        (p_idproducto, v_ent.idcategoria, p_idmaterial, p_idtalla, 'S', p_cantidad,
         'CAMBIO SALIDA', v_ref, v_stock_ent + p_cantidad, v_stock_ent, p_fecha, p_codusuario)
    RETURNING idmovimiento INTO v_mov_sal;

    -- ---- El cambio ----------------------------------------------------------------------------
    INSERT INTO venta_cambio
        (idventa, item,
         dev_idproducto, dev_idcategoria, dev_idmaterial, dev_idtalla, dev_precio,
         ent_idproducto, ent_idcategoria, ent_idmaterial, ent_idtalla, ent_precio,
         cantidad, diferencia, codtipopago, idcaja, motivo,
         idmov_entrada, idmov_salida, fecha, codusuario)
    VALUES
        (p_idventa, p_item,
         v_det.idproducto, v_det.idcategoria, v_det.idmaterial, v_det.idtalla, v_det.precio_unitario,
         p_idproducto, v_ent.idcategoria, p_idmaterial, p_idtalla, v_precio,
         p_cantidad, v_dif, v_pago, v_idcaja, v_motivo,
         v_mov_ent, v_mov_sal, p_fecha, p_codusuario)
    RETURNING idcambio INTO v_idcambio;

    RETURN QUERY SELECT v_idcambio, v_dif, v_idcaja;
END;
$function$;


-- ---------------------------------------------------------------------
-- 4) Caja: la diferencia de un cambio cuenta como una venta mas de esa caja.
--    fn_caja_resumen agrega cambios_cantidad / cambios_monto al final (para mostrarlos aparte).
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
    devoluciones_efectivo NUMERIC,
    cambios_cantidad      BIGINT,
    cambios_monto         NUMERIC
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
           COALESCE(k.cambios_monto, 0)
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
            SELECT sum(mm.monto) FILTER (WHERE mm.tipo = 'I') AS ingresos,
                   sum(mm.monto) FILTER (WHERE mm.tipo = 'E') AS egresos
              FROM caja_movimiento mm
             WHERE mm.idcaja = c.idcaja AND mm.estado = 'E'
           ) m ON TRUE
     WHERE c.idcaja = p_idcaja;
$function$;


CREATE OR REPLACE FUNCTION fn_caja_ventas_por_medio(p_idcaja BIGINT)
RETURNS TABLE (
    codtipopago VARCHAR,
    descripcion VARCHAR,
    cantidad    BIGINT,
    total       NUMERIC
)
LANGUAGE sql
AS $function$
    SELECT x.codtipopago::VARCHAR,
           tp.descripcion::VARCHAR,
           sum(x.cantidad)::BIGINT,
           sum(x.total)
      FROM (
            SELECT d.codtipopago, count(*) AS cantidad, sum(d.total) AS total
              FROM caja_sesion c
              JOIN documento_venta_cabecera d
                ON d.fecharegistro >= c.fecha_apertura
               AND (c.fecha_cierre IS NULL OR d.fecharegistro <= c.fecha_cierre)
               AND (d.estado = 'E'
                    OR (c.fecha_cierre IS NOT NULL AND d.fecha_anulacion > c.fecha_cierre))
             WHERE c.idcaja = p_idcaja
             GROUP BY d.codtipopago
            UNION ALL
            SELECT vc.codtipopago, count(*), sum(vc.diferencia)
              FROM venta_cambio vc
             WHERE vc.idcaja = p_idcaja
             GROUP BY vc.codtipopago
           ) x
      JOIN tipo_pago tp ON tp.codigo = x.codtipopago
     GROUP BY x.codtipopago, tp.descripcion
     ORDER BY x.codtipopago;
$function$;


-- =====================================================================
-- PRUEBAS (ejecutar cada bloque por separado; los de escritura terminan en ROLLBACK)
-- Cambiar los ids por ventas/productos que existan en tu base.
-- =====================================================================
-- 0) Ver una venta reciente y sus lineas:
--    SELECT v.idventa, v.serie, v.numero, v.estado, v.fecharegistro FROM documento_venta_cabecera v ORDER BY v.idventa DESC LIMIT 5;
--    SELECT * FROM documento_venta_detalle WHERE idventa = 1;
--    SELECT idproducto, idmaterial, idtalla, precioventa, stock FROM productos ORDER BY idproducto LIMIT 20;
--
-- 1) Cambio sin diferencia (misma precio, otra talla). No necesita caja:
--    BEGIN;
--    SELECT * FROM fn_registrar_cambio(1, 1::smallint, 1, 'P0000001', '001', '002', 30.00, NULL, 'Talla equivocada', '12345678', localtimestamp);
--    SELECT * FROM venta_cambio;
--    SELECT tipo, cantidad, origen, idreferencia, stockanterior, stockposterior FROM movimiento_stock ORDER BY idmovimiento DESC LIMIT 2;
--    ROLLBACK;
--
-- 2) Cambio con diferencia (prenda mas cara): exige caja abierta y medio de pago.
--    SELECT fn_caja_abrir(100, '12345678', localtimestamp);
--    BEGIN;
--    SELECT * FROM fn_registrar_cambio(1, 1::smallint, 1, 'P0000002', '001', '001', 45.00, '01', 'Quiso otro modelo', '12345678', localtimestamp);
--    SELECT * FROM fn_caja_resumen(fn_caja_actual());          -- esperado sube en la diferencia si fue efectivo
--    SELECT * FROM fn_caja_ventas_por_medio(fn_caja_actual());
--    ROLLBACK;
--
-- 3) Debe fallar: prenda mas barata / mas de 7 dias / cantidad de mas / venta con cambios al anular.
--    SELECT * FROM fn_registrar_cambio(1, 1::smallint, 1, 'P0000003', '001', '001', 10.00, '01', 'prueba', '12345678', localtimestamp);
