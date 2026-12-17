-- =====================================================================
-- Permisos (Mantenimiento > Permisos, G03) - Fase A: SOLO BASE DE DATOS (2026-11-05)
--
-- Que hace:
--   A) Usuarios: crear, editar, cambiar clave, cambiar perfil, habilitar/deshabilitar.
--   B) Menus por perfil: casillas de menu (padres e hijos) guardadas en perfil_menu.
--   C) Perfiles: Administrador (01) y Vendedor (02) sembrados; se pueden crear mas.
--
-- Como encaja con lo que ya funciona (NO se toca sp_menu_lista_hijos):
--   * El sidebar sigue leyendo usuario_perfil (una fila por usuario-menu, estado 'A').
--   * Al guardar los menus de un perfil, o al cambiar el perfil de un usuario, la base
--     REESCRIBE usuario_perfil de los usuarios afectados a partir de perfil_menu.
--   * Un usuario SIN perfil (codperfil NULL) no se toca: conserva lo que tenga en usuario_perfil.
--
-- Reglas:
--   * Si se marca un hijo (C02) se agrega solo su padre (C01).
--   * El perfil 01 (Administrador) siempre conserva G01 Mantenimiento y G03 Permisos
--     (para que nadie se quede sin poder entrar a esta pantalla). 01 no se deshabilita.
--   * No se deshabilita ni se le quita el perfil 01 al ULTIMO administrador activo,
--     y nadie puede deshabilitarse a si mismo.
--   * Perfil "Vendedor" (02) nace VACIO: el usuario lo arma desde la pantalla.
--   * La clave sigue en TEXTO PLANO (el hash va junto con JWT, diferido por el usuario).
--   * Deshabilitar un usuario es logico (estado '0'); el login ya exige estado '1'.
--
-- Codigos de error (ERRCODE) que el backend debera capturar:
--   U0019 = perfil: nombre repetido, inexistente o datos invalidos
--   U0020 = usuario: DNI repetido, inexistente, datos invalidos o regla de administrador
--
-- Se puede ejecutar mas de una vez sin duplicar ni borrar datos.
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) Tablas perfil y perfil_menu, y columna codperfil en usuario
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS public.perfil (
    codperfil         char(2)      PRIMARY KEY,
    nombre            varchar(40)  NOT NULL,
    estado            char(1)      NOT NULL DEFAULT '1',
    codusuario        varchar(20),
    fecharegistro     timestamp    DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion timestamp    DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT ck_perfil_estado CHECK (estado IN ('0', '1'))
);

CREATE TABLE IF NOT EXISTS public.perfil_menu (
    codperfil char(2) NOT NULL REFERENCES perfil (codperfil),
    codmenu   char(3) NOT NULL,
    CONSTRAINT pk_perfil_menu PRIMARY KEY (codperfil, codmenu)
);

ALTER TABLE public.usuario ADD COLUMN IF NOT EXISTS codperfil char(2);

INSERT INTO perfil (codperfil, nombre, codusuario)
VALUES ('01', 'Administrador', '12345678'),
       ('02', 'Vendedor',      '12345678')
ON CONFLICT (codperfil) DO NOTHING;


-- ---------------------------------------------------------------------
-- 1b) CORRECCION (2026-11-05): fn_obtener_usuario_por_dni devuelve el tipo fila "usuario" y listaba las
--     columnas una por una; al agregar codperfil dio 42P13 "return type mismatch" y el login fallaba.
--     Se recrea con SELECT * (siempre coincide con la tabla). Mismo nombre y uso: el backend no cambia.
--     Se borran todas las versiones con ese nombre (no se conocia el tipo exacto del parametro).
-- ---------------------------------------------------------------------
DO $fix$
DECLARE
    r RECORD;
BEGIN
    FOR r IN SELECT oid::regprocedure AS firma FROM pg_proc
              WHERE proname = 'fn_obtener_usuario_por_dni' AND pronamespace = 'public'::regnamespace
    LOOP
        EXECUTE 'DROP FUNCTION ' || r.firma;
    END LOOP;
END
$fix$;

