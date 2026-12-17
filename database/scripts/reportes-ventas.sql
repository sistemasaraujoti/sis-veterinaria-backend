-- =====================================================================
-- Reportes de Ventas y utilidad (J02) - FASE 1-A (solo base de datos)
-- Repetible: DROP FUNCTION IF EXISTS + CREATE. No modifica tablas ni datos.
--
-- Criterios comunes (decididos en el diseno, ver seccion 49 del .md):
--   * Fecha del reporte = fecha_emision del comprobante (el dia impreso en la boleta).
--   * "Ventas vigentes" = estado 'E'. Las anuladas ('A') NO suman; solo salen en
--     fn_rep_ventas_anuladas.
--   * Los cambios de prenda NO alteran el comprobante, asi que los reportes muestran lo que dice
--     el comprobante (la prenda vendida originalmente). La DIFERENCIA cobrada en un cambio
--     (venta_cambio.diferencia, sin comprobante, no va a SUNAT) se muestra APARTE (2026-11-21):
--     por producto = fila marcada con 0 unidades; por medio, periodo y usuario = columna out_cambios.
--     REQUIERE haber ejecutado cambio-prenda.sql (tabla venta_cambio).
--   * Rango maximo 366 dias. Errores de validacion: U0021 (el backend los devuelve como 400).
--   * Los totales de dinero usan importe (lo cobrado). La utilidad usa valor_venta (sin IGV).
--
-- Funciones:
--   fn_rep_validar_rango            (auxiliar)
--   fn_rep_ventas_por_producto      producto + material + talla
--   fn_rep_ventas_por_medio_pago
--   fn_rep_ventas_por_periodo       por dia ('D') o por mes ('M')
--   fn_rep_ventas_por_usuario
--   fn_rep_ventas_por_cliente
--   fn_rep_ventas_por_categoria     categoria + material
--   fn_rep_ventas_anuladas
--   fn_rep_margen_utilidad          costo = preciocompra ACTUAL del producto (ver nota abajo)
--
-- Requiere: ventas-tablas.sql, caja-nombre-usuario.sql (fn_usuario_nombre_corto),
--           tipo-pago-tabla.sql y las tablas categorias, materiales, tallas, productos.
-- =====================================================================

DROP FUNCTION IF EXISTS fn_rep_validar_rango(DATE, DATE);
DROP FUNCTION IF EXISTS fn_rep_ventas_por_producto(DATE, DATE, CHAR, VARCHAR);
DROP FUNCTION IF EXISTS fn_rep_ventas_por_medio_pago(DATE, DATE);
DROP FUNCTION IF EXISTS fn_rep_ventas_por_periodo(DATE, DATE, CHAR);
DROP FUNCTION IF EXISTS fn_rep_ventas_por_usuario(DATE, DATE);
DROP FUNCTION IF EXISTS fn_rep_ventas_por_cliente(DATE, DATE);
DROP FUNCTION IF EXISTS fn_rep_ventas_por_categoria(DATE, DATE);
DROP FUNCTION IF EXISTS fn_rep_ventas_anuladas(DATE, DATE);
DROP FUNCTION IF EXISTS fn_rep_margen_utilidad(DATE, DATE, CHAR);


-- ---------------------------------------------------------------------
-- Auxiliar: valida el rango de fechas
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_validar_rango(p_desde DATE, p_hasta DATE)
RETURNS VOID
LANGUAGE plpgsql
IMMUTABLE
AS $body$
BEGIN
    IF p_desde IS NULL OR p_hasta IS NULL THEN
        RAISE EXCEPTION 'Indique las dos fechas del reporte' USING ERRCODE = 'U0021';
    END IF;
    IF p_desde > p_hasta THEN
        RAISE EXCEPTION 'La fecha "Desde" no puede ser posterior a "Hasta"' USING ERRCODE = 'U0021';
    END IF;
    IF p_hasta - p_desde + 1 > 366 THEN
        RAISE EXCEPTION 'El rango del reporte no puede pasar de 366 dias' USING ERRCODE = 'U0021';
    END IF;
END;
$body$;


