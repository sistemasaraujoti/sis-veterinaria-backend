-- =====================================================================
-- Ventas: cabecera, detalle y registro transaccional (2026-10-22) - SOLO BASE DE DATOS
-- Requiere: comprobantes-tabla.sql, comprobante-serie.sql, tipo-pago-tabla.sql,
--           clientes-tabla.sql, empresa-tabla.sql y movimiento_stock (con idmaterial).
--
-- Decisiones (acordadas con el usuario):
--   * Los precios INCLUYEN IGV:  total = suma del detalle,
--       valor_venta (base) = round(importe / (1 + tasa), 2),  igv = importe - valor_venta.
--   * La tasa sale de empresa.igv y se COPIA en la venta (igv_porcentaje). La nota de venta
--     (codigo 00) no lleva IGV: tasa 0, igv 0, afectacion_igv NULL.
--   * El IGV de la cabecera es la SUMA del IGV de las lineas (no un recalculo del total).
--   * Se copian cliente, descripcion de cada producto y moneda: el comprobante no cambia
--     si despues cambian el cliente, el producto o la empresa.
--   * estado: 'E' emitida, 'A' anulada (la anulacion se construira despues; las columnas ya estan).
--   * Una venta no puede repetir el mismo producto+material+talla en dos lineas.
--   * Boleta (03) de S/ 700 o mas: el cliente debe estar identificado (no "CLIENTES VARIOS").
--     Factura (01): el cliente debe tener RUC.
--   * movimiento_stock.idreferencia = numero legible (F001-00000012); el detalle guarda
--     idmovimiento para que la anulacion devuelva exactamente lo que se desconto.
--   * Un solo local: no hay codlocal.
--   * Fecha de emision: se guarda la que llegue. PENDIENTE (permisos por usuario): decidir
--     quien puede usar fechas pasadas; el punto exacto esta marcado en fn_registrar_venta.
--
-- Codigo de error (ERRCODE) que el backend debera capturar:
--   U0014 = venta invalida (el mensaje dice cual: stock, cliente, pago, producto, etc.)
--   U0013 = serie inexistente, deshabilitada o agotada (viene de fn_siguiente_correlativo)
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) Cabecera
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS public.documento_venta_cabecera
(
    idventa             bigint GENERATED ALWAYS AS IDENTITY,

    -- Numero del comprobante
    codigo              char(2)       NOT NULL,   -- 00 nota de venta, 01 factura, 03 boleta
    serie               char(4)       NOT NULL,
    numero              integer       NOT NULL,
    fecha_emision       date          NOT NULL,

    -- Cliente (idcliente + copia al momento de emitir)
    idcliente           bigint        NOT NULL,
    cliente_tipodoc     char(1)       NOT NULL,
    cliente_numdoc      varchar(15)   NOT NULL,
    cliente_nombre      varchar(250)  NOT NULL,
    cliente_direccion   varchar(250)  NULL,

    -- Importes (precios con IGV incluido)
    moneda              char(3)       NOT NULL DEFAULT 'PEN',
    igv_porcentaje      numeric(5,4)  NOT NULL,
    total_gravado       numeric(12,2) NOT NULL,   -- base imponible (total sin IGV)
    igv                 numeric(12,2) NOT NULL,
    total               numeric(12,2) NOT NULL,

    -- Pago
    codtipopago         char(2)       NOT NULL,
    monto_recibido      numeric(12,2) NULL,       -- solo efectivo
    vuelto              numeric(12,2) NULL,       -- solo efectivo

    observacion         varchar(250)  NULL,

    -- Estado y anulacion
    estado              char(1)       NOT NULL DEFAULT 'E',
    fecha_anulacion     timestamp     NULL,
    usuario_anulacion   varchar(20)   NULL,
    motivo_anulacion    varchar(250)  NULL,

    -- Control (igual que las otras tablas)
    codusuario          varchar(20)   NULL,
    fecharegistro       timestamp     NULL DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion   timestamp     NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_documento_venta_cabecera PRIMARY KEY (idventa),
    CONSTRAINT uq_documento_venta_numero UNIQUE (codigo, serie, numero),

    CONSTRAINT fk_dvc_serie   FOREIGN KEY (codigo, serie) REFERENCES public.comprobante_serie (codigo, serie),
    CONSTRAINT fk_dvc_cliente FOREIGN KEY (idcliente)     REFERENCES public.clientes (idcliente),
    CONSTRAINT fk_dvc_tipopago FOREIGN KEY (codtipopago)  REFERENCES public.tipo_pago (codigo),

    CONSTRAINT ck_dvc_numero  CHECK (numero BETWEEN 1 AND 99999999),
    CONSTRAINT ck_dvc_estado  CHECK (estado IN ('E', 'A')),
    CONSTRAINT ck_dvc_importes CHECK (
        total_gravado >= 0 AND igv >= 0 AND total > 0 AND total = total_gravado + igv),
    CONSTRAINT ck_dvc_igv_pct CHECK (igv_porcentaje >= 0),
    CONSTRAINT ck_dvc_pago CHECK (
        (monto_recibido IS NULL AND vuelto IS NULL)
        OR (monto_recibido IS NOT NULL AND vuelto IS NOT NULL
            AND monto_recibido >= total AND vuelto = monto_recibido - total)),
    CONSTRAINT ck_dvc_anulacion CHECK (
        estado = 'E'
        OR (fecha_anulacion IS NOT NULL AND usuario_anulacion IS NOT NULL AND motivo_anulacion IS NOT NULL))
);

