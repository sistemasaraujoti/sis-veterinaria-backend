-- =====================================================================
-- Mantenimiento de Materiales (propuesta 2026-10-13) - SOLO BASE DE DATOS
--
-- Misma logica que Categorias (categorias-mantenimiento.sql):
-- * Columna estado: '1' = habilitado, '0' = deshabilitado (la "eliminacion" es logica).
-- * Registrar: el id se genera solo (001, 002, ...) y se bloquea el nombre repetido.
-- * Editar: cambia el nombre (tambien bloquea el nombre repetido).
-- * Deshabilitar: NO se permite si el material tiene productos. Habilitar siempre se puede.
-- * Submenu nuevo C06 "Materiales" (/app/materiales) dentro de Productos.
--
-- Codigos de error (ERRCODE) que el backend debera capturar:
--   U0004 = ya existe un material con ese nombre
--   U0005 = se llego al limite de 999 materiales
--
-- Compatibilidad: sp_materiales_lista() sin argumentos sigue devolviendo idmaterial y
-- descripcion (mas la columna nueva estado), asi el backend actual sigue funcionando.
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) Columna estado
--    Los materiales existentes quedan habilitados ('1').
-- ---------------------------------------------------------------------
ALTER TABLE public.materiales
    ADD COLUMN IF NOT EXISTS estado char(1) NOT NULL DEFAULT '1';

ALTER TABLE public.materiales
    DROP CONSTRAINT IF EXISTS ck_materiales_estado;
ALTER TABLE public.materiales
    ADD CONSTRAINT ck_materiales_estado CHECK (estado IN ('0', '1'));


-- ---------------------------------------------------------------------
-- 2) sp_materiales_lista: suma estado; p_solo_habilitados = TRUE para el combo
--    del popup Registrar productos; por defecto trae todos (la pagina de Materiales).
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_materiales_lista();

CREATE OR REPLACE FUNCTION sp_materiales_lista(p_solo_habilitados BOOLEAN DEFAULT FALSE)
RETURNS TABLE (
    idmaterial  character,
    descripcion character varying,
    estado      character
)
LANGUAGE sql
AS $body$
    SELECT m.idmaterial, m.descripcion, m.estado
      FROM materiales m
     WHERE (NOT p_solo_habilitados OR m.estado = '1')
     ORDER BY m.idmaterial;
$body$;


-- ---------------------------------------------------------------------
-- 3) fn_buscar_material_duplicado: id del material con el mismo nombre (sin
--    mayusculas, espacios ni tildes), o NULL. p_excluir permite ignorar el propio al editar.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_buscar_material_duplicado(
    p_descripcion character varying,
    p_excluir     character DEFAULT NULL)
RETURNS character
LANGUAGE sql
AS $body$
    SELECT m.idmaterial
      FROM materiales m
     WHERE translate(lower(btrim(m.descripcion)), 'áéíóúü', 'aeiouu')
         = translate(lower(btrim(p_descripcion)), 'áéíóúü', 'aeiouu')
       AND (p_excluir IS NULL OR m.idmaterial <> p_excluir)
     LIMIT 1;
$body$;


-- ---------------------------------------------------------------------
-- 4) fn_insertar_material: genera el id y registra. Devuelve el id nuevo.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_insertar_material(
    p_descripcion       character varying,
    p_fecharegistro     timestamp without time zone,
    p_codusuario        character varying)
RETURNS character
LANGUAGE plpgsql
AS $function$
DECLARE
    v_siguiente INTEGER;
    v_id        CHAR(3);
BEGIN
    -- Un registro a la vez: evita que dos usuarios obtengan el mismo id.
    PERFORM pg_advisory_xact_lock(hashtext('materiales_insertar'));

    IF fn_buscar_material_duplicado(p_descripcion) IS NOT NULL THEN
        RAISE EXCEPTION 'Ya existe el material "%"', btrim(p_descripcion) USING ERRCODE = 'U0004';
    END IF;

    SELECT COALESCE(MAX(idmaterial::INTEGER), 0) + 1
      INTO v_siguiente
      FROM materiales
     WHERE idmaterial ~ '^[0-9]+$';

    IF v_siguiente > 999 THEN
        RAISE EXCEPTION 'Se alcanzó el límite de 999 materiales' USING ERRCODE = 'U0005';
    END IF;

    v_id := lpad(v_siguiente::TEXT, 3, '0');

    INSERT INTO materiales (idmaterial, descripcion, codusuario, fecharegistro, fechamodificacion, estado)
    VALUES (v_id, btrim(p_descripcion), p_codusuario, p_fecharegistro, p_fecharegistro, '1');

    RETURN v_id;
