-- =====================================================================
-- Dejar el sistema vacio (version 2026-11-21, v2)
-- =====================================================================
-- BORRA los datos de operacion: ventas, SUNAT, cajas (incluye ingresos/egresos con su medio de pago),
-- cambios de prenda, kardex, productos, fotos de producto y proveedores.
-- Tambien REINICIA los tipos de comprobante y sus series (comprobantes y comprobante_serie): se borran
-- todos y solo se vuelven a crear FACTURA (01, serie F001) y BOLETA DE VENTA (03, serie B001), con
-- correlativo 0. La nota de venta (00), la nota de credito (07) y la nota de debito (08) NO existen
-- hasta que se registren de nuevo en Configuracion > Comprobantes (E03).
--
-- NO TOCA lo que hace falta para crear un producto y operar:
--   categorias, tallas, materiales        (catalogos del producto)
--   tipo_pago, empresa, clientes
--   menu                                  (menus del sidebar)
--   perfil, perfil_menu                   (permisos G03: perfiles y sus menus)
--
-- USUARIOS: se borran todos los usuarios del sistema MENOS el administrador 12345678 (usuario) y
-- sus menus (usuario_perfil). El script se cancela antes de borrar nada si ese usuario no existe,
-- esta deshabilitado o no tiene el perfil 01 (asi nunca te quedas sin poder entrar).
-- Los demas usuarios habra que crearlos de nuevo en Mantenimiento > Permisos (G03).
--
-- La paleta de colores (colores, G02) tambien se VACIA: la tabla nace vacia (colores-mantenimiento.sql)
-- y el codigo 001, 002... se calcula con el maximo existente, asi que vuelve a empezar en 001.
--
-- Los contadores (idventa, idcaja, idmovimiento, idcambio, ...) vuelven a 1 (RESTART IDENTITY).
-- La secuencia seq_proveedores NO es de una columna, asi que se reinicia aparte (abajo) y se vuelve a
-- crear el proveedor generico "PROVEEDORES VARIOS" (dato base de proveedores-tabla.sql).
--
-- CUIDADOS ANTES DE EJECUTAR
--  * NO ejecutar con series ya usadas en SUNAT produccion: se repetirian los numeros.
--  * Las fotos de producto_foto pueden ser archivos en disco: borrarlos aparte si es el caso.
--  * Sin CASCADE a proposito: si otra tabla apunta a estas, Postgres avisa en vez de borrarla.
--  * Ejecutar con Alt+X (script completo). Si DBeaver esta en modo manual, hacer Commit al final.
--  * Si en el futuro se crea una tabla nueva de operacion, agregarla al TRUNCATE. La consulta de
--    control del final lista las tablas que este script ni borra ni conserva a proposito.
-- =====================================================================

BEGIN;

-- Los catalogos que se conservan deben existir (si falta alguno, se cancela todo antes de borrar nada).
DO $$
BEGIN
    IF to_regclass('public.categorias') IS NULL
       OR to_regclass('public.tallas') IS NULL
       OR to_regclass('public.materiales') IS NULL THEN
        RAISE EXCEPTION 'Faltan categorias, tallas o materiales: no se borra nada';
    END IF;

    -- El unico usuario que queda debe poder entrar: existir, estar habilitado y ser Administrador (01).
    IF NOT EXISTS (SELECT 1 FROM usuario
                    WHERE dni = '12345678' AND estado = '1' AND codperfil = '01') THEN
        RAISE EXCEPTION 'El usuario 12345678 no existe, esta deshabilitado o no es Administrador (perfil 01): no se borra nada';
    END IF;
END
$$;

TRUNCATE TABLE
    venta_cambio,
    documento_sunat,
    resumen_sunat,
    documento_venta_detalle,
    documento_venta_cabecera,
    caja_movimiento,
    caja_sesion,
    movimiento_stock,
    producto_foto,
    productos,
    proveedores,
    comprobante_serie,
    comprobantes,
    colores
RESTART IDENTITY;
-- (comprobante_serie y comprobantes van en el mismo TRUNCATE que documento_venta_cabecera, que
--  apunta a la serie por clave foranea: Postgres solo lo permite si se vacian todas a la vez.)

-- Usuarios: solo queda 12345678 (ninguna tabla apunta a usuario por clave foranea, por eso es DELETE).
DELETE FROM usuario_perfil WHERE codusuario <> '12345678';
DELETE FROM usuario        WHERE dni        <> '12345678';