CREATE FUNCTION fn_obtener_usuario_por_dni(p_dni VARCHAR)
RETURNS SETOF usuario
LANGUAGE sql
AS $body$
    SELECT * FROM usuario WHERE dni = p_dni;
$body$;


-- ---------------------------------------------------------------------
-- 2) Submenu G03 "Permisos" (/app/permisos) dentro de Mantenimiento (G01)
-- ---------------------------------------------------------------------
INSERT INTO menu
VALUES ('G03', 'Permisos', '2', '/app/permisos', '12345678', NULL, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT (codmenu) DO NOTHING;


-- ---------------------------------------------------------------------
-- 3) Migracion: el perfil 01 recibe TODOS los menus la primera vez (si perfil_menu de 01
--    esta vacio) y el usuario 12345678 queda como Administrador. Luego G03 siempre.
-- ---------------------------------------------------------------------
INSERT INTO perfil_menu (codperfil, codmenu)
SELECT '01', m.codmenu
  FROM menu m
 WHERE NOT EXISTS (SELECT 1 FROM perfil_menu WHERE codperfil = '01')
ON CONFLICT DO NOTHING;

INSERT INTO perfil_menu (codperfil, codmenu)
VALUES ('01', 'G01'), ('01', 'G03')
ON CONFLICT DO NOTHING;

UPDATE usuario SET codperfil = '01' WHERE dni = '12345678' AND codperfil IS NULL;

INSERT INTO usuario_perfil
VALUES ('01', 'G03', 'A', '12345678', '01')
ON CONFLICT (codusuario, codmenu) DO NOTHING;


-- ---------------------------------------------------------------------
-- 4) fn_sync_usuario_menus: reescribe usuario_perfil de UN usuario segun su perfil.
--    Si el usuario no tiene perfil no hace nada.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_sync_usuario_menus(p_dni VARCHAR)
RETURNS VOID
LANGUAGE plpgsql
AS $body$
DECLARE
    v_perfil char(2);
BEGIN
    SELECT u.codperfil INTO v_perfil FROM usuario u WHERE u.dni = p_dni;
    IF v_perfil IS NULL THEN
        RETURN;
    END IF;

    DELETE FROM usuario_perfil WHERE codusuario = p_dni;

    INSERT INTO usuario_perfil (codperfil, codmenu, estado, codusuario, codlocal)
    SELECT v_perfil, pm.codmenu, 'A', p_dni, '01'
      FROM perfil_menu pm
     WHERE pm.codperfil = v_perfil;
END;
$body$;


-- ---------------------------------------------------------------------
-- 5) Perfiles: lista, registrar, editar (nombre y estado)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION sp_perfiles_lista()
RETURNS TABLE (
    codperfil character,
    nombre    character varying,
    estado    character,
    menus     bigint,
    usuarios  bigint
)
LANGUAGE sql
AS $body$
    SELECT p.codperfil, p.nombre, p.estado,
           (SELECT COUNT(*) FROM perfil_menu pm WHERE pm.codperfil = p.codperfil),
           (SELECT COUNT(*) FROM usuario u WHERE u.codperfil = p.codperfil)
      FROM perfil p
     ORDER BY p.codperfil;
$body$;

CREATE OR REPLACE FUNCTION fn_insertar_perfil(p_nombre VARCHAR, p_codusuario VARCHAR)
RETURNS CHAR(2)
LANGUAGE plpgsql
AS $body$
DECLARE
    v_nombre VARCHAR := btrim(COALESCE(p_nombre, ''));
    v_sig    INTEGER;
BEGIN
    IF v_nombre = '' OR length(v_nombre) > 40 THEN
        RAISE EXCEPTION 'El nombre del perfil es obligatorio (máximo 40 caracteres)' USING ERRCODE = 'U0019';
    END IF;
    IF EXISTS (SELECT 1 FROM perfil WHERE lower(nombre) = lower(v_nombre)) THEN
        RAISE EXCEPTION 'Ya existe el perfil "%"', v_nombre USING ERRCODE = 'U0019';
    END IF;

    SELECT COALESCE(MAX(codperfil::INTEGER), 0) + 1 INTO v_sig FROM perfil;
    IF v_sig > 99 THEN
        RAISE EXCEPTION 'Se alcanzó el límite de 99 perfiles' USING ERRCODE = 'U0019';
    END IF;

    INSERT INTO perfil (codperfil, nombre, codusuario)
    VALUES (lpad(v_sig::TEXT, 2, '0'), v_nombre, p_codusuario);

    RETURN lpad(v_sig::TEXT, 2, '0');
