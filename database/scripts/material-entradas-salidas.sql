-- =====================================================================
-- Material en Entradas/Salidas (propuesta 2026-10-13) - SOLO BASE DE DATOS
--
-- Igual que en Articulos: cada codigo + material es un producto distinto,
-- asi que el listado trae UNA FILA POR CODIGO + MATERIAL (suma de sus tallas).
-- El detalle de movimientos suma el material y se puede filtrar por el.
--
-- Compatibilidad con el backend actual: se mantienen los nombres de las columnas
-- existentes y solo se agregan out_idmaterial / out_material. Por eso el backend
-- sigue funcionando, aunque mostrara una fila por material sin distinguirlas hasta
-- que se adapte (ver siguiente paso).
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) sp_lista_entradas_salidas: una fila por codigo + material
-- ---------------------------------------------------------------------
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
           COALESCE(m.ingresos, 0)::BIGINT,
           COALESCE(m.salidas, 0)::BIGINT,
           SUM(COALESCE(p.stock, 0))::BIGINT
      FROM productos p
      LEFT JOIN categorias c  ON c.idcategoria = p.idcategoria
      LEFT JOIN materiales mt ON mt.idmaterial = p.idmaterial
      LEFT JOIN (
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


-- ---------------------------------------------------------------------
-- 2) sp_movimientos_por_producto: suma el material y lo puede filtrar.
--    p_idmaterial es opcional (NULL = todos los materiales del codigo).
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_movimientos_por_producto(VARCHAR, DATE, DATE);

CREATE OR REPLACE FUNCTION sp_movimientos_por_producto(
    p_idproducto VARCHAR(8),
    p_desde      DATE,
    p_hasta      DATE,
    p_idmaterial CHAR(3) DEFAULT NULL
)
RETURNS TABLE (
    out_idproducto  VARCHAR,
    out_categoria   VARCHAR,
    out_idmaterial  CHAR(3),
    out_material    VARCHAR,
    out_talla       VARCHAR,
    out_comprobante VARCHAR,
    out_concepto    VARCHAR,
    out_fecha       TIMESTAMP,
    out_ingresos    INTEGER,
    out_salidas     INTEGER
)
LANGUAGE sql
AS $body$
    SELECT m.idproducto::VARCHAR,
           c.descripcion::VARCHAR,
           m.idmaterial,
           mt.descripcion::VARCHAR,
           t.descripcion::VARCHAR,
           m.idreferencia::VARCHAR,
           m.origen::VARCHAR,
           m.fecha,
           CASE WHEN m.tipo = 'E' THEN m.cantidad ELSE 0 END,
           CASE WHEN m.tipo = 'S' THEN m.cantidad ELSE 0 END
      FROM movimiento_stock m
      LEFT JOIN categorias c  ON c.idcategoria = m.idcategoria
      LEFT JOIN materiales mt ON mt.idmaterial = m.idmaterial
      LEFT JOIN tallas     t  ON t.idtalla     = m.idtalla
     WHERE m.idproducto = p_idproducto
       AND (p_idmaterial IS NULL OR m.idmaterial = p_idmaterial)
       AND m.fecha >= p_desde
       AND m.fecha <  (p_hasta + 1)
     ORDER BY m.fecha, m.idmovimiento;
$body$;


-- =====================================================================
-- PRUEBAS (ejecutar una por una)
-- =====================================================================
-- SELECT * FROM sp_lista_entradas_salidas(CURRENT_DATE - 30, CURRENT_DATE);
--    -- esperado: una fila por codigo + material; ingresos/salidas/stock de ese material
-- SELECT * FROM sp_movimientos_por_producto('XXXXXXXX', CURRENT_DATE - 30, CURRENT_DATE);
-- SELECT * FROM sp_movimientos_por_producto('XXXXXXXX', CURRENT_DATE - 30, CURRENT_DATE, '001');
--    -- esperado: solo movimientos del material 001