END;
$function$;


-- ---------------------------------------------------------------------
-- 5) fn_actualizar_material: cambia el nombre. Devuelve 1 (ok) o 0 (no existe).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_actualizar_material(
    p_idmaterial        character,
    p_descripcion       character varying,
    p_fechamodificacion timestamp without time zone,
    p_codusuario        character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM materiales WHERE idmaterial = p_idmaterial) THEN
        RETURN 0;
    END IF;

    IF fn_buscar_material_duplicado(p_descripcion, p_idmaterial) IS NOT NULL THEN
        RAISE EXCEPTION 'Ya existe el material "%"', btrim(p_descripcion) USING ERRCODE = 'U0004';
    END IF;

    UPDATE materiales
       SET descripcion       = btrim(p_descripcion),
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idmaterial = p_idmaterial;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 6) fn_cambiar_estado_material: habilita ('1') o deshabilita ('0').
--    Devuelve: 1 = hecho, 0 = no existe, -1 = tiene productos (no se puede deshabilitar),
--    -2 = estado invalido. Si ya estaba en ese estado devuelve 1 (sin cambios).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_cambiar_estado_material(
    p_idmaterial        character,
    p_estado            character,
    p_fechamodificacion timestamp without time zone,
    p_codusuario        character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
BEGIN
    IF p_estado NOT IN ('0', '1') THEN
        RETURN -2;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM materiales WHERE idmaterial = p_idmaterial) THEN
        RETURN 0;
    END IF;

    IF p_estado = '0' AND EXISTS (SELECT 1 FROM productos WHERE idmaterial = p_idmaterial) THEN
        RETURN -1;
    END IF;

    UPDATE materiales
       SET estado            = p_estado,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idmaterial = p_idmaterial
       AND estado <> p_estado;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 7) Submenu "Materiales" (C06) dentro de Productos, y permiso para el usuario actual.
--    Se puede ejecutar mas de una vez sin duplicar.
--    Otros usuarios necesitan su propia fila en usuario_perfil para verlo en el sidebar.
-- ---------------------------------------------------------------------
INSERT INTO menu
VALUES ('C06', 'Materiales', '2', '/app/materiales', '12345678', NULL, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT (codmenu) DO NOTHING;

INSERT INTO usuario_perfil
VALUES ('01', 'C06', 'A', '12345678', '01')
ON CONFLICT (codusuario, codmenu) DO NOTHING;


-- =====================================================================
-- PRUEBAS (ejecutar una por una; dentro de una transaccion que se deshace)
-- =====================================================================
-- SELECT * FROM sp_materiales_lista();                      -- con la columna estado = '1'
-- SELECT * FROM sp_menu_lista_hijos('12345678') WHERE codmenu = 'C06';   -- aparece el submenu
-- BEGIN;
--   SELECT fn_insertar_material('  Tela jersey ', now()::timestamp, '12345678');   -- id nuevo (p. ej. 005)
--   SELECT fn_actualizar_material('005', 'Tela jersey 30/1', now()::timestamp, '12345678');  -- 1
--   SELECT fn_cambiar_estado_material('005', '0', now()::timestamp, '12345678');   -- 1 (sin productos)
--   SELECT * FROM sp_materiales_lista(TRUE);                  -- ya no aparece la 005
--   SELECT fn_cambiar_estado_material('001', '0', now()::timestamp, '12345678');   -- -1 si el 001 tiene productos
--   SELECT fn_cambiar_estado_material('999', '0', now()::timestamp, '12345678');   -- 0 (no existe)
-- ROLLBACK;
-- -- Nombre repetido: ejecutar APARTE (da error U0004 y anula la transaccion):
-- -- SELECT fn_insertar_material('20 al 1', now()::timestamp, '12345678');
