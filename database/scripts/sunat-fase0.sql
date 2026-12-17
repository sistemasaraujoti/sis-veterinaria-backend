-- =====================================================================
-- SUNAT - Fase 0 (2026-10-23) - SOLO BASE DE DATOS
-- Requiere: empresa-tabla.sql, ventas-tablas.sql (y lo que ellos requieren).
-- Es repetible: se puede ejecutar mas de una vez sin dano.
--
-- Decisiones (acordadas con el usuario):
--   * El emisor es persona natural en el Nuevo RUS (categoria 1). Emite SOLO boletas y SIN IGV.
--   * El regimen se guarda en empresa.regimen. Por ahora se fija por SQL (no hay pantalla):
--       'R' Nuevo RUS    'E' RER    'M' MYPE Tributario    'G' Regimen General
--   * Regimen 'R': la tasa de IGV de la venta es 0 (sin importar empresa.igv), las lineas de
--     las boletas llevan afectacion '30' (catalogo 07: inafecto - operacion onerosa) y el total
--     va a total_inafecto (total_gravado = 0, igv = 0). La factura (01) se RECHAZA.
--     PENDIENTE de confirmar contra el catalogo 07 de SUNAT: que '30' sea el codigo para el RUS.
--     Si cambia, se cambia solo en fn_registrar_venta (constante c_afectacion_rus).
--   * Nota de venta (00): igual que antes (tasa 0, igv 0, afectacion NULL, total en total_gravado).
--   * Cualquier otro regimen: igual que antes (tasa de empresa.igv, afectacion '10').
--   * Cada boleta o factura crea su fila en documento_sunat (estado 'P' = pendiente de envio)
--     en la MISMA transaccion de la venta. El envio a SUNAT es un paso aparte (Fase 2).
--
-- documento_sunat.estado:  'P' pendiente   'E' enviado y aceptado   'R' rechazado   'X' error de envio
--
-- Codigo de error (ERRCODE) que el backend ya captura:
--   U0014 = venta invalida (factura bajo RUS, stock, cliente, pago, etc.)
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) empresa: regimen y categoria del RUS
--    Las filas que ya existen quedan como RUS (default 'R') y categoria 1.
-- ---------------------------------------------------------------------
ALTER TABLE public.empresa ADD COLUMN IF NOT EXISTS regimen       char(1)  NOT NULL DEFAULT 'R';
ALTER TABLE public.empresa ADD COLUMN IF NOT EXISTS categoria_rus smallint NULL;

ALTER TABLE public.empresa DROP CONSTRAINT IF EXISTS ck_empresa_regimen;
ALTER TABLE public.empresa ADD CONSTRAINT ck_empresa_regimen CHECK (regimen IN ('R', 'E', 'M', 'G'));

ALTER TABLE public.empresa DROP CONSTRAINT IF EXISTS ck_empresa_categoria_rus;
ALTER TABLE public.empresa ADD CONSTRAINT ck_empresa_categoria_rus
    CHECK (categoria_rus IS NULL OR categoria_rus IN (1, 2));

UPDATE public.empresa
   SET categoria_rus = 1
 WHERE idempresa = 1 AND regimen = 'R' AND categoria_rus IS NULL;


-- ---------------------------------------------------------------------
-- 2) documento_venta_cabecera: total de operaciones inafectas
--    Las ventas ya guardadas quedan con total_inafecto = 0 (no cambian).
-- ---------------------------------------------------------------------
ALTER TABLE public.documento_venta_cabecera
    ADD COLUMN IF NOT EXISTS total_inafecto numeric(12,2) NOT NULL DEFAULT 0;

ALTER TABLE public.documento_venta_cabecera DROP CONSTRAINT IF EXISTS ck_dvc_importes;
ALTER TABLE public.documento_venta_cabecera ADD CONSTRAINT ck_dvc_importes CHECK (
    total_gravado >= 0 AND total_inafecto >= 0 AND igv >= 0 AND total > 0
    AND total = total_gravado + total_inafecto + igv);


