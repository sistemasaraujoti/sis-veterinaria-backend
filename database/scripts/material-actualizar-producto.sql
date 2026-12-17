-- =====================================================================
-- Material en Actualizar producto (propuesta 2026-10-13) - SOLO BASE DE DATOS
--
-- Regla:
--   * Precios, stock y minimo -> SOLO la fila exacta: codigo + categoria + material + talla.
--   * Descripcion (si cambio) -> TODAS las filas del codigo (todos los materiales y tallas).
--
-- Cambia 3 funciones. El backend todavia NO esta adaptado: tras ejecutar esto,
-- PUT /api/productos fallara hasta que se agregue p_idmaterial en ProductoRepository.Actualizar.
-- Las otras dos siguen compatibles con el backend actual (solo suman columnas).
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) fn_actualizar_producto: nuevo parametro p_idmaterial (despues de p_idcategoria)
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS public.fn_actualizar_producto(
    character varying, character, character, character varying,
    numeric, numeric, numeric, numeric, integer, integer, boolean,
    timestamp without time zone, character varying);

CREATE OR REPLACE FUNCTION public.fn_actualizar_producto(
    p_idproducto                  character varying,
    p_idcategoria                 character,
    p_idmaterial                  character,
    p_idtalla                     character,
    p_descripcion                 character varying,
    p_preciocompra                numeric,
    p_precioventa                 numeric,
    p_precioventamayor            numeric,
    p_precioventaoferta           numeric,
    p_stock                       integer,
    p_stockminimo                 integer,
    p_actualizar_descripcion_todas boolean,
    p_fechamodificacion           timestamp without time zone,
    p_codusuario                  character varying)
 RETURNS integer
 LANGUAGE plpgsql
AS $function$
DECLARE
    v_stockanterior INTEGER;
    v_diferencia    INTEGER;
BEGIN
    -- Se lee el stock actual de la fila exacta y se bloquea hasta terminar.
    SELECT COALESCE(stock, 0)
      INTO v_stockanterior
      FROM productos
     WHERE idproducto  = p_idproducto
       AND idcategoria = p_idcategoria
       AND idmaterial  = p_idmaterial
       AND idtalla     = p_idtalla
       FOR UPDATE;

    IF NOT FOUND THEN
        RETURN 0;
    END IF;

    -- 1) Solo la fila exacta (codigo + categoria + material + talla): precios, stock y minimo.
    UPDATE productos
       SET preciocompra      = p_preciocompra,
           precioventa       = p_precioventa,
           precioventamayor  = p_precioventamayor,
           precioventaoferta = p_precioventaoferta,
           stock             = p_stock,
           stockminimo       = p_stockminimo,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idproducto  = p_idproducto
       AND idcategoria = p_idcategoria
       AND idmaterial  = p_idmaterial
       AND idtalla     = p_idtalla;

    -- 2) Si el stock cambio, la diferencia queda como un AJUSTE (con su material).
    v_diferencia := COALESCE(p_stock, 0) - v_stockanterior;
    IF v_diferencia <> 0 THEN
        INSERT INTO movimiento_stock
            (idproducto, idcategoria, idmaterial, idtalla, tipo, cantidad, origen,
             stockanterior, stockposterior, fecha, codusuario)
        VALUES
            (p_idproducto, p_idcategoria, p_idmaterial, p_idtalla,
             CASE WHEN v_diferencia > 0 THEN 'E' ELSE 'S' END,
             ABS(v_diferencia), 'AJUSTE',
             v_stockanterior, COALESCE(p_stock, 0), p_fechamodificacion, p_codusuario);
    END IF;

    -- 3) Solo si la descripcion cambio: se aplica a TODAS las filas del codigo
    --    (todos los materiales y tallas). Es el unico UPDATE que no filtra por material.
    IF p_actualizar_descripcion_todas THEN
        UPDATE productos
           SET descripcion       = p_descripcion,
               fechamodificacion = p_fechamodificacion,
               codusuario        = p_codusuario
         WHERE idproducto  = p_idproducto
           AND idcategoria = p_idcategoria;
    END IF;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 2) sp_lista_producto_detalle: devuelve TODAS las variantes del codigo
--    (material + talla) e incluye las columnas del material.
--    Las columnas anteriores se mantienen con los mismos nombres.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_lista_producto_detalle(VARCHAR);