-- ---------------------------------------------------------------------
-- 1) Ventas por producto, material, talla y medio de pago (una fila por cada medio con que se vendio)
--    Filtros opcionales: categoria (p_idcategoria) y usuario que vendio (p_codusuario = DNI).
--    Orden: mayor monto primero.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_ventas_por_producto(
    p_desde       DATE,
    p_hasta       DATE,
    p_idcategoria CHAR    DEFAULT NULL,
    p_codusuario  VARCHAR DEFAULT NULL)
RETURNS TABLE (
    out_idproducto   VARCHAR,
    out_descripcion  VARCHAR,
    out_categoria    VARCHAR,
    out_material     VARCHAR,
    out_talla        VARCHAR,
    out_medio        VARCHAR,
    out_unidades     BIGINT,
    out_total        NUMERIC,
    out_comprobantes BIGINT,
    out_es_cambio    BOOLEAN)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);

    -- Ademas de las boletas, una fila marcada (out_es_cambio) por cada prenda NUEVA, talla y medio
    -- con la diferencia cobrada en cambios de prenda (0 unidades: no es una prenda nueva vendida).
    RETURN QUERY
    SELECT x.a1, x.a2, x.a3, x.a4, x.a5, x.a6, x.a7, x.a8, x.a9, x.a10
      FROM (
    SELECT btrim(d.idproducto)::VARCHAR AS a1,
           btrim(MAX(d.descripcion))::VARCHAR AS a2,
           COALESCE(btrim(MAX(c.descripcion)), '')::VARCHAR AS a3,
           COALESCE(btrim(MAX(m.descripcion)), '')::VARCHAR AS a4,
           COALESCE(btrim(MAX(t.descripcion)), '')::VARCHAR AS a5,
           COALESCE(btrim(MAX(tp.descripcion)), '')::VARCHAR AS a6,
           SUM(d.cantidad)::BIGINT AS a7,
           SUM(d.importe) AS a8,
           COUNT(DISTINCT d.idventa) AS a9,
           FALSE AS a10
      FROM documento_venta_cabecera v
      JOIN documento_venta_detalle d ON d.idventa = v.idventa
      LEFT JOIN categorias c ON c.idcategoria = d.idcategoria
      LEFT JOIN materiales m ON m.idmaterial  = d.idmaterial
      LEFT JOIN tallas     t ON t.idtalla     = d.idtalla
      LEFT JOIN tipo_pago  tp ON tp.codigo    = v.codtipopago
     WHERE v.estado = 'E'
       AND v.fecha_emision BETWEEN p_desde AND p_hasta
       AND (p_idcategoria IS NULL OR d.idcategoria = p_idcategoria)
       AND (p_codusuario  IS NULL OR v.codusuario  = p_codusuario)
     GROUP BY d.idproducto, d.idcategoria, d.idmaterial, d.idtalla, v.codtipopago
    UNION ALL
    SELECT btrim(vc.ent_idproducto)::VARCHAR,
           COALESCE(btrim(MAX(pe.descripcion)), '')::VARCHAR,
           COALESCE(btrim(MAX(ce.descripcion)), '')::VARCHAR,
           COALESCE(btrim(MAX(me.descripcion)), '')::VARCHAR,
           COALESCE(btrim(MAX(te.descripcion)), '')::VARCHAR,
           COALESCE(btrim(MAX(tpe.descripcion)), '')::VARCHAR,
           0::BIGINT,
           SUM(vc.diferencia),
           0::BIGINT,
           TRUE
      FROM venta_cambio vc
      LEFT JOIN productos  pe ON pe.idproducto = vc.ent_idproducto AND pe.idcategoria = vc.ent_idcategoria
                             AND pe.idmaterial = vc.ent_idmaterial AND pe.idtalla = vc.ent_idtalla
      LEFT JOIN categorias ce ON ce.idcategoria = vc.ent_idcategoria
      LEFT JOIN materiales me ON me.idmaterial  = vc.ent_idmaterial
      LEFT JOIN tallas     te ON te.idtalla     = vc.ent_idtalla
      LEFT JOIN tipo_pago  tpe ON tpe.codigo    = vc.codtipopago
     WHERE vc.diferencia > 0
       AND vc.fecha >= p_desde AND vc.fecha < (p_hasta + 1)
       AND (p_idcategoria IS NULL OR vc.ent_idcategoria = p_idcategoria)
       AND (p_codusuario  IS NULL OR vc.codusuario      = p_codusuario)
     GROUP BY vc.ent_idproducto, vc.ent_idcategoria, vc.ent_idmaterial, vc.ent_idtalla, vc.codtipopago
      ) x
     ORDER BY x.a8 DESC, x.a1, x.a6, x.a10;