CREATE INDEX IF NOT EXISTS ix_dvc_fecha_emision ON public.documento_venta_cabecera (fecha_emision);
CREATE INDEX IF NOT EXISTS ix_dvc_cliente       ON public.documento_venta_cabecera (idcliente);


-- ---------------------------------------------------------------------
-- 2) Detalle
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS public.documento_venta_detalle
(
    idventa           bigint        NOT NULL,
    item              smallint      NOT NULL,     -- numero de linea: 1, 2, 3...

    idproducto        varchar(8)    NOT NULL,
    idcategoria       char(3)       NOT NULL,
    idmaterial        char(3)       NOT NULL,
    idtalla           char(3)       NOT NULL,
    descripcion       varchar(150)  NOT NULL,     -- copia del nombre al vender

    cantidad          integer       NOT NULL,
    precio_unitario   numeric(12,2) NOT NULL,     -- cobrado, con IGV incluido
    valor_unitario    numeric(12,4) NOT NULL,     -- precio_unitario sin IGV
    importe           numeric(12,2) NOT NULL,     -- cantidad x precio_unitario (con IGV)
    valor_venta       numeric(12,2) NOT NULL,     -- importe sin IGV (base de la linea)
    igv               numeric(12,2) NOT NULL,     -- IGV de la linea
    afectacion_igv    char(2)       NULL,         -- catalogo 07 SUNAT: 10 gravado; NULL en nota de venta

    idmovimiento      bigint        NOT NULL,     -- salida de stock que genero esta linea

    CONSTRAINT pk_documento_venta_detalle PRIMARY KEY (idventa, item),
    CONSTRAINT uq_dvd_producto UNIQUE (idventa, idproducto, idcategoria, idmaterial, idtalla),

    CONSTRAINT fk_dvd_venta FOREIGN KEY (idventa)
        REFERENCES public.documento_venta_cabecera (idventa),
    CONSTRAINT fk_dvd_producto FOREIGN KEY (idproducto, idcategoria, idmaterial, idtalla)
        REFERENCES public.productos (idproducto, idcategoria, idmaterial, idtalla),
    CONSTRAINT fk_dvd_movimiento FOREIGN KEY (idmovimiento)
        REFERENCES public.movimiento_stock (idmovimiento),

    CONSTRAINT ck_dvd_item     CHECK (item > 0),
    CONSTRAINT ck_dvd_cantidad CHECK (cantidad > 0),
    CONSTRAINT ck_dvd_precio   CHECK (precio_unitario > 0 AND valor_unitario > 0),
    CONSTRAINT ck_dvd_importe  CHECK (importe = cantidad * precio_unitario),
    CONSTRAINT ck_dvd_igv      CHECK (igv >= 0 AND valor_venta >= 0 AND importe = valor_venta + igv),
    CONSTRAINT ck_dvd_afectacion CHECK (afectacion_igv IS NULL OR afectacion_igv IN ('10', '20', '30'))
);

-- Historial de ventas de un producto
CREATE INDEX IF NOT EXISTS ix_dvd_producto
    ON public.documento_venta_detalle (idproducto, idcategoria, idmaterial, idtalla);