-- ---------------------------------------------------------------------
-- 3) documento_sunat: una fila por boleta o factura (la nota de venta no va a SUNAT)
--    Las columnas de XML firmado, hash y CDR las llena la Fase 2.
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS public.documento_sunat
(
    idventa           bigint        NOT NULL,
    estado            char(1)       NOT NULL DEFAULT 'P',

    nombre_archivo    varchar(60)   NULL,      -- RUC-03-B001-1 (sin extension)
    hash_firma        varchar(100)  NULL,      -- DigestValue de la firma
    xml_firmado       text          NULL,
    cdr_zip           bytea         NULL,      -- constancia de recepcion que devuelve SUNAT
    codigo_respuesta  varchar(10)   NULL,      -- 0 = aceptado
    mensaje_respuesta varchar(500)  NULL,

    intentos          smallint      NOT NULL DEFAULT 0,
    fecha_envio       timestamp     NULL,
    fecharegistro     timestamp     NULL DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion timestamp     NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_documento_sunat PRIMARY KEY (idventa),
    CONSTRAINT fk_ds_venta FOREIGN KEY (idventa) REFERENCES public.documento_venta_cabecera (idventa),
    CONSTRAINT ck_ds_estado CHECK (estado IN ('P', 'E', 'R', 'X'))
);

CREATE INDEX IF NOT EXISTS ix_ds_estado ON public.documento_sunat (estado);

-- Las boletas y facturas que ya existen quedan pendientes de envio.
INSERT INTO public.documento_sunat (idventa)
SELECT v.idventa
  FROM public.documento_venta_cabecera v
 WHERE v.codigo IN ('01', '03')
ON CONFLICT (idventa) DO NOTHING;


-- ---------------------------------------------------------------------
-- 4) fn_registrar_venta (misma firma y misma respuesta que antes). Cambios marcados con [SUNAT]:
--    regimen RUS (sin IGV, afectacion 30, total_inafecto, factura rechazada) y fila en documento_sunat.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_registrar_venta(
    p_codigo         VARCHAR,
    p_serie          VARCHAR,
    p_fecha_emision  DATE,
    p_idcliente      BIGINT,
    p_codtipopago    VARCHAR,
    p_monto_recibido NUMERIC,
    p_observacion    VARCHAR,
    p_fecharegistro  TIMESTAMP,
    p_codusuario     VARCHAR,
    p_items          JSONB)
RETURNS TABLE (
    out_idventa  BIGINT,
    out_codigo   CHAR(2),
    out_serie    CHAR(4),
    out_numero   INTEGER,
    out_total    NUMERIC,
    out_vuelto   NUMERIC)
LANGUAGE plpgsql
AS $function$
DECLARE
    c_boleta_minimo  CONSTANT NUMERIC := 700;   -- desde aqui la boleta exige cliente identificado
    c_efectivo       CONSTANT CHAR(2) := '01';  -- tipo_pago.codigo de EFECTIVO
    c_afectacion_rus CONSTANT CHAR(2) := '30';  -- [SUNAT] catalogo 07: inafecto - operacion onerosa

    v_essunat    BOOLEAN;
    v_requiereruc BOOLEAN;
    v_tasa       NUMERIC(5,4);
    v_moneda     CHAR(3);
    v_regimen    CHAR(1);                       -- [SUNAT]
    v_afectacion CHAR(2);                       -- [SUNAT] NULL en nota de venta

    v_cli        RECORD;
    v_cli_nombre VARCHAR(250);

    v_cuantos    INTEGER;
    v_distintos  INTEGER;
    v_invalidos  INTEGER;

    v_total      NUMERIC(12,2);
    v_gravado    NUMERIC(12,2);
    v_inafecto   NUMERIC(12,2) := 0;            -- [SUNAT]
    v_igv        NUMERIC(12,2);

    v_vuelto     NUMERIC(12,2);
    v_recibido   NUMERIC(12,2);

    v_numero     INTEGER;
    v_idventa    BIGINT;
    v_ref        VARCHAR(20);

    r            RECORD;
    v_item       SMALLINT := 0;
    v_prod       RECORD;
    v_nuevostock INTEGER;
    v_idmov      BIGINT;
    v_importe    NUMERIC(12,2);
    v_valor      NUMERIC(12,2);
    v_vunit      NUMERIC(12,4);
