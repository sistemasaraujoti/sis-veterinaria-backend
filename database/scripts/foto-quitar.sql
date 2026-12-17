-- =====================================================================
-- Quitar la foto de un producto (propuesta 2026-10-13) - SOLO BASE DE DATOS
--
-- producto_foto guarda una foto por CODIGO (compartida entre materiales y tallas),
-- asi que quitarla borra la fila de ese codigo.
--
-- fn_eliminar_foto_producto devuelve: 1 = foto eliminada, 0 = el producto no tenia foto.
-- =====================================================================

CREATE OR REPLACE FUNCTION fn_eliminar_foto_producto(p_idproducto VARCHAR(8))
RETURNS INTEGER
LANGUAGE plpgsql
AS $function$
DECLARE
    v_filas INTEGER;
BEGIN
    DELETE FROM producto_foto WHERE idproducto = p_idproducto;
    GET DIAGNOSTICS v_filas = ROW_COUNT;

    RETURN CASE WHEN v_filas > 0 THEN 1 ELSE 0 END;
END;
$function$;


-- =====================================================================
-- PRUEBAS (dentro de una transaccion que se deshace; ajustar el codigo a uno con foto)
-- =====================================================================
-- BEGIN;
--   SELECT fn_eliminar_foto_producto('XXXXXXXX');                 -- 1 (tenia foto)
--   SELECT * FROM fn_obtener_foto_producto('XXXXXXXX');           -- sin filas
--   SELECT fn_eliminar_foto_producto('XXXXXXXX');                 -- 0 (ya no tenia)
-- ROLLBACK;