END;
$body$;


-- ---------------------------------------------------------------------
-- 2) Ventas por medio de pago
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_ventas_por_medio_pago(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    out_codtipopago  VARCHAR,
    out_medio        VARCHAR,
    out_comprobantes BIGINT,
    out_total        NUMERIC,
    out_cambios      NUMERIC)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);

    -- out_total = solo boletas; out_cambios = diferencia cobrada en cambios de prenda (sin comprobante).
    RETURN QUERY
    SELECT btrim(COALESCE(b.cod, k.cod))::VARCHAR,
           COALESCE(btrim(tp.descripcion), btrim(COALESCE(b.cod, k.cod)))::VARCHAR,
           COALESCE(b.comprobantes, 0)::BIGINT,
           COALESCE(b.total, 0),
           COALESCE(k.cambios, 0)
      FROM (SELECT v.codtipopago AS cod, COUNT(*) AS comprobantes, SUM(v.total) AS total
              FROM documento_venta_cabecera v
             WHERE v.estado = 'E'
               AND v.fecha_emision BETWEEN p_desde AND p_hasta
             GROUP BY v.codtipopago) b
      FULL JOIN (SELECT vc.codtipopago AS cod, SUM(vc.diferencia) AS cambios
                   FROM venta_cambio vc
                  WHERE vc.diferencia > 0
                    AND vc.fecha >= p_desde AND vc.fecha < (p_hasta + 1)
                  GROUP BY vc.codtipopago) k ON k.cod = b.cod
      LEFT JOIN tipo_pago tp ON tp.codigo = COALESCE(b.cod, k.cod)
     ORDER BY COALESCE(b.total, 0) + COALESCE(k.cambios, 0) DESC, COALESCE(b.cod, k.cod);
END;
$body$;


-- ---------------------------------------------------------------------
-- 3) Ventas por dia o por mes (p_agrupar = 'D' o 'M'; otro valor = error)
--    out_periodo es siempre una fecha: el dia, o el primer dia del mes.
--    Solo salen los periodos con ventas.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_ventas_por_periodo(
    p_desde   DATE,
    p_hasta   DATE,
    p_agrupar CHAR DEFAULT 'D')
RETURNS TABLE (
    out_periodo      DATE,
    out_comprobantes BIGINT,
    out_unidades     BIGINT,
    out_total        NUMERIC,
    out_cambios      NUMERIC)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);
    IF p_agrupar IS NULL OR upper(p_agrupar) NOT IN ('D', 'M') THEN
        RAISE EXCEPTION 'Agrupar por dia (D) o por mes (M)' USING ERRCODE = 'U0021';
    END IF;

    -- out_total = solo boletas; out_cambios = diferencia cobrada en cambios de prenda, en el dia
    -- (o mes) en que se hizo el cambio. Un periodo solo con cambios tambien sale.
    RETURN QUERY
    SELECT COALESCE(b.periodo, k.periodo),
           COALESCE(b.comprobantes, 0)::BIGINT,
           COALESCE(b.unidades, 0)::BIGINT,
           COALESCE(b.total, 0),
           COALESCE(k.cambios, 0)
      FROM (
    SELECT x.periodo,
           COUNT(*) AS comprobantes,
           SUM(x.unidades) AS unidades,
           SUM(x.total) AS total
      FROM (
            SELECT CASE WHEN upper(p_agrupar) = 'M'
                        THEN date_trunc('month', v.fecha_emision)::DATE
                        ELSE v.fecha_emision END AS periodo,
                   v.total,
                   (SELECT COALESCE(SUM(d.cantidad), 0) FROM documento_venta_detalle d WHERE d.idventa = v.idventa) AS unidades
              FROM documento_venta_cabecera v
             WHERE v.estado = 'E'
               AND v.fecha_emision BETWEEN p_desde AND p_hasta
           ) x
     GROUP BY x.periodo
      ) b
      FULL JOIN (SELECT CASE WHEN upper(p_agrupar) = 'M'
                             THEN date_trunc('month', vc.fecha)::DATE
                             ELSE vc.fecha::DATE END AS periodo,
                        SUM(vc.diferencia) AS cambios
                   FROM venta_cambio vc
                  WHERE vc.diferencia > 0
                    AND vc.fecha >= p_desde AND vc.fecha < (p_hasta + 1)
                  GROUP BY 1) k ON k.periodo = b.periodo
     ORDER BY COALESCE(b.periodo, k.periodo);