END;
$body$;

-- Devuelve 1 (ok) o 0 (no existe). El perfil 01 no se deshabilita.
-- Deshabilitar un perfil con usuarios no se permite (primero reasignarlos).
CREATE OR REPLACE FUNCTION fn_actualizar_perfil(p_codperfil CHAR, p_nombre VARCHAR, p_estado CHAR, p_codusuario VARCHAR)
RETURNS INTEGER
LANGUAGE plpgsql
AS $body$
DECLARE
    v_nombre VARCHAR := btrim(COALESCE(p_nombre, ''));
BEGIN
    IF NOT EXISTS (SELECT 1 FROM perfil WHERE codperfil = p_codperfil) THEN
        RETURN 0;
    END IF;
    IF v_nombre = '' OR length(v_nombre) > 40 THEN
        RAISE EXCEPTION 'El nombre del perfil es obligatorio (máximo 40 caracteres)' USING ERRCODE = 'U0019';
    END IF;
    IF p_estado NOT IN ('0', '1') THEN
        RAISE EXCEPTION 'Estado inválido' USING ERRCODE = 'U0019';
    END IF;
    IF EXISTS (SELECT 1 FROM perfil WHERE lower(nombre) = lower(v_nombre) AND codperfil <> p_codperfil) THEN
        RAISE EXCEPTION 'Ya existe el perfil "%"', v_nombre USING ERRCODE = 'U0019';
    END IF;
    IF p_estado = '0' THEN
        IF p_codperfil = '01' THEN
            RAISE EXCEPTION 'El perfil Administrador no se puede deshabilitar' USING ERRCODE = 'U0019';
        END IF;
        IF EXISTS (SELECT 1 FROM usuario WHERE codperfil = p_codperfil) THEN
            RAISE EXCEPTION 'No se puede deshabilitar: hay usuarios con este perfil. Cámbieles el perfil primero.' USING ERRCODE = 'U0019';
        END IF;
    END IF;

    UPDATE perfil
       SET nombre = v_nombre, estado = p_estado, codusuario = p_codusuario,
           fechamodificacion = CURRENT_TIMESTAMP
     WHERE codperfil = p_codperfil;
    RETURN 1;
END;
$body$;


-- ---------------------------------------------------------------------
-- 6) Menus: todos los menus (para el arbol de casillas) y los de un perfil
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION sp_permisos_menus_lista()
RETURNS TABLE (
    codmenu    character,
    nombremenu character varying,
    nivel      character,
    url        character varying
)
LANGUAGE sql
AS $body$
    SELECT m.codmenu, m.nombremenu, m.nivel, m.url
      FROM menu m
     ORDER BY m.codmenu;
$body$;

CREATE OR REPLACE FUNCTION sp_perfil_menus(p_codperfil CHAR)
RETURNS TABLE (codmenu character)
LANGUAGE sql
AS $body$
    SELECT pm.codmenu FROM perfil_menu pm WHERE pm.codperfil = p_codperfil ORDER BY pm.codmenu;
$body$;

-- Reemplaza los menus del perfil por la lista recibida y reescribe usuario_perfil de todos
-- los usuarios con ese perfil. Devuelve cuantos usuarios se actualizaron.
CREATE OR REPLACE FUNCTION fn_guardar_perfil_menus(p_codperfil CHAR, p_codmenus TEXT[], p_codusuario VARCHAR)
RETURNS INTEGER
LANGUAGE plpgsql
AS $body$
DECLARE
    v_dni   VARCHAR;
    v_total INTEGER := 0;