BEGIN
    -- ---- Tipo de comprobante -------------------------------------------------
    IF p_codigo NOT IN ('00', '01', '03') THEN
        RAISE EXCEPTION 'Solo se pueden registrar ventas con nota de venta (00), factura (01) o boleta (03)'
            USING ERRCODE = 'U0014';
    END IF;

    SELECT c.essunat, c.requiereruc
      INTO v_essunat, v_requiereruc
      FROM comprobantes c
     WHERE c.codigo = p_codigo AND c.estado = '1';
    IF NOT FOUND THEN
        RAISE EXCEPTION 'El comprobante % no existe o está deshabilitado', p_codigo USING ERRCODE = 'U0014';
    END IF;

    IF p_fecha_emision IS NULL THEN
        RAISE EXCEPTION 'Falta la fecha de emisión' USING ERRCODE = 'U0014';
    END IF;
    -- PENDIENTE (permisos por usuario): aqui se validara si el usuario puede emitir con
    -- fecha pasada (p_fecha_emision < CURRENT_DATE). Por ahora se acepta la que llegue.

    -- ---- Empresa: tasa de IGV, moneda y regimen ----------------------------------
    SELECT e.igv, e.codmoneda, e.regimen INTO v_tasa, v_moneda, v_regimen FROM empresa e WHERE e.idempresa = 1;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Faltan los datos de la empresa (Configuración > Empresa)' USING ERRCODE = 'U0014';
    END IF;

    -- [SUNAT] Afectacion y tasa segun comprobante y regimen
    IF p_codigo = '00' THEN
        v_tasa := 0;                      -- la nota de venta no lleva IGV
        v_afectacion := NULL;
    ELSIF v_regimen = 'R' THEN
        IF p_codigo = '01' THEN
            RAISE EXCEPTION 'Un contribuyente del Nuevo RUS no puede emitir facturas (solo boletas)'
                USING ERRCODE = 'U0014';
        END IF;
        v_tasa := 0;                      -- el Nuevo RUS no cobra IGV
        v_afectacion := c_afectacion_rus;
    ELSE
        v_afectacion := '10';             -- gravado - operacion onerosa
    END IF;

    -- ---- Items -----------------------------------------------------------------
    IF p_items IS NULL OR jsonb_typeof(p_items) <> 'array' OR jsonb_array_length(p_items) = 0 THEN
        RAISE EXCEPTION 'La venta no tiene productos' USING ERRCODE = 'U0014';
    END IF;

    SELECT count(*),
           count(DISTINCT (x.idproducto, x.idmaterial, x.idtalla)),
           count(*) FILTER (WHERE x.idproducto IS NULL OR x.idmaterial IS NULL OR x.idtalla IS NULL
                               OR x.cantidad IS NULL OR x.cantidad <= 0
                               OR x.precio IS NULL OR round(x.precio, 2) <= 0)
      INTO v_cuantos, v_distintos, v_invalidos
      FROM jsonb_to_recordset(p_items)
           AS x(idproducto VARCHAR, idmaterial VARCHAR, idtalla VARCHAR, cantidad INTEGER, precio NUMERIC);

    IF v_invalidos > 0 THEN
        RAISE EXCEPTION 'Hay productos sin código, material, talla, cantidad o precio válido' USING ERRCODE = 'U0014';
    END IF;
    IF v_cuantos <> v_distintos THEN
        RAISE EXCEPTION 'Un mismo producto (código, material y talla) no puede repetirse en la venta' USING ERRCODE = 'U0014';
    END IF;

    -- ---- Totales (misma formula que usa el detalle mas abajo) -----------------------
    SELECT COALESCE(sum(l.importe), 0),
           COALESCE(sum(round(l.importe / (1 + v_tasa), 2)), 0),
           COALESCE(sum(l.importe - round(l.importe / (1 + v_tasa), 2)), 0)
      INTO v_total, v_gravado, v_igv
      FROM (SELECT round(x.cantidad * round(x.precio, 2), 2) AS importe
              FROM jsonb_to_recordset(p_items)
                   AS x(idproducto VARCHAR, idmaterial VARCHAR, idtalla VARCHAR, cantidad INTEGER, precio NUMERIC)) l;

    -- [SUNAT] Con afectacion 30 todo el total es inafecto (la tasa es 0, asi que igv = 0)
    IF v_afectacion = c_afectacion_rus THEN
        v_inafecto := v_total;
        v_gravado  := 0;
    END IF;

    -- ---- Cliente ------------------------------------------------------------------
    SELECT c.tipodocumento, c.numerodocumento, c.direccion,
           COALESCE(NULLIF(btrim(c.razonsocial), ''),
                    btrim(concat_ws(' ', c.apellidopaterno, c.apellidomaterno, c.nombres))) AS nombre
      INTO v_cli
      FROM clientes c
     WHERE c.idcliente = p_idcliente AND c.estado = '1';
    IF NOT FOUND THEN
        RAISE EXCEPTION 'El cliente no existe o está deshabilitado' USING ERRCODE = 'U0014';
    END IF;
    v_cli_nombre := v_cli.nombre;

    IF v_requiereruc AND v_cli.tipodocumento <> '6' THEN
        RAISE EXCEPTION 'La factura exige un cliente con RUC' USING ERRCODE = 'U0014';
    END IF;
    IF p_codigo = '03' AND v_total >= c_boleta_minimo AND v_cli.tipodocumento = '0' THEN
        RAISE EXCEPTION 'Una boleta de S/ % o más exige identificar al cliente (no puede ser CLIENTES VARIOS)',
            c_boleta_minimo USING ERRCODE = 'U0014';
    END IF;

    -- ---- Pago ----------------------------------------------------------------------
    IF NOT EXISTS (SELECT 1 FROM tipo_pago WHERE codigo = p_codtipopago AND estado = '1') THEN
        RAISE EXCEPTION 'El tipo de pago no existe o está deshabilitado' USING ERRCODE = 'U0014';
    END IF;

    IF p_codtipopago = c_efectivo THEN
        v_recibido := round(p_monto_recibido, 2);
        IF v_recibido IS NULL OR v_recibido < v_total THEN
            RAISE EXCEPTION 'El monto recibido (%) no cubre el total (%)', COALESCE(v_recibido, 0), v_total
                USING ERRCODE = 'U0014';
        END IF;
        v_vuelto := v_recibido - v_total;
    ELSE
        v_recibido := NULL;
        v_vuelto   := NULL;
    END IF;

    -- ---- Correlativo (bloquea la serie hasta el commit; si falla algo, no se pierde) ------
    v_numero := fn_siguiente_correlativo(p_codigo, p_serie);
    v_ref    := p_serie || '-' || lpad(v_numero::TEXT, 8, '0');

    -- ---- Cabecera --------------------------------------------------------------------------
    INSERT INTO documento_venta_cabecera
        (codigo, serie, numero, fecha_emision,
         idcliente, cliente_tipodoc, cliente_numdoc, cliente_nombre, cliente_direccion,
         moneda, igv_porcentaje, total_gravado, total_inafecto, igv, total,
         codtipopago, monto_recibido, vuelto, observacion,
         estado, codusuario, fecharegistro, fechamodificacion)
    VALUES
        (p_codigo, p_serie, v_numero, p_fecha_emision,
         p_idcliente, v_cli.tipodocumento, v_cli.numerodocumento, v_cli_nombre, v_cli.direccion,
         v_moneda, v_tasa, v_gravado, v_inafecto, v_igv, v_total,
         p_codtipopago, v_recibido, v_vuelto, NULLIF(btrim(p_observacion), ''),
         'E', p_codusuario, p_fecharegistro, p_fecharegistro)
    RETURNING idventa INTO v_idventa;

    -- ---- Detalle + stock + kardex (en orden fijo para evitar bloqueos cruzados entre ventas) ----
    FOR r IN
        SELECT x.idproducto, x.idmaterial, x.idtalla, x.cantidad, round(x.precio, 2) AS precio
          FROM jsonb_to_recordset(p_items)
               AS x(idproducto VARCHAR, idmaterial VARCHAR, idtalla VARCHAR, cantidad INTEGER, precio NUMERIC)
         ORDER BY x.idproducto, x.idmaterial, x.idtalla
    LOOP
        -- Bloquea la fila del producto mientras dura la venta
        SELECT p.idcategoria, p.descripcion, COALESCE(p.stock, 0) AS stock,
               -- estado puede ser boolean o char(1) segun la version de la tabla
               (COALESCE(p.estado::TEXT, 'true') IN ('true', 't', '1')) AS habilitado
          INTO v_prod
          FROM productos p
         WHERE p.idproducto = r.idproducto AND p.idmaterial = r.idmaterial AND p.idtalla = r.idtalla
           FOR UPDATE;

        IF NOT FOUND THEN
            RAISE EXCEPTION 'No existe el producto % (material %, talla %)', r.idproducto, r.idmaterial, r.idtalla
                USING ERRCODE = 'U0014';
        END IF;
        IF NOT v_prod.habilitado THEN
            RAISE EXCEPTION 'El producto % (material %, talla %) está deshabilitado', r.idproducto, r.idmaterial, r.idtalla
                USING ERRCODE = 'U0014';
        END IF;
        IF v_prod.stock < r.cantidad THEN
            RAISE EXCEPTION 'Stock insuficiente de % (material %, talla %): hay %, se pidieron %',
                r.idproducto, r.idmaterial, r.idtalla, v_prod.stock, r.cantidad USING ERRCODE = 'U0014';
        END IF;

        UPDATE productos
           SET stock             = v_prod.stock - r.cantidad,
               fechamodificacion = p_fecharegistro,
               codusuario        = p_codusuario
         WHERE idproducto = r.idproducto AND idmaterial = r.idmaterial AND idtalla = r.idtalla
        RETURNING stock INTO v_nuevostock;

        INSERT INTO movimiento_stock
            (idproducto, idcategoria, idmaterial, idtalla, tipo, cantidad, origen, idreferencia,
             stockanterior, stockposterior, fecha, codusuario)
        VALUES
            (r.idproducto, v_prod.idcategoria, r.idmaterial, r.idtalla, 'S', r.cantidad, 'VENTA', v_ref,
             v_nuevostock + r.cantidad, v_nuevostock, p_fecharegistro, p_codusuario)
        RETURNING idmovimiento INTO v_idmov;

        v_item    := v_item + 1;
        v_importe := round(r.cantidad * r.precio, 2);
        v_valor   := round(v_importe / (1 + v_tasa), 2);
        v_vunit   := round(r.precio / (1 + v_tasa), 4);

        INSERT INTO documento_venta_detalle
            (idventa, item, idproducto, idcategoria, idmaterial, idtalla, descripcion,
             cantidad, precio_unitario, valor_unitario, importe, valor_venta, igv, afectacion_igv,
             idmovimiento)
        VALUES
            (v_idventa, v_item, r.idproducto, v_prod.idcategoria, r.idmaterial, r.idtalla,
             COALESCE(v_prod.descripcion, r.idproducto),
             r.cantidad, r.precio, v_vunit, v_importe, v_valor, v_importe - v_valor,
             v_afectacion,
             v_idmov);
    END LOOP;

    -- [SUNAT] Boleta o factura: queda pendiente de envio a SUNAT (la nota de venta no va)
    IF v_essunat THEN
        INSERT INTO documento_sunat (idventa, fecharegistro, fechamodificacion)
        VALUES (v_idventa, p_fecharegistro, p_fecharegistro);
    END IF;

    RETURN QUERY SELECT v_idventa, p_codigo::CHAR(2), p_serie::CHAR(4), v_numero, v_total, v_vuelto;
