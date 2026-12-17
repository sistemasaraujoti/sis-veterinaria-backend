-- =====================================================================
-- Reportes de Inventario (J03) - FASE 2-A (solo base de datos)
-- Repetible: DROP FUNCTION IF EXISTS + CREATE. No modifica tablas ni datos.
-- REQUIERE haber ejecutado antes reportes-ventas.sql (usa fn_rep_validar_rango) y
-- caja-nombre-usuario.sql (fn_usuario_nombre_corto).
--
-- Funciones:
--   fn_rep_stock_bajo              productos agotados o bajo su stock minimo (hoy)
--   fn_rep_stock_valorizado        stock actual a precio de compra y a precio de venta (hoy)
--   fn_rep_sin_movimiento          productos con stock que no se venden hace X dias
--   fn_rep_movimientos_por_origen  entradas y salidas del periodo agrupadas por origen
--   fn_rep_kardex                  movimientos de un producto con su saldo
--
-- Criterios:
--   * Stock bajo, valorizado y sin movimiento hablan del stock ACTUAL (foto de hoy), no de una fecha pasada.
--   * "Venta" para el reporte sin movimiento = salida con origen 'VENTA' o 'CAMBIO SALIDA'.
--     Una venta anulada sigue contando como ultima venta (su anulacion es una entrada aparte).
--   * Errores de validacion: U0021 (el backend los devuelve como 400).
--
-- NOTA: "Entradas por proveedor" NO se puede construir con los datos actuales: movimiento_stock no
--   guarda proveedor y el modulo Compras (F01) todavia no existe. Se ofrece en su lugar
--   fn_rep_movimientos_por_origen (de donde entra y a donde sale el stock).
-- =====================================================================

DROP FUNCTION IF EXISTS fn_rep_stock_bajo(CHAR, CHAR);
DROP FUNCTION IF EXISTS fn_rep_stock_valorizado(CHAR, CHAR);
DROP FUNCTION IF EXISTS fn_rep_sin_movimiento(INTEGER, DATE);
DROP FUNCTION IF EXISTS fn_rep_movimientos_por_origen(DATE, DATE);
DROP FUNCTION IF EXISTS fn_rep_kardex(VARCHAR, DATE, DATE, CHAR, CHAR);


-- ---------------------------------------------------------------------
-- 1) Stock bajo o agotado (solo productos habilitados)
--    p_filtro: 'T' agotados y bajos (defecto), 'A' solo agotados (stock 0), 'B' solo bajos (0 < stock <= minimo)
--    Faltante = stock minimo - stock (0 si el minimo es 0).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_stock_bajo(
    p_filtro      CHAR DEFAULT 'T',
    p_idcategoria CHAR DEFAULT NULL)
RETURNS TABLE (
    out_idproducto  VARCHAR,
    out_descripcion VARCHAR,
    out_categoria   VARCHAR,
    out_material    VARCHAR,
    out_talla       VARCHAR,
    out_stock       INTEGER,
    out_stockminimo INTEGER,
    out_faltante    INTEGER,
    out_situacion   VARCHAR)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    IF p_filtro IS NULL OR upper(p_filtro) NOT IN ('T', 'A', 'B') THEN
        RAISE EXCEPTION 'Filtro de stock: todos (T), agotados (A) o bajos (B)' USING ERRCODE = 'U0021';
    END IF;

    RETURN QUERY
    SELECT btrim(p.idproducto)::VARCHAR,
           btrim(p.descripcion)::VARCHAR,
           COALESCE(btrim(c.descripcion), '')::VARCHAR,
           COALESCE(btrim(m.descripcion), '')::VARCHAR,
           COALESCE(btrim(t.descripcion), '')::VARCHAR,
           p.stock,
           p.stockminimo,
           GREATEST(p.stockminimo - p.stock, 0),
           (CASE WHEN p.stock = 0 THEN 'Agotado' ELSE 'Bajo' END)::VARCHAR
      FROM productos p
      LEFT JOIN categorias c ON c.idcategoria = p.idcategoria
      LEFT JOIN materiales m ON m.idmaterial  = p.idmaterial
      LEFT JOIN tallas     t ON t.idtalla     = p.idtalla
     WHERE p.estado = TRUE
       AND p.stock <= p.stockminimo
       AND (upper(p_filtro) = 'T'
            OR (upper(p_filtro) = 'A' AND p.stock = 0)
            OR (upper(p_filtro) = 'B' AND p.stock > 0))
       AND (p_idcategoria IS NULL OR p.idcategoria = p_idcategoria)
     ORDER BY (p.stock = 0) DESC, GREATEST(p.stockminimo - p.stock, 0) DESC, p.idproducto, p.idmaterial, p.idtalla;