BEGIN
    IF NOT EXISTS (SELECT 1 FROM perfil WHERE codperfil = p_codperfil) THEN
        RAISE EXCEPTION 'El perfil no existe' USING ERRCODE = 'U0019';
    END IF;

    -- Solo menus que existen; el padre de cada hijo se agrega solo (C02 -> C01).
    CREATE TEMP TABLE IF NOT EXISTS tmp_perfil_menus (codmenu char(3)) ON COMMIT DROP;
    DELETE FROM tmp_perfil_menus;

    INSERT INTO tmp_perfil_menus (codmenu)
    SELECT DISTINCT m.codmenu
      FROM menu m
     WHERE m.codmenu = ANY (COALESCE(p_codmenus, ARRAY[]::TEXT[]));

    INSERT INTO tmp_perfil_menus (codmenu)
    SELECT DISTINCT p.codmenu
      FROM menu p
     WHERE p.nivel = '1'
       AND p.codmenu IN (SELECT substr(t.codmenu, 1, 1) || '01' FROM tmp_perfil_menus t)
       AND p.codmenu NOT IN (SELECT t.codmenu FROM tmp_perfil_menus t);

    IF p_codperfil = '01' THEN
        INSERT INTO tmp_perfil_menus (codmenu)
        SELECT x FROM (VALUES ('G01'), ('G03')) v(x)
         WHERE x NOT IN (SELECT t.codmenu FROM tmp_perfil_menus t);
    END IF;

    DELETE FROM perfil_menu WHERE codperfil = p_codperfil;
    INSERT INTO perfil_menu (codperfil, codmenu)
    SELECT p_codperfil, t.codmenu FROM tmp_perfil_menus t;

    UPDATE perfil SET codusuario = p_codusuario, fechamodificacion = CURRENT_TIMESTAMP
     WHERE codperfil = p_codperfil;

    FOR v_dni IN SELECT u.dni FROM usuario u WHERE u.codperfil = p_codperfil LOOP
        PERFORM fn_sync_usuario_menus(v_dni);
        v_total := v_total + 1;
    END LOOP;

    RETURN v_total;
END;
$body$;


-- ---------------------------------------------------------------------
-- 7) Usuarios: lista, registrar, editar, cambiar estado
--    (la clave NUNCA sale en la lista)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION sp_usuarios_lista()
RETURNS TABLE (
    idusuario      integer,
    dni            character varying,
    nombrecompleto character varying,
    nombre         character varying,
    paterno        character varying,
    materno        character varying,
    genero         character,
    estado         character,
    codperfil      character,
    perfil         character varying,
    fechacreacion  timestamp without time zone
)
LANGUAGE sql
AS $body$
    SELECT u.idusuario, u.dni, u.nombrecompleto, u.nombre, u.paterno, u.materno,
           u.genero, u.estado, u.codperfil, p.nombre, u.fechacreacion
      FROM usuario u
      LEFT JOIN perfil p ON p.codperfil = u.codperfil
     ORDER BY u.nombrecompleto;
$body$;

-- Valida los datos comunes; lanza U0020 con el motivo.
CREATE OR REPLACE FUNCTION fn_validar_datos_usuario(
    p_dni VARCHAR, p_nombre VARCHAR, p_paterno VARCHAR, p_genero CHAR, p_codperfil CHAR)
RETURNS VOID
LANGUAGE plpgsql
AS $body$
BEGIN
    IF btrim(COALESCE(p_dni, '')) !~ '^[0-9A-Za-z]{8,20}$' THEN
        RAISE EXCEPTION 'El DNI debe tener entre 8 y 20 letras o números, sin espacios' USING ERRCODE = 'U0020';
    END IF;
    IF btrim(COALESCE(p_nombre, '')) = '' OR btrim(COALESCE(p_paterno, '')) = '' THEN
        RAISE EXCEPTION 'El nombre y el apellido paterno son obligatorios' USING ERRCODE = 'U0020';
    END IF;
    IF p_genero IS NOT NULL AND p_genero NOT IN ('M', 'F') THEN
        RAISE EXCEPTION 'Género inválido (M o F)' USING ERRCODE = 'U0020';
    END IF;
    IF p_codperfil IS NOT NULL AND NOT EXISTS (SELECT 1 FROM perfil WHERE codperfil = p_codperfil AND estado = '1') THEN
        RAISE EXCEPTION 'El perfil no existe o está deshabilitado' USING ERRCODE = 'U0020';
    END IF;
