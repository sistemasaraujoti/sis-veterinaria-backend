-- =====================================================================
-- Material en los botones +/- (fn_ajustar_stock) (propuesta 2026-10-13) - SOLO BASE DE DATOS
--
-- La fila se ubica por codigo + material + talla (antes: codigo + talla).
-- El movimiento de kardex ahora guarda idmaterial (columna NOT NULL).
-- Nuevo parametro p_idmaterial justo despues de p_idproducto.
--
-- El backend todavia NO esta adaptado: tras ejecutar esto, PUT /api/productos/stock
-- fallara hasta agregar p_idmaterial en ProductoRepository.AjustarStock.
-- =====================================================================

-- Version anterior (con o sin los parametros de origen/referencia)
DROP FUNCTION IF EXISTS fn_ajustar_stock(VARCHAR, CHAR, INTEGER, CHAR, TIMESTAMP, VARCHAR, VARCHAR, VARCHAR);
DROP FUNCTION IF EXISTS fn_ajustar_stock(VARCHAR, CHAR, INTEGER, CHAR, TIMESTAMP, VARCHAR);

CREATE OR REPLACE FUNCTION fn_ajustar_stock(
    p_idproducto        VARCHAR(8),
    p_idmaterial        CHAR(3),
    p_idtalla           CHAR(3),
    p_cantidad          INTEGER,
    p_operacion         CHAR(1),          -- 'A' = aumentar, 'D' = disminuir
    p_fechamodificacion TIMESTAMP,
    p_codusuario        VARCHAR(20),
    p_origen            VARCHAR(20) DEFAULT 'AJUSTE',
    p_idreferencia      VARCHAR(20) DEFAULT NULL
)
RETURNS INTEGER
AS $$
DECLARE
    v_delta       INTEGER;
    v_nuevostock  INTEGER;
    v_idcategoria CHAR(3);
BEGIN
    IF p_cantidad IS NULL OR p_cantidad <= 0 THEN
        RETURN -3;  -- cantidad invalida
    END IF;

    IF p_operacion = 'A' THEN
        v_delta := p_cantidad;
    ELSIF p_operacion = 'D' THEN
        v_delta := -p_cantidad;
    ELSE
        RETURN -4;  -- operacion invalida
    END IF;

    UPDATE productos
       SET stock             = COALESCE(stock, 0) + v_delta,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idproducto = p_idproducto
       AND idmaterial = p_idmaterial
       AND idtalla    = p_idtalla
       AND COALESCE(stock, 0) + v_delta >= 0
    RETURNING stock, idcategoria INTO v_nuevostock, v_idcategoria;

    IF FOUND THEN
        -- Mismo bloque = misma transaccion: el stock y su movimiento cambian juntos.
        INSERT INTO movimiento_stock
            (idproducto, idcategoria, idmaterial, idtalla, tipo, cantidad, origen, idreferencia,
             stockanterior, stockposterior, fecha, codusuario)
        VALUES
            (p_idproducto, v_idcategoria, p_idmaterial, p_idtalla,
             CASE WHEN p_operacion = 'A' THEN 'E' ELSE 'S' END,
             p_cantidad, p_origen, p_idreferencia,
             v_nuevostock - v_delta, v_nuevostock, p_fechamodificacion, p_codusuario);

        RETURN v_nuevostock;
    END IF;

    IF EXISTS (SELECT 1 FROM productos
                WHERE idproducto = p_idproducto AND idmaterial = p_idmaterial AND idtalla = p_idtalla) THEN
        RETURN -2;  -- stock insuficiente
    END IF;

    RETURN -1;      -- no existe ese producto/material/talla
END;
$$ LANGUAGE plpgsql;


-- =====================================================================
-- PRUEBAS (ejecutar una por una; ajustar codigo/material/talla a una fila que exista)
-- =====================================================================
-- BEGIN;
--   SELECT fn_ajustar_stock('XXXXXXXX', '001', 'TAL', 2, 'A', now()::timestamp, '12345678');  -- nuevo stock
--   SELECT idproducto, idmaterial, idtalla, stock FROM productos WHERE idproducto = 'XXXXXXXX' ORDER BY idmaterial, idtalla;
--      -- esperado: sube solo la fila 001 + TAL
--   SELECT * FROM movimiento_stock ORDER BY idmovimiento DESC LIMIT 2;                       -- 'E' / 'AJUSTE' con idmaterial
--   SELECT fn_ajustar_stock('XXXXXXXX', '001', 'TAL', 99999, 'D', now()::timestamp, '12345678');  -- -2 (insuficiente)
--   SELECT fn_ajustar_stock('XXXXXXXX', '999', 'TAL', 1, 'A', now()::timestamp, '12345678');      -- -1 (no existe)
-- ROLLBACK;
