-- =====================================================================
-- Entradas/Salidas: el listado muestra SOLO los productos con movimientos en el rango
-- (2026-10-14) - SOLO BASE DE DATOS
--
-- Antes: sp_lista_entradas_salidas devolvia TODOS los productos y dejaba en 0 los que no
-- tenian movimientos en el rango, asi que al elegir un dia no se "filtraba" nada.
-- Ahora: el cruce con movimiento_stock es INNER JOIN, o sea que solo salen los productos
-- (codigo + material) que tuvieron al menos un ingreso o una salida entre desde y hasta.
--
-- Mismas columnas y mismo orden que antes, asi que el backend y el front no cambian.
-- El stock sigue siendo el ACTUAL (no el del rango).
-- =====================================================================

DROP FUNCTION IF EXISTS sp_lista_entradas_salidas(DATE, DATE);

CREATE OR REPLACE FUNCTION sp_lista_entradas_salidas(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    out_idproducto  VARCHAR,
    out_categoria   VARCHAR,
    out_idmaterial  CHAR(3),
    out_material    VARCHAR,
    out_descripcion VARCHAR,
    out_ingresos    BIGINT,
    out_salidas     BIGINT,
    out_stock       BIGINT
)
LANGUAGE sql
AS $body$
    SELECT p.idproducto::VARCHAR,
           MAX(c.descripcion)::VARCHAR,
           p.idmaterial,
           MAX(mt.descripcion)::VARCHAR,
           MAX(p.descripcion)::VARCHAR,
           m.ingresos::BIGINT,
           m.salidas::BIGINT,
           SUM(COALESCE(p.stock, 0))::BIGINT
      FROM productos p
      LEFT JOIN categorias c  ON c.idcategoria = p.idcategoria
      LEFT JOIN materiales mt ON mt.idmaterial = p.idmaterial
      INNER JOIN (
            SELECT mv.idproducto,
                   mv.idmaterial,
                   SUM(CASE WHEN mv.tipo = 'E' THEN mv.cantidad ELSE 0 END) AS ingresos,
                   SUM(CASE WHEN mv.tipo = 'S' THEN mv.cantidad ELSE 0 END) AS salidas
              FROM movimiento_stock mv
             WHERE mv.fecha >= p_desde
               AND mv.fecha <  (p_hasta + 1)       -- el dia "hasta" entra completo
             GROUP BY mv.idproducto, mv.idmaterial
      ) m ON m.idproducto = p.idproducto
         AND m.idmaterial = p.idmaterial
     GROUP BY p.idproducto, p.idmaterial, m.ingresos, m.salidas
     ORDER BY p.idproducto, p.idmaterial;
$body$;


-- =====================================================================
-- PRUEBAS
-- =====================================================================
-- SELECT * FROM sp_lista_entradas_salidas(CURRENT_DATE, CURRENT_DATE);        -- solo lo de hoy
-- SELECT * FROM sp_lista_entradas_salidas('2026-10-13', '2026-10-13');        -- solo lo del 13/10 (5 productos)
-- SELECT * FROM sp_lista_entradas_salidas('2026-01-01', '2026-01-31');        -- sin filas
