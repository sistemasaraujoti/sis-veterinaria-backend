-- =====================================================================
-- SUNAT - Menu "Estado SUNAT" (2026-10-23) - SOLO BASE DE DATOS
-- Requiere: tablas menu y usuario_perfil (insercionesTablasFunctions.sql).
-- Es repetible: se puede ejecutar mas de una vez sin duplicar.
--
-- Decision (opcion A acordada): hijo B03 dentro del padre B01 "Ventas".
--   B01 Ventas
--     B02 Generar Venta   /app/ventas        (ya existe)
--     B03 Estado SUNAT    /app/ventas/sunat  (este script)
--   La relacion padre-hijo sale de la letra del codmenu, asi que no hay que tocar nada mas.
--
-- Otros usuarios necesitan su propia fila en usuario_perfil para ver la opcion
-- (mismo orden de columnas que el resto de inserts: codlocal, codmenu, estado, codusuario, codperfil).
-- =====================================================================

INSERT INTO menu
VALUES ('B03', 'Estado SUNAT', '2', '/app/ventas/sunat', '12345678', NULL, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT (codmenu) DO NOTHING;

INSERT INTO usuario_perfil
VALUES ('01', 'B03', 'A', '12345678', '01')
ON CONFLICT (codusuario, codmenu) DO NOTHING;


-- =====================================================================
-- VERIFICACION (ejecutar una por una)
-- =====================================================================
-- SELECT * FROM menu WHERE codmenu IN ('B01', 'B02', 'B03') ORDER BY codmenu;
-- SELECT * FROM sp_menu_lista_hijos('12345678') WHERE codmenu LIKE 'B%';    -- B01, B02 y B03
--
-- Para dar la opcion a otro usuario (cambiar el DNI):
-- INSERT INTO usuario_perfil VALUES ('01', 'B03', 'A', '12345678', '01')
-- ON CONFLICT (codusuario, codmenu) DO NOTHING;