-- Proveedores: reiniciar la secuencia del codigo (PRV0000001...) y volver a crear el generico.
ALTER SEQUENCE public.seq_proveedores RESTART WITH 1;

INSERT INTO public.proveedores (razonsocial, ruc, codusuario)
VALUES ('PROVEEDORES VARIOS', '00000000000', '12345678')
ON CONFLICT (ruc) DO NOTHING;

-- Comprobantes: solo factura y boleta (mismos datos que comprobantes-tabla.sql y comprobante-serie.sql).
INSERT INTO public.comprobantes (codigo, descripcion, prefijoserie, essunat, requiereruc, codusuario)
VALUES ('01', 'FACTURA',         'F', TRUE, TRUE,  '12345678'),
       ('03', 'BOLETA DE VENTA', 'B', TRUE, FALSE, '12345678');

INSERT INTO public.comprobante_serie (codigo, serie, correlativo, codusuario)
VALUES ('01', 'F001', 0, '12345678'),
       ('03', 'B001', 0, '12345678');

COMMIT;


-- =====================================================================
-- VERIFICACION (ejecutar aparte)
-- =====================================================================
-- 1) Lo operativo debe estar en 0 (proveedores: 1, el generico) y los catalogos con sus datos:
-- SELECT 'documento_venta_cabecera' AS tabla, count(*) FROM documento_venta_cabecera
-- UNION ALL SELECT 'documento_venta_detalle', count(*) FROM documento_venta_detalle
-- UNION ALL SELECT 'documento_sunat', count(*) FROM documento_sunat
-- UNION ALL SELECT 'resumen_sunat', count(*) FROM resumen_sunat
-- UNION ALL SELECT 'venta_cambio', count(*) FROM venta_cambio
-- UNION ALL SELECT 'caja_sesion', count(*) FROM caja_sesion
-- UNION ALL SELECT 'caja_movimiento', count(*) FROM caja_movimiento
-- UNION ALL SELECT 'movimiento_stock', count(*) FROM movimiento_stock
-- UNION ALL SELECT 'producto_foto', count(*) FROM producto_foto
-- UNION ALL SELECT 'productos', count(*) FROM productos
-- UNION ALL SELECT 'proveedores (queda el generico)', count(*) FROM proveedores
-- UNION ALL SELECT 'categorias (se conservan)', count(*) FROM categorias
-- UNION ALL SELECT 'tallas (se conservan)', count(*) FROM tallas
-- UNION ALL SELECT 'materiales (se conservan)', count(*) FROM materiales
-- UNION ALL SELECT 'colores (quedan vacios)', count(*) FROM colores
-- UNION ALL SELECT 'perfil (se conserva)', count(*) FROM perfil
-- UNION ALL SELECT 'perfil_menu (se conserva)', count(*) FROM perfil_menu
-- UNION ALL SELECT 'comprobantes (queda 01 y 03)', count(*) FROM comprobantes
-- UNION ALL SELECT 'comprobante_serie (queda F001 y B001)', count(*) FROM comprobante_serie
-- UNION ALL SELECT 'usuario (queda 1: el 12345678)', count(*) FROM usuario
-- UNION ALL SELECT 'usuario_perfil de otros usuarios (debe ser 0)', count(*) FROM usuario_perfil WHERE codusuario <> '12345678'
-- UNION ALL SELECT 'clientes (se conservan)', count(*) FROM clientes;
--
-- 2) Comprobantes y series: deben salir solo 01 FACTURA / 03 BOLETA DE VENTA y F001 / B001 con correlativo 0:
-- SELECT dni, estado, codperfil FROM usuario;   -- solo 12345678, estado 1, perfil 01
-- SELECT codigo, descripcion, prefijoserie FROM comprobantes ORDER BY codigo;
-- SELECT codigo, serie, correlativo FROM comprobante_serie ORDER BY serie;
--
-- 3) Control: tablas de la base que este script NO conoce (debe salir vacio o solo tablas de login/menu):
-- SELECT tablename FROM pg_tables
--  WHERE schemaname = 'public'
--    AND tablename NOT IN ('venta_cambio','documento_sunat','resumen_sunat','documento_venta_detalle',
--                          'documento_venta_cabecera','caja_movimiento','caja_sesion','movimiento_stock',
--                          'producto_foto','productos','proveedores','comprobantes','comprobante_serie',
--                          'categorias','tallas','materiales','tipo_pago',
--                          'empresa','clientes','menu','usuario_perfil','usuario',
--                          'colores','perfil','perfil_menu')   -- colores se vacia; el resto se conserva
--  ORDER BY tablename;
