-- =====================================================================
-- Mantenimiento de Categorias (propuesta 2026-10-13) - SOLO BASE DE DATOS
--
-- * Columna estado: '1' = habilitada, '0' = deshabilitada (la "eliminacion" es logica).
-- * Registrar: el id se genera solo (001, 002, ...) y se bloquea el nombre repetido.
-- * Editar: cambia el nombre (tambien bloquea el nombre repetido).
-- * Deshabilitar: NO se permite si la categoria tiene productos. Habilitar siempre se puede.
--
-- Codigos de error (ERRCODE) que el backend debera capturar:
--   U0002 = ya existe una categoria con ese nombre
--   U0003 = se llego al limite de 999 categorias
--
-- Compatibilidad: sp_categoria_lista() sin argumentos sigue devolviendo idcategoria y
-- descripcion (mas la columna nueva estado), asi el backend actual sigue funcionando.
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) Columna estado
--    Las categorias existentes quedan habilitadas ('1').
-- ---------------------------------------------------------------------
ALTER TABLE public.categorias
    ADD COLUMN IF NOT EXISTS estado char(1) NOT NULL DEFAULT '1';

ALTER TABLE public.categorias
    DROP CONSTRAINT IF EXISTS ck_categorias_estado;
ALTER TABLE public.categorias
    ADD CONSTRAINT ck_categorias_estado CHECK (estado IN ('0', '1'));


-- ---------------------------------------------------------------------
-- 2) sp_categoria_lista: suma estado; p_solo_habilitadas = TRUE para los combos
--    (Registrar/Actualizar productos); por defecto trae todas (la pagina de Categorias).
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_categoria_lista();

CREATE OR REPLACE FUNCTION sp_categoria_lista(p_solo_habilitadas BOOLEAN DEFAULT FALSE)
RETURNS TABLE (
    idcategoria character,
    descripcion character varying,
    estado      character
)
LANGUAGE sql
AS $body$
    SELECT c.idcategoria, c.descripcion, c.estado
      FROM categorias c
     WHERE (NOT p_solo_habilitadas OR c.estado = '1')
     ORDER BY c.idcategoria;
$body$;


-- ---------------------------------------------------------------------
-- 3) fn_buscar_categoria_duplicada: id de la categoria con el mismo nombre (sin
--    mayusculas, espacios ni tildes), o NULL. p_excluir permite ignorar la propia al editar.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_buscar_categoria_duplicada(
    p_descripcion character varying,
    p_excluir     character DEFAULT NULL)
RETURNS character
LANGUAGE sql
AS $body$
    SELECT c.idcategoria
      FROM categorias c
     WHERE translate(lower(btrim(c.descripcion)), 'áéíóúü', 'aeiouu')
         = translate(lower(btrim(p_descripcion)), 'áéíóúü', 'aeiouu')
       AND (p_excluir IS NULL OR c.idcategoria <> p_excluir)
     LIMIT 1;
$body$;


-- ---------------------------------------------------------------------
-- 4) fn_insertar_categoria: genera el id y registra. Devuelve el id nuevo.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_insertar_categoria(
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
    PERFORM pg_advisory_xact_lock(hashtext('categorias_insertar'));

    IF fn_buscar_categoria_duplicada(p_descripcion) IS NOT NULL THEN
        RAISE EXCEPTION 'Ya existe la categoría "%"', btrim(p_descripcion) USING ERRCODE = 'U0002';
    END IF;

    SELECT COALESCE(MAX(idcategoria::INTEGER), 0) + 1
      INTO v_siguiente
      FROM categorias
     WHERE idcategoria ~ '^[0-9]+$';

    IF v_siguiente > 999 THEN
        RAISE EXCEPTION 'Se alcanzó el límite de 999 categorías' USING ERRCODE = 'U0003';
    END IF;

    v_id := lpad(v_siguiente::TEXT, 3, '0');

    INSERT INTO categorias (idcategoria, descripcion, codusuario, fecharegistro, fechamodificacion, estado)
    VALUES (v_id, btrim(p_descripcion), p_codusuario, p_fecharegistro, p_fecharegistro, '1');

    RETURN v_id;
END;
$function$;


-- ---------------------------------------------------------------------
-- 5) fn_actualizar_categoria: cambia el nombre. Devuelve 1 (ok) o 0 (no existe).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_actualizar_categoria(
    p_idcategoria       character,
    p_descripcion       character varying,
    p_fechamodificacion timestamp without time zone,
    p_codusuario        character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM categorias WHERE idcategoria = p_idcategoria) THEN
        RETURN 0;
    END IF;

    IF fn_buscar_categoria_duplicada(p_descripcion, p_idcategoria) IS NOT NULL THEN
        RAISE EXCEPTION 'Ya existe la categoría "%"', btrim(p_descripcion) USING ERRCODE = 'U0002';
    END IF;

    UPDATE categorias
       SET descripcion       = btrim(p_descripcion),
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idcategoria = p_idcategoria;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 6) fn_cambiar_estado_categoria: habilita ('1') o deshabilita ('0').
--    Devuelve: 1 = hecho, 0 = no existe, -1 = tiene productos (no se puede deshabilitar),
--    -2 = estado invalido. Si ya estaba en ese estado devuelve 1 (sin cambios).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_cambiar_estado_categoria(
    p_idcategoria       character,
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

    IF NOT EXISTS (SELECT 1 FROM categorias WHERE idcategoria = p_idcategoria) THEN
        RETURN 0;
    END IF;

    IF p_estado = '0' AND EXISTS (SELECT 1 FROM productos WHERE idcategoria = p_idcategoria) THEN
        RETURN -1;
    END IF;

    UPDATE categorias
       SET estado            = p_estado,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idcategoria = p_idcategoria
       AND estado <> p_estado;

    RETURN 1;
END;
$function$;


-- =====================================================================
-- PRUEBAS (ejecutar una por una; dentro de una transaccion que se deshace)
-- =====================================================================
-- BEGIN;
--   SELECT * FROM sp_categoria_lista();                       -- con la columna estado = '1'
--   SELECT fn_insertar_categoria('  Gorras ', now()::timestamp, '12345678');   -- id nuevo (p. ej. 003)
--   SELECT fn_insertar_categoria('gorras', now()::timestamp, '12345678');      -- ERROR U0002 (repetida)
--   SELECT fn_actualizar_categoria('003', 'Gorras y sombreros', now()::timestamp, '12345678');  -- 1
--   SELECT fn_cambiar_estado_categoria('003', '0', now()::timestamp, '12345678');   -- 1 (sin productos)
--   SELECT * FROM sp_categoria_lista(TRUE);                   -- ya no aparece la 003
--   SELECT fn_cambiar_estado_categoria('001', '0', now()::timestamp, '12345678');   -- -1 si la 001 tiene productos
--   SELECT fn_cambiar_estado_categoria('999', '0', now()::timestamp, '12345678');   -- 0 (no existe)
-- ROLLBACK;