END;
$body$;

-- Devuelve el idusuario nuevo. Nace habilitado ('1'). La clave minimo 6 caracteres.
CREATE OR REPLACE FUNCTION fn_insertar_usuario(
    p_dni VARCHAR, p_nombre VARCHAR, p_paterno VARCHAR, p_materno VARCHAR,
    p_genero CHAR, p_clave VARCHAR, p_codperfil CHAR, p_codusuario VARCHAR)
RETURNS INTEGER
LANGUAGE plpgsql
AS $body$
DECLARE
    v_dni      VARCHAR := btrim(COALESCE(p_dni, ''));
    v_nombre   VARCHAR := btrim(COALESCE(p_nombre, ''));
    v_paterno  VARCHAR := btrim(COALESCE(p_paterno, ''));
    v_materno  VARCHAR := btrim(COALESCE(p_materno, ''));
    v_id       INTEGER;
BEGIN
    PERFORM fn_validar_datos_usuario(v_dni, v_nombre, v_paterno, p_genero, p_codperfil);
    IF length(COALESCE(p_clave, '')) < 6 THEN
        RAISE EXCEPTION 'La clave debe tener al menos 6 caracteres' USING ERRCODE = 'U0020';
    END IF;
    IF EXISTS (SELECT 1 FROM usuario WHERE dni = v_dni) THEN
        RAISE EXCEPTION 'Ya existe un usuario con el DNI %', v_dni USING ERRCODE = 'U0020';
    END IF;

    SELECT COALESCE(MAX(idusuario), 0) + 1 INTO v_id FROM usuario;

    INSERT INTO usuario (idusuario, dni, nombrecompleto, paterno, materno, nombre,
                         fechacreacion, genero, estado, clave, codperfil)
    OVERRIDING SYSTEM VALUE
    VALUES (v_id, v_dni,
            btrim(v_nombre || ' ' || v_paterno || ' ' || v_materno),
            v_paterno, NULLIF(v_materno, ''), v_nombre,
            CURRENT_TIMESTAMP, p_genero, '1', p_clave, p_codperfil);

    PERFORM fn_sync_usuario_menus(v_dni);
    RETURN v_id;
END;
$body$;

-- Edita datos y perfil. p_clave NULL o vacia = no cambia la clave.
-- Devuelve 1 (ok) o 0 (no existe). El DNI no se cambia.
CREATE OR REPLACE FUNCTION fn_actualizar_usuario(
    p_dni VARCHAR, p_nombre VARCHAR, p_paterno VARCHAR, p_materno VARCHAR,
    p_genero CHAR, p_clave VARCHAR, p_codperfil CHAR, p_codusuario VARCHAR)
RETURNS INTEGER
LANGUAGE plpgsql
AS $body$
DECLARE
    v_nombre   VARCHAR := btrim(COALESCE(p_nombre, ''));
    v_paterno  VARCHAR := btrim(COALESCE(p_paterno, ''));
    v_materno  VARCHAR := btrim(COALESCE(p_materno, ''));
    v_actual   usuario%ROWTYPE;
BEGIN
    SELECT * INTO v_actual FROM usuario WHERE dni = p_dni;
    IF NOT FOUND THEN
        RETURN 0;
    END IF;

    PERFORM fn_validar_datos_usuario(p_dni, v_nombre, v_paterno, p_genero, p_codperfil);
    IF COALESCE(p_clave, '') <> '' AND length(p_clave) < 6 THEN
        RAISE EXCEPTION 'La clave debe tener al menos 6 caracteres' USING ERRCODE = 'U0020';
    END IF;

    -- Quitarle el perfil Administrador al ultimo administrador activo no se permite.
    IF v_actual.codperfil = '01' AND p_codperfil IS DISTINCT FROM '01' AND v_actual.estado = '1'
       AND NOT EXISTS (SELECT 1 FROM usuario WHERE codperfil = '01' AND estado = '1' AND dni <> p_dni) THEN
        RAISE EXCEPTION 'Debe quedar al menos un administrador activo' USING ERRCODE = 'U0020';
    END IF;

    UPDATE usuario
       SET nombre = v_nombre,
           paterno = v_paterno,
           materno = NULLIF(v_materno, ''),
           nombrecompleto = btrim(v_nombre || ' ' || v_paterno || ' ' || v_materno),
           genero = p_genero,
           clave = CASE WHEN COALESCE(p_clave, '') = '' THEN clave ELSE p_clave END,
           codperfil = p_codperfil
     WHERE dni = p_dni;

    -- Si cambio de perfil (o recien se le asigna uno), se reescriben sus menus.
    IF v_actual.codperfil IS DISTINCT FROM p_codperfil THEN
        PERFORM fn_sync_usuario_menus(p_dni);
    END IF;
    RETURN 1;