END;
$body$;


-- ---------------------------------------------------------------------
-- 2) Stock valorizado (solo filas con stock > 0, habilitadas o no)
--    p_nivel: 'P' por producto (defecto: suma tallas y materiales), 'T' por producto, material y talla
--    valor a costo = stock x preciocompra; valor a venta = stock x precioventa;
--    utilidad potencial = valor a venta - valor a costo.
--    out_sin_costo = TRUE si algun producto sumado tiene preciocompra = 0 (el valor a costo queda corto).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_stock_valorizado(
    p_nivel       CHAR DEFAULT 'P',
    p_idcategoria CHAR DEFAULT NULL)
RETURNS TABLE (
    out_idproducto  VARCHAR,
    out_descripcion VARCHAR,
    out_categoria   VARCHAR,
    out_material    VARCHAR,
    out_talla       VARCHAR,
    out_unidades    BIGINT,
    out_valor_costo NUMERIC,
    out_valor_venta NUMERIC,
    out_utilidad    NUMERIC,
    out_sin_costo   BOOLEAN)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    IF p_nivel IS NULL OR upper(p_nivel) NOT IN ('P', 'T') THEN
        RAISE EXCEPTION 'Nivel del reporte: producto (P) o producto, material y talla (T)' USING ERRCODE = 'U0021';
    END IF;

    RETURN QUERY
    SELECT btrim(p.idproducto)::VARCHAR,
           btrim(MAX(p.descripcion))::VARCHAR,
           COALESCE(btrim(MAX(c.descripcion)), '')::VARCHAR,
           (CASE WHEN upper(p_nivel) = 'T' THEN COALESCE(btrim(MAX(m.descripcion)), '') ELSE '' END)::VARCHAR,
           (CASE WHEN upper(p_nivel) = 'T' THEN COALESCE(btrim(MAX(t.descripcion)), '') ELSE '' END)::VARCHAR,
           SUM(p.stock)::BIGINT,
           SUM(p.stock * p.preciocompra),
           SUM(p.stock * p.precioventa),
           SUM(p.stock * p.precioventa) - SUM(p.stock * p.preciocompra),
           bool_or(p.preciocompra = 0)
      FROM productos p
      LEFT JOIN categorias c ON c.idcategoria = p.idcategoria
      LEFT JOIN materiales m ON m.idmaterial  = p.idmaterial
      LEFT JOIN tallas     t ON t.idtalla     = p.idtalla
     WHERE p.stock > 0
       AND (p_idcategoria IS NULL OR p.idcategoria = p_idcategoria)
     GROUP BY p.idproducto, p.idcategoria,
              CASE WHEN upper(p_nivel) = 'T' THEN p.idmaterial ELSE NULL END,
              CASE WHEN upper(p_nivel) = 'T' THEN p.idtalla    ELSE NULL END
     ORDER BY SUM(p.stock * p.preciocompra) DESC, p.idproducto;
END;
$body$;


-- ---------------------------------------------------------------------
-- 3) Productos con stock que no se venden hace p_dias o mas (mercaderia parada)
--    p_dias: 1 a 3650 (defecto 60). p_hoy: el dia de hoy en hora de Lima (lo pasa el backend).
--    dias sin ventas = p_hoy - (ultima venta, o si nunca se vendio, la primera entrada de stock,
--    o la fecha de registro del producto).
--    out_nunca_vendido = TRUE si no tiene ninguna salida por venta.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_sin_movimiento(
    p_dias INTEGER DEFAULT 60,
    p_hoy  DATE    DEFAULT NULL)