END;
$function$;


-- =====================================================================
-- PRUEBAS (ejecutar cada bloque por separado; todos terminan en ROLLBACK)
-- Ajustar los codigos de producto a filas que existan con stock:
--   SELECT idproducto, idmaterial, idtalla, stock, precioventa FROM productos WHERE stock > 2 LIMIT 5;
--   SELECT idcliente FROM clientes WHERE tipodocumento = '0';     -- CLIENTES VARIOS
-- =====================================================================
-- SELECT idempresa, regimen, categoria_rus, igv FROM empresa;          -- R, 1 (tu fila)
-- SELECT * FROM documento_sunat;                                       -- una fila 'P' por boleta/factura anterior
--
-- 1) Boleta bajo RUS: sin IGV, todo inafecto, afectacion 30, fila pendiente en documento_sunat
-- BEGIN;
--   SELECT * FROM fn_registrar_venta('03', 'B001', CURRENT_DATE, (SELECT idcliente FROM clientes WHERE tipodocumento = '0'),
--          '01', 100, NULL, now()::timestamp, '12345678',
--          '[{"idproducto":"XXXXXXXX","idmaterial":"001","idtalla":"TAL","cantidad":2,"precio":35.50}]'::jsonb);
--   SELECT codigo, igv_porcentaje, total_gravado, total_inafecto, igv, total, vuelto
--     FROM documento_venta_cabecera ORDER BY idventa DESC LIMIT 1;     -- 0.0000 | 0.00 | 71.00 | 0.00 | 71.00 | 29.00
--   SELECT item, precio_unitario, valor_unitario, valor_venta, igv, afectacion_igv
--     FROM documento_venta_detalle ORDER BY idventa DESC;               -- 35.50 | 35.5000 | 71.00 | 0.00 | 30
--   SELECT idventa, estado FROM documento_sunat ORDER BY idventa DESC LIMIT 1;   -- 'P'
-- ROLLBACK;
--
-- 2) Nota de venta: igual que antes, y SIN fila en documento_sunat
-- BEGIN;
--   SELECT * FROM fn_registrar_venta('00', 'N001', CURRENT_DATE, (SELECT idcliente FROM clientes WHERE tipodocumento = '0'),
--          '01', 100, NULL, now()::timestamp, '12345678',
--          '[{"idproducto":"XXXXXXXX","idmaterial":"001","idtalla":"TAL","cantidad":1,"precio":35.50}]'::jsonb);
--   SELECT total_gravado, total_inafecto, igv, total FROM documento_venta_cabecera ORDER BY idventa DESC LIMIT 1;  -- 35.50 | 0.00 | 0.00 | 35.50
--   SELECT afectacion_igv FROM documento_venta_detalle ORDER BY idventa DESC LIMIT 1;                              -- NULL
--   SELECT count(*) FROM documento_sunat WHERE idventa = (SELECT max(idventa) FROM documento_venta_cabecera);      -- 0
-- ROLLBACK;
--
-- 3) Regimen General (solo para comprobar que el camino con IGV sigue igual):
-- BEGIN;
--   UPDATE empresa SET regimen = 'G' WHERE idempresa = 1;               -- se deshace con el ROLLBACK
--   SELECT * FROM fn_registrar_venta('03', 'B001', CURRENT_DATE, (SELECT idcliente FROM clientes WHERE tipodocumento = '0'),
--          '01', 100, NULL, now()::timestamp, '12345678',
--          '[{"idproducto":"XXXXXXXX","idmaterial":"001","idtalla":"TAL","cantidad":2,"precio":35.50}]'::jsonb);
--   SELECT total_gravado, total_inafecto, igv, total FROM documento_venta_cabecera ORDER BY idventa DESC LIMIT 1;  -- 60.17 | 0.00 | 10.83 | 71.00
--   SELECT afectacion_igv FROM documento_venta_detalle ORDER BY idventa DESC LIMIT 1;                              -- 10
-- ROLLBACK;
--
-- Debe fallar con U0014 (ejecutar por separado, dentro de BEGIN ... ROLLBACK):
--   * factura ('01', 'F001') con el regimen en 'R'     -> "no puede emitir facturas (solo boletas)"
--   * (las demas pruebas de ventas-tablas.sql siguen valiendo: stock, producto repetido,
--      boleta de 700 o mas con CLIENTES VARIOS, efectivo menor al total)
--
-- Debe fallar por CHECK:
--   * UPDATE empresa SET regimen = 'X' WHERE idempresa = 1;           -- ck_empresa_regimen
--   * UPDATE empresa SET categoria_rus = 3 WHERE idempresa = 1;       -- ck_empresa_categoria_rus