END;
$body$;


-- ---------------------------------------------------------------------
-- 4) Ventas por usuario (quien registro la venta). Nombre = "Nombre Apellido"
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_ventas_por_usuario(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    out_codusuario   VARCHAR,
    out_usuario      VARCHAR,
    out_comprobantes BIGINT,
    out_unidades     BIGINT,
    out_total        NUMERIC,
    out_cambios      NUMERIC)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);

    -- out_total = solo boletas; out_cambios = diferencia cobrada en cambios de prenda, atribuida al
    -- usuario que registro el cambio.
    RETURN QUERY
    SELECT COALESCE(b.codusuario, k.codusuario, '')::VARCHAR,
           CASE WHEN COALESCE(b.codusuario, k.codusuario) IS NULL THEN '(sin usuario)'
                ELSE fn_usuario_nombre_corto(COALESCE(b.codusuario, k.codusuario)) END::VARCHAR,
           COALESCE(b.comprobantes, 0)::BIGINT,
           COALESCE(b.unidades, 0)::BIGINT,
           COALESCE(b.total, 0),
           COALESCE(k.cambios, 0)
      FROM (
    SELECT x.codusuario,
           COUNT(*) AS comprobantes,
           SUM(x.unidades) AS unidades,
           SUM(x.total) AS total
      FROM (
            SELECT v.codusuario::VARCHAR AS codusuario,
                   v.total,
                   (SELECT COALESCE(SUM(d.cantidad), 0) FROM documento_venta_detalle d WHERE d.idventa = v.idventa) AS unidades
              FROM documento_venta_cabecera v
             WHERE v.estado = 'E'
               AND v.fecha_emision BETWEEN p_desde AND p_hasta
           ) x
     GROUP BY x.codusuario
      ) b
      FULL JOIN (SELECT vc.codusuario::VARCHAR AS codusuario, SUM(vc.diferencia) AS cambios
                   FROM venta_cambio vc
                  WHERE vc.diferencia > 0
                    AND vc.fecha >= p_desde AND vc.fecha < (p_hasta + 1)
                  GROUP BY vc.codusuario) k ON k.codusuario = b.codusuario
     ORDER BY COALESCE(b.total, 0) + COALESCE(k.cambios, 0) DESC;
END;
$body$;


-- ---------------------------------------------------------------------
-- 5) Ventas por cliente (agrupa por idcliente; usa el nombre copiado en el comprobante mas reciente)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_ventas_por_cliente(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    out_idcliente       BIGINT,
    out_numdoc          VARCHAR,
    out_cliente         VARCHAR,
    out_comprobantes    BIGINT,
    out_total           NUMERIC,
    out_ultima_compra   DATE)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);

    RETURN QUERY
    SELECT v.idcliente,
           (array_agg(btrim(v.cliente_numdoc) ORDER BY v.fecha_emision DESC, v.idventa DESC))[1]::VARCHAR,
           (array_agg(btrim(v.cliente_nombre) ORDER BY v.fecha_emision DESC, v.idventa DESC))[1]::VARCHAR,
           COUNT(*),
           SUM(v.total),
           MAX(v.fecha_emision)
      FROM documento_venta_cabecera v
     WHERE v.estado = 'E'
       AND v.fecha_emision BETWEEN p_desde AND p_hasta
     GROUP BY v.idcliente
     ORDER BY SUM(v.total) DESC, v.idcliente;