RETURNS TABLE (
    out_idproducto    VARCHAR,
    out_descripcion   VARCHAR,
    out_categoria     VARCHAR,
    out_material      VARCHAR,
    out_talla         VARCHAR,
    out_stock         INTEGER,
    out_valor_costo   NUMERIC,
    out_ultima_venta  DATE,
    out_dias          INTEGER,
    out_nunca_vendido BOOLEAN)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    IF p_hoy IS NULL THEN
        RAISE EXCEPTION 'Falta la fecha de hoy' USING ERRCODE = 'U0021';
    END IF;
    IF p_dias IS NULL OR p_dias < 1 OR p_dias > 3650 THEN
        RAISE EXCEPTION 'Los dias sin ventas deben estar entre 1 y 3650' USING ERRCODE = 'U0021';
    END IF;

    RETURN QUERY
    SELECT x.idproducto, x.descripcion, x.categoria, x.material, x.talla, x.stock, x.valor_costo,
           x.ultima_venta,
           (p_hoy - COALESCE(x.ultima_venta, x.primera_entrada, x.registro))::INTEGER,
           (x.ultima_venta IS NULL)
      FROM (
            SELECT btrim(p.idproducto)::VARCHAR                       AS idproducto,
                   btrim(p.descripcion)::VARCHAR                      AS descripcion,
                   COALESCE(btrim(c.descripcion), '')::VARCHAR        AS categoria,
                   COALESCE(btrim(m.descripcion), '')::VARCHAR        AS material,
                   COALESCE(btrim(t.descripcion), '')::VARCHAR        AS talla,
                   p.stock                                            AS stock,
                   (p.stock * p.preciocompra)                         AS valor_costo,
                   (SELECT MAX(mv.fecha)::DATE FROM movimiento_stock mv
                     WHERE mv.idproducto = p.idproducto AND mv.idcategoria = p.idcategoria
                       AND mv.idmaterial = p.idmaterial AND mv.idtalla = p.idtalla
                       AND mv.tipo = 'S' AND mv.origen IN ('VENTA', 'CAMBIO SALIDA'))  AS ultima_venta,
                   (SELECT MIN(mv.fecha)::DATE FROM movimiento_stock mv
                     WHERE mv.idproducto = p.idproducto AND mv.idcategoria = p.idcategoria
                       AND mv.idmaterial = p.idmaterial AND mv.idtalla = p.idtalla
                       AND mv.tipo = 'E')                                               AS primera_entrada,
                   COALESCE(p.fecharegistro::DATE, p_hoy)             AS registro
              FROM productos p
              LEFT JOIN categorias c ON c.idcategoria = p.idcategoria
              LEFT JOIN materiales m ON m.idmaterial  = p.idmaterial
              LEFT JOIN tallas     t ON t.idtalla     = p.idtalla
             WHERE p.stock > 0
           ) x
     WHERE (p_hoy - COALESCE(x.ultima_venta, x.primera_entrada, x.registro)) >= p_dias
     ORDER BY (p_hoy - COALESCE(x.ultima_venta, x.primera_entrada, x.registro)) DESC, x.valor_costo DESC, x.idproducto;
END;
$body$;


-- ---------------------------------------------------------------------
-- 4) Movimientos del periodo por origen (STOCK INICIAL, AJUSTE, VENTA, ANULACION VENTA, CAMBIO ENTRADA/SALIDA...)
--    Reemplaza a "entradas por proveedor" (ver nota arriba). Unidades, no dinero.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_movimientos_por_origen(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    out_origen      VARCHAR,
    out_movimientos BIGINT,
    out_entradas    BIGINT,
    out_salidas     BIGINT)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);

    RETURN QUERY
    SELECT btrim(mv.origen)::VARCHAR,
           COUNT(*),
           COALESCE(SUM(CASE WHEN mv.tipo = 'E' THEN mv.cantidad END), 0)::BIGINT,
           COALESCE(SUM(CASE WHEN mv.tipo = 'S' THEN mv.cantidad END), 0)::BIGINT
      FROM movimiento_stock mv
     WHERE mv.fecha >= p_desde
       AND mv.fecha <  (p_hasta + 1)
     GROUP BY mv.origen
     ORDER BY COUNT(*) DESC, mv.origen;
END;
$body$;


