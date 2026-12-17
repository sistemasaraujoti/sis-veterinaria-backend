-- =====================================================================
-- Reportes Varios (J01): submenus por grupo - FASE 0 (solo menus y permisos)
-- Repetible (ON CONFLICT DO NOTHING). No crea tablas ni funciones de reportes;
-- esas vienen en las Fases 1 a 4 (reportes-ventas.sql, etc.).
--
-- Submenus (relacion padre-hijo por la letra del codmenu, ver seccion 14.2 del .md):
--   J02 Reportes de Ventas       /app/reportes/ventas
--   J03 Reportes de Inventario   /app/reportes/inventario
--   J04 Reportes de Caja         /app/reportes/caja
--   J05 Reportes SUNAT           /app/reportes/sunat
--
-- Las pantallas de J03, J04 y J05 se construyen en sus fases; mientras tanto el menu
-- aparece pero la ruta no existe. Si prefiere, ejecute solo los INSERT de J02 ahora.
-- =====================================================================

BEGIN;

-- 1) Padre (por si no existiera) y los cuatro hijos
INSERT INTO menu
VALUES ('J01', 'Reportes Varios', '1', NULL, '12345678', NULL, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT (codmenu) DO NOTHING;

INSERT INTO menu
VALUES ('J02', 'Reportes de Ventas',     '2', '/app/reportes/ventas',     '12345678', NULL, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
       ('J03', 'Reportes de Inventario', '2', '/app/reportes/inventario', '12345678', NULL, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
       ('J04', 'Reportes de Caja',       '2', '/app/reportes/caja',       '12345678', NULL, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
       ('J05', 'Reportes SUNAT',         '2', '/app/reportes/sunat',      '12345678', NULL, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT (codmenu) DO NOTHING;

-- 2) El perfil 01 (Administrador) recibe J01 a J05. El perfil 02 (Vendedor) NO se toca:
--    se arma desde Mantenimiento > Permisos.
INSERT INTO perfil_menu (codperfil, codmenu)
VALUES ('01', 'J01'), ('01', 'J02'), ('01', 'J03'), ('01', 'J04'), ('01', 'J05')
ON CONFLICT DO NOTHING;

-- 3) El sidebar lee usuario_perfil: se reescribe para cada usuario con perfil 01
SELECT fn_sync_usuario_menus(u.dni)
  FROM usuario u
 WHERE u.codperfil = '01';

COMMIT;


-- =====================================================================
-- VERIFICACION (ejecutar despues, una por una)
-- =====================================================================
-- SELECT codmenu, nombremenu, nivel, url FROM menu WHERE codmenu LIKE 'J%' ORDER BY codmenu;
-- SELECT codperfil, codmenu FROM perfil_menu WHERE codmenu LIKE 'J%' ORDER BY codperfil, codmenu;
-- SELECT codusuario, codmenu FROM usuario_perfil WHERE codmenu LIKE 'J%' ORDER BY codusuario, codmenu;
