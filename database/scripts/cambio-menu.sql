-- =====================================================================
-- Cambios de prenda - Menu (2026-10-30) - SOLO BASE DE DATOS
-- Requiere: tablas menu y usuario_perfil. Es repetible (no duplica).
--
-- Hijo B04 dentro del padre B01 "Ventas" (la relacion padre-hijo sale de la letra del codmenu):
--   B01 Ventas
--     B02 Generar Venta     /app/ventas
--     B03 Estado SUNAT      /app/ventas/sunat
--     B04 Cambios de prenda /app/ventas/cambios   (este script)
-- Otros usuarios necesitan su propia fila en usuario_perfil para ver la opcion.
-- =====================================================================

INSERT INTO menu
VALUES ('B04', 'Cambios de prenda', '2', '/app/ventas/cambios', '12345678', NULL, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT (codmenu) DO NOTHING;

INSERT INTO usuario_perfil
VALUES ('01', 'B04', 'A', '12345678', '01')
ON CONFLICT (codusuario, codmenu) DO NOTHING;

-- VERIFICACION:
-- SELECT * FROM menu WHERE codmenu LIKE 'B%' ORDER BY codmenu;
--
-- Para dar la opcion a otro usuario (cambiar el DNI):
-- INSERT INTO usuario_perfil VALUES ('01', 'B04', 'A', '12345678', '01') ON CONFLICT (codusuario, codmenu) DO NOTHING;