-- ---------------------------------------------------------------------
-- 5) Kardex de un producto (codigo): cada movimiento con su saldo (stock posterior)
--    Filtros opcionales: material y talla (NULL = todos). Como un codigo puede tener varios materiales y
--    tallas y cada uno lleva su propio saldo, se ordena por material, talla, fecha.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_kardex(
    p_idproducto VARCHAR,
    p_desde      DATE,
    p_hasta      DATE,
    p_idmaterial CHAR DEFAULT NULL,
    p_idtalla    CHAR DEFAULT NULL)
RETURNS TABLE (
    out_material   VARCHAR,
    out_talla      VARCHAR,
    out_fecha      TIMESTAMP,
    out_concepto   VARCHAR,
    out_referencia VARCHAR,
    out_entrada    INTEGER,
    out_salida     INTEGER,
    out_saldo      INTEGER,
    out_usuario    VARCHAR)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);
    IF p_idproducto IS NULL OR btrim(p_idproducto) = '' THEN
        RAISE EXCEPTION 'Indique el codigo del producto' USING ERRCODE = 'U0021';
    END IF;

    RETURN QUERY
    SELECT COALESCE(btrim(mt.descripcion), '')::VARCHAR,
           COALESCE(btrim(t.descripcion), '')::VARCHAR,
           mv.fecha,
           btrim(mv.origen)::VARCHAR,
           COALESCE(btrim(mv.idreferencia), '')::VARCHAR,
           (CASE WHEN mv.tipo = 'E' THEN mv.cantidad ELSE 0 END)::INTEGER,
           (CASE WHEN mv.tipo = 'S' THEN mv.cantidad ELSE 0 END)::INTEGER,
           mv.stockposterior,
           (CASE WHEN mv.codusuario IS NULL THEN '' ELSE fn_usuario_nombre_corto(mv.codusuario) END)::VARCHAR
      FROM movimiento_stock mv
      LEFT JOIN materiales mt ON mt.idmaterial = mv.idmaterial
      LEFT JOIN tallas     t  ON t.idtalla     = mv.idtalla
     WHERE upper(btrim(mv.idproducto)) = upper(btrim(p_idproducto))
       AND (p_idmaterial IS NULL OR mv.idmaterial = p_idmaterial)
       AND (p_idtalla    IS NULL OR mv.idtalla    = p_idtalla)
       AND mv.fecha >= p_desde
       AND mv.fecha <  (p_hasta + 1)
     ORDER BY mt.descripcion, t.descripcion, mv.fecha, mv.idmovimiento;
END;
$body$;


-- =====================================================================
-- PRUEBAS (ejecutar una por una; solo leen datos)
-- =====================================================================
-- SELECT * FROM fn_rep_stock_bajo();                      -- agotados y bajos
-- SELECT * FROM fn_rep_stock_bajo('A');                   -- solo agotados
-- SELECT * FROM fn_rep_stock_bajo('B', '001');            -- bajos de una categoria
-- SELECT * FROM fn_rep_stock_valorizado('P');
-- SELECT * FROM fn_rep_stock_valorizado('T');
-- Control cruzado: SUM(out_unidades) = SELECT SUM(stock) FROM productos WHERE stock > 0;
--                  SUM(out_valor_costo) = SELECT SUM(stock * preciocompra) FROM productos;
-- SELECT * FROM fn_rep_sin_movimiento(60, CURRENT_DATE);
-- SELECT * FROM fn_rep_sin_movimiento(1, CURRENT_DATE);   -- casi todo lo que tiene stock
-- SELECT * FROM fn_rep_movimientos_por_origen(DATE '2026-01-01', CURRENT_DATE);
-- SELECT * FROM fn_rep_kardex('XXXXXXXX', DATE '2026-01-01', CURRENT_DATE);        -- cambie XXXXXXXX por un codigo real
-- SELECT * FROM fn_rep_kardex('XXXXXXXX', DATE '2026-01-01', CURRENT_DATE, '001'); -- un material
--   Control: el ultimo saldo de cada material/talla debe ser igual al stock actual de ese producto.
--
-- Deben FALLAR con U0021:
-- SELECT * FROM fn_rep_stock_bajo('X');
-- SELECT * FROM fn_rep_stock_valorizado('Z');
-- SELECT * FROM fn_rep_sin_movimiento(0, CURRENT_DATE);
-- SELECT * FROM fn_rep_sin_movimiento(60, NULL);
-- SELECT * FROM fn_rep_kardex('', DATE '2026-01-01', CURRENT_DATE);