CREATE OR REPLACE FUNCTION sp_lista_producto_detalle(p_idproducto VARCHAR(8))
RETURNS TABLE (
    idproducto                VARCHAR(8),
    out_descripcion_producto  VARCHAR,
    out_descripcion_talla     VARCHAR,
    stock                     INTEGER,
    idcategoria               CHAR(3),
    idtalla                   CHAR(3),
    preciocompra              NUMERIC(12,2),
    precioventa               NUMERIC(12,2),
    precioventamayor          NUMERIC(12,2),
    precioventaoferta         NUMERIC(12,2),
    stockminimo               INTEGER,
    idmaterial                CHAR(3),
    out_descripcion_material  VARCHAR,
    out_descripcion_categoria VARCHAR
)
LANGUAGE sql
AS $body$
    SELECT p.idproducto,
           p.descripcion::VARCHAR,
           t.descripcion::VARCHAR,
           p.stock,
           p.idcategoria,
           p.idtalla,
           p.preciocompra,
           p.precioventa,
           p.precioventamayor,
           p.precioventaoferta,
           p.stockminimo,
           p.idmaterial,
           m.descripcion::VARCHAR,
           c.descripcion::VARCHAR
      FROM productos p
      INNER JOIN tallas t      ON t.idtalla     = p.idtalla
      INNER JOIN categorias c  ON c.idcategoria = p.idcategoria
      LEFT  JOIN materiales m  ON m.idmaterial  = p.idmaterial
     WHERE p.idproducto = p_idproducto
     ORDER BY p.idmaterial, p.idtalla;
$body$;


-- ---------------------------------------------------------------------
-- 3) sp_tallas_por_producto: suma el material. p_idmaterial es opcional
--    (NULL = todos los materiales), asi el backend actual sigue funcionando.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS public.sp_tallas_por_producto(VARCHAR);

CREATE OR REPLACE FUNCTION public.sp_tallas_por_producto(
    p_idproducto VARCHAR(8),
    p_idmaterial CHAR(3) DEFAULT NULL
)
RETURNS TABLE (
    idproducto               VARCHAR,
    idtalla                  CHAR,
    out_descripcion_talla    VARCHAR,
    stock                    INTEGER,
    idmaterial               CHAR,
    out_descripcion_material VARCHAR
)
LANGUAGE sql
AS $body$
    SELECT p.idproducto,
           p.idtalla,
           t.descripcion::VARCHAR,
           p.stock,
           p.idmaterial,
           m.descripcion::VARCHAR
      FROM productos p
      INNER JOIN tallas t     ON t.idtalla    = p.idtalla
      LEFT  JOIN materiales m ON m.idmaterial = p.idmaterial
     WHERE p.idproducto = p_idproducto
       AND (p_idmaterial IS NULL OR p.idmaterial = p_idmaterial)
     ORDER BY p.idmaterial, p.idtalla;
$body$;


-- =====================================================================
-- PRUEBAS (ejecutar una por una)
-- =====================================================================

-- A) Elegir un codigo y ver sus variantes
-- SELECT * FROM sp_lista_producto_detalle('XXXXXXXX');
-- SELECT * FROM sp_tallas_por_producto('XXXXXXXX');
-- SELECT * FROM sp_tallas_por_producto('XXXXXXXX', '001');

-- B) Prueba de Actualizar dentro de una transaccion que se deshace.
--    Ajustar codigo/categoria/material/talla a una fila que exista.
-- BEGIN;
--   SELECT fn_actualizar_producto('XXXXXXXX', 'CAT', '001', 'TAL', 'DESCRIPCION NUEVA',
--          10, 20, 18, 15, 7, 2, TRUE, now()::timestamp, '12345678');   -- debe devolver 1
--   SELECT idproducto, idmaterial, idtalla, descripcion, preciocompra, stock
--     FROM productos WHERE idproducto = 'XXXXXXXX' ORDER BY idmaterial, idtalla;
--      -- esperado: descripcion nueva en TODAS las filas; precios/stock solo en la fila 001+TAL
--   SELECT * FROM movimiento_stock ORDER BY idmovimiento DESC LIMIT 3;   -- AJUSTE con idmaterial
-- ROLLBACK;