END;
$body$;


-- ---------------------------------------------------------------------
-- 6) Ventas por categoria y material
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_ventas_por_categoria(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    out_categoria    VARCHAR,
    out_material     VARCHAR,
    out_unidades     BIGINT,
    out_total        NUMERIC,
    out_comprobantes BIGINT)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);

    RETURN QUERY
    SELECT COALESCE(btrim(MAX(c.descripcion)), '')::VARCHAR,
           COALESCE(btrim(MAX(m.descripcion)), '')::VARCHAR,
           SUM(d.cantidad)::BIGINT,
           SUM(d.importe),
           COUNT(DISTINCT d.idventa)
      FROM documento_venta_cabecera v
      JOIN documento_venta_detalle d ON d.idventa = v.idventa
      LEFT JOIN categorias c ON c.idcategoria = d.idcategoria
      LEFT JOIN materiales m ON m.idmaterial  = d.idmaterial
     WHERE v.estado = 'E'
       AND v.fecha_emision BETWEEN p_desde AND p_hasta
     GROUP BY d.idcategoria, d.idmaterial
     ORDER BY SUM(d.importe) DESC, d.idcategoria, d.idmaterial;
END;
$body$;


-- ---------------------------------------------------------------------
-- 7) Ventas anuladas (por fecha de emision del comprobante)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_ventas_anuladas(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    out_idventa           BIGINT,
    out_comprobante       VARCHAR,
    out_fecha_emision     DATE,
    out_cliente           VARCHAR,
    out_total             NUMERIC,
    out_fecha_anulacion   TIMESTAMP,
    out_usuario_anulacion VARCHAR,
    out_motivo            VARCHAR)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);

    RETURN QUERY
    SELECT v.idventa,
           (btrim(v.serie) || '-' || lpad(v.numero::TEXT, 8, '0'))::VARCHAR,
           v.fecha_emision,
           btrim(v.cliente_nombre)::VARCHAR,
           v.total,
           v.fecha_anulacion,
           CASE WHEN v.usuario_anulacion IS NULL THEN ''
                ELSE fn_usuario_nombre_corto(v.usuario_anulacion) END::VARCHAR,
           COALESCE(v.motivo_anulacion, '')::VARCHAR
      FROM documento_venta_cabecera v
     WHERE v.estado = 'A'
       AND v.fecha_emision BETWEEN p_desde AND p_hasta
     ORDER BY v.fecha_emision, v.serie, v.numero;
END;
$body$;


-- ---------------------------------------------------------------------
-- 8) Margen y utilidad por producto (p_nivel = 'P' producto, 'T' producto+talla)
--    NOTA IMPORTANTE: el costo es el preciocompra ACTUAL de `productos` (el sistema no guarda el
--    costo al vender). Si el precio de compra cambio despues, el margen de ventas antiguas se mueve.
--    out_sin_costo = TRUE cuando alguna linea vendida tiene preciocompra = 0: su utilidad esta inflada.
--    Utilidad = valor_venta (sin IGV) - costo.
-- ---------------------------------------------------------------------
-- Al agregar out_categoria cambia el tipo de retorno: hay que borrar la funcion antes de recrearla.
DROP FUNCTION IF EXISTS fn_rep_margen_utilidad(DATE, DATE, CHAR);
CREATE OR REPLACE FUNCTION fn_rep_margen_utilidad(
    p_desde DATE,
    p_hasta DATE,
    p_nivel CHAR DEFAULT 'P')