-- ---------------------------------------------------------------------
-- 3) fn_registrar_venta: toma el correlativo, guarda cabecera y detalle y descuenta el
--    stock (con su movimiento de kardex) en UNA sola transaccion. Si algo falla, no queda
--    nada (ni siquiera el numero de comprobante).
--
--    p_items (jsonb): [{"idproducto":"ABC","idmaterial":"001","idtalla":"M","cantidad":2,"precio":35.50}, ...]
--      El precio es el unitario con IGV incluido. La categoria se toma de productos.
--    Efectivo ('01'): p_monto_recibido es obligatorio y debe cubrir el total. Con otro medio
--      de pago se ignora (monto_recibido y vuelto quedan NULL).
--    Devuelve una fila con la venta registrada.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS fn_registrar_venta(VARCHAR, VARCHAR, DATE, BIGINT, VARCHAR, NUMERIC, VARCHAR, TIMESTAMP, VARCHAR, JSONB);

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
    c_boleta_minimo CONSTANT NUMERIC := 700;   -- desde aqui la boleta exige cliente identificado
    c_efectivo      CONSTANT CHAR(2) := '01';  -- tipo_pago.codigo de EFECTIVO

    v_essunat    BOOLEAN;
    v_requiereruc BOOLEAN;
    v_tasa       NUMERIC(5,4);
    v_moneda     CHAR(3);

    v_cli        RECORD;
    v_cli_nombre VARCHAR(250);

    v_cuantos    INTEGER;
    v_distintos  INTEGER;
    v_invalidos  INTEGER;

    v_total      NUMERIC(12,2);
    v_gravado    NUMERIC(12,2);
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

    -- ---- Empresa: tasa de IGV y moneda ----------------------------------------
    SELECT e.igv, e.codmoneda INTO v_tasa, v_moneda FROM empresa e WHERE e.idempresa = 1;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Faltan los datos de la empresa (Configuración > Empresa)' USING ERRCODE = 'U0014';
    END IF;
    IF p_codigo = '00' THEN
        v_tasa := 0;   -- la nota de venta no lleva IGV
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
         moneda, igv_porcentaje, total_gravado, igv, total,
         codtipopago, monto_recibido, vuelto, observacion,
         estado, codusuario, fecharegistro, fechamodificacion)
    VALUES
        (p_codigo, p_serie, v_numero, p_fecha_emision,
         p_idcliente, v_cli.tipodocumento, v_cli.numerodocumento, v_cli_nombre, v_cli.direccion,
         v_moneda, v_tasa, v_gravado, v_igv, v_total,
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
             CASE WHEN p_codigo = '00' THEN NULL ELSE '10' END,
             v_idmov);
    END LOOP;

    RETURN QUERY SELECT v_idventa, p_codigo::CHAR(2), p_serie::CHAR(4), v_numero, v_total, v_vuelto;
END;
$function$;


-- =====================================================================
-- PRUEBAS (ejecutar cada bloque por separado; todos terminan en ROLLBACK)
-- Ajustar los codigos de producto a filas que existan con stock:
--   SELECT idproducto, idmaterial, idtalla, stock, precioventa FROM productos WHERE stock > 2 LIMIT 5;
--   SELECT idcliente FROM clientes WHERE tipodocumento = '0';     -- CLIENTES VARIOS
-- =====================================================================
-- BEGIN;
--   SELECT * FROM fn_registrar_venta('03', 'B001', CURRENT_DATE, (SELECT idcliente FROM clientes WHERE tipodocumento = '0'),
--          '01', 100, NULL, now()::timestamp, '12345678',
--          '[{"idproducto":"XXXXXXXX","idmaterial":"001","idtalla":"TAL","cantidad":2,"precio":35.50}]'::jsonb);
--   SELECT * FROM documento_venta_cabecera ORDER BY idventa DESC LIMIT 1;   -- total 71.00, gravado 60.17, igv 10.83, vuelto 29.00
--   SELECT * FROM documento_venta_detalle  ORDER BY idventa DESC;
--   SELECT * FROM movimiento_stock ORDER BY idmovimiento DESC LIMIT 1;      -- 'S' / 'VENTA' / 'B001-00000001'
--   SELECT stock FROM productos WHERE idproducto = 'XXXXXXXX';              -- bajo 2
-- ROLLBACK;                                                                  -- todo vuelve (serie en 0 otra vez)
--
-- Cada una debe fallar con U0014 (ejecutar por separado, dentro de BEGIN ... ROLLBACK):
--   * cantidad mayor al stock                        -> "Stock insuficiente..."
--   * mismo producto dos veces en p_items            -> "no puede repetirse"
--   * boleta de 700 o mas con CLIENTES VARIOS        -> "exige identificar al cliente"
--   * factura ('01', 'F001') con cliente sin RUC     -> "La factura exige un cliente con RUC"
--   * efectivo con p_monto_recibido menor al total   -> "El monto recibido ... no cubre el total"
--   * nota de venta ('00','N001'): igv = 0, afectacion_igv NULL, total_gravado = total