END;
$body$;

-- Habilita/deshabilita. p_dni_actor = DNI de quien lo pide (no puede deshabilitarse a si mismo).
-- Devuelve 1 (ok) o 0 (no existe).
CREATE OR REPLACE FUNCTION fn_cambiar_estado_usuario(p_dni VARCHAR, p_estado CHAR, p_dni_actor VARCHAR)
RETURNS INTEGER
LANGUAGE plpgsql
AS $body$
DECLARE
    v_actual usuario%ROWTYPE;
BEGIN
    SELECT * INTO v_actual FROM usuario WHERE dni = p_dni;
    IF NOT FOUND THEN
        RETURN 0;
    END IF;
    IF p_estado NOT IN ('0', '1') THEN
        RAISE EXCEPTION 'Estado inválido' USING ERRCODE = 'U0020';
    END IF;
    IF p_estado = '0' THEN
        IF p_dni = p_dni_actor THEN
            RAISE EXCEPTION 'No puede deshabilitar su propio usuario' USING ERRCODE = 'U0020';
        END IF;
        IF v_actual.codperfil = '01' AND v_actual.estado = '1'
           AND NOT EXISTS (SELECT 1 FROM usuario WHERE codperfil = '01' AND estado = '1' AND dni <> p_dni) THEN
            RAISE EXCEPTION 'Debe quedar al menos un administrador activo' USING ERRCODE = 'U0020';
        END IF;
    END IF;

    UPDATE usuario SET estado = p_estado WHERE dni = p_dni;
    RETURN 1;
END;
$body$;


-- =====================================================================
-- PRUEBAS (ejecutar una por una; las que escriben, dentro de una transaccion que se deshace)
-- =====================================================================
-- SELECT * FROM sp_perfiles_lista();                          -- 01 Administrador (todos los menus, 1 usuario), 02 Vendedor (0 menus)
-- SELECT * FROM sp_usuarios_lista();                          -- 12345678 con perfil 01
-- SELECT * FROM sp_permisos_menus_lista();                    -- todos los menus, incluido G03
-- SELECT * FROM sp_menu_lista_hijos('12345678') WHERE codmenu = 'G03';
-- BEGIN;
--   SELECT fn_guardar_perfil_menus('02', ARRAY['B02','A02'], '12345678');   -- agrega solos B01 y A01
--   SELECT * FROM sp_perfil_menus('02');                                    -- A01 A02 B01 B02
--   SELECT fn_insertar_usuario('70123456','Maria','Quispe','Rojas','F','vend2026','02','12345678');  -- id nuevo
--   SELECT * FROM sp_menu_lista_hijos('70123456');                          -- A01 A02 B01 B02
--   SELECT fn_guardar_perfil_menus('02', ARRAY['B02'], '12345678');         -- 1 usuario actualizado
--   SELECT * FROM sp_menu_lista_hijos('70123456');                          -- solo B01 B02
--   SELECT fn_insertar_usuario('70123456','Otra','Persona',NULL,NULL,'123456','02','12345678');      -- U0020 DNI repetido
--   SELECT fn_cambiar_estado_usuario('12345678','0','12345678');            -- U0020 no puede deshabilitarse
--   SELECT fn_actualizar_usuario('12345678','Juan','Araujo',NULL,'M',NULL,'02','12345678');          -- U0020 ultimo administrador
--   SELECT fn_insertar_perfil('vendedor','12345678');                       -- U0019 repetido (sin importar mayusculas)
-- ROLLBACK;