RETURNS TABLE (
    out_idproducto  VARCHAR,
    out_descripcion VARCHAR,
    out_talla       VARCHAR,
    out_unidades    BIGINT,
    out_venta       NUMERIC,
    out_costo       NUMERIC,
    out_utilidad    NUMERIC,
    out_margen_pct  NUMERIC,
    out_sin_costo   BOOLEAN,
    out_categoria   VARCHAR)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);
    IF p_nivel IS NULL OR upper(p_nivel) NOT IN ('P', 'T') THEN
        RAISE EXCEPTION 'Nivel del reporte: producto (P) o producto y talla (T)' USING ERRCODE = 'U0021';
    END IF;

    RETURN QUERY
    SELECT btrim(d.idproducto)::VARCHAR,
           btrim(MAX(d.descripcion))::VARCHAR,
           CASE WHEN upper(p_nivel) = 'T' THEN COALESCE(btrim(MAX(t.descripcion)), '') ELSE '' END::VARCHAR,
           SUM(d.cantidad)::BIGINT,
           SUM(d.valor_venta),
           SUM(d.cantidad * COALESCE(p.preciocompra, 0)),
           SUM(d.valor_venta) - SUM(d.cantidad * COALESCE(p.preciocompra, 0)),
           CASE WHEN SUM(d.valor_venta) = 0 THEN 0
                ELSE ROUND((SUM(d.valor_venta) - SUM(d.cantidad * COALESCE(p.preciocompra, 0)))
                           / SUM(d.valor_venta) * 100, 1) END,
           bool_or(COALESCE(p.preciocompra, 0) = 0),
           COALESCE(btrim(MAX(c.descripcion)), '')::VARCHAR
      FROM documento_venta_cabecera v
      JOIN documento_venta_detalle d ON d.idventa = v.idventa
      LEFT JOIN categorias c ON c.idcategoria = d.idcategoria
      LEFT JOIN productos p ON p.idproducto = d.idproducto
                           AND p.idcategoria = d.idcategoria
                           AND p.idmaterial  = d.idmaterial
                           AND p.idtalla     = d.idtalla
      LEFT JOIN tallas t ON t.idtalla = d.idtalla
     WHERE v.estado = 'E'
       AND v.fecha_emision BETWEEN p_desde AND p_hasta
     GROUP BY d.idproducto,
              CASE WHEN upper(p_nivel) = 'T' THEN d.idtalla ELSE NULL END
     ORDER BY (SUM(d.valor_venta) - SUM(d.cantidad * COALESCE(p.preciocompra, 0))) DESC, d.idproducto;
END;
$body$;


-- =====================================================================
-- PRUEBAS (ejecutar una por una; solo leen datos)
-- =====================================================================
-- SELECT * FROM fn_rep_ventas_por_producto(DATE '2026-01-01', CURRENT_DATE);
-- SELECT * FROM fn_rep_ventas_por_producto(DATE '2026-01-01', CURRENT_DATE, '001');       -- una categoria
-- SELECT * FROM fn_rep_ventas_por_medio_pago(DATE '2026-01-01', CURRENT_DATE);
-- SELECT * FROM fn_rep_ventas_por_periodo(DATE '2026-01-01', CURRENT_DATE, 'D');
-- SELECT * FROM fn_rep_ventas_por_periodo(DATE '2026-01-01', CURRENT_DATE, 'M');
-- SELECT * FROM fn_rep_ventas_por_usuario(DATE '2026-01-01', CURRENT_DATE);
-- SELECT * FROM fn_rep_ventas_por_cliente(DATE '2026-01-01', CURRENT_DATE);
-- SELECT * FROM fn_rep_ventas_por_categoria(DATE '2026-01-01', CURRENT_DATE);
-- SELECT * FROM fn_rep_ventas_anuladas(DATE '2026-01-01', CURRENT_DATE);
-- SELECT * FROM fn_rep_margen_utilidad(DATE '2026-01-01', CURRENT_DATE, 'P');
-- SELECT * FROM fn_rep_margen_utilidad(DATE '2026-01-01', CURRENT_DATE, 'T');
--
-- Control cruzado (los totales de los reportes 1, 2, 3, 4, 5 y 6 deben dar lo mismo):
-- SELECT SUM(total) FROM documento_venta_cabecera WHERE estado = 'E';
--
-- Deben FALLAR con U0021:
-- SELECT * FROM fn_rep_ventas_por_producto(DATE '2026-11-10', DATE '2026-11-01');         -- Desde > Hasta
-- SELECT * FROM fn_rep_ventas_por_producto(DATE '2024-01-01', DATE '2026-11-13');         -- mas de 366 dias
-- SELECT * FROM fn_rep_ventas_por_periodo(DATE '2026-11-01', DATE '2026-11-13', 'X');     -- agrupar invalido
