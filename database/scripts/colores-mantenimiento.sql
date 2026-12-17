-- =====================================================================
-- Paleta de colores (propuesta 2026-11-04) - SOLO BASE DE DATOS
--
-- Catalogo INDEPENDIENTE de los colores que el cliente tiene en su almacen
-- (no esta ligado a productos, por eso deshabilitar siempre se permite).
-- Maqueta: Maquetas\paleta-colores.html
--
-- * La tabla se crea VACIA: el usuario agrega sus colores desde la pantalla.
-- * Columna estado: '1' = habilitado, '0' = deshabilitado (la "eliminacion" es logica).
-- * Registrar: el id se genera solo (001, 002, ...) y se bloquea el NOMBRE repetido.
-- * Editar: cambia nombre, codigo hex y familia (tambien bloquea el nombre repetido).
-- * Hex repetido: NO se bloquea, solo se AVISA (decision del usuario). El backend/front
--   consulta fn_buscar_color_por_hex antes de guardar y muestra el aviso.
-- * La familia (Rojos, Azules, ...) se guarda en la base; la calcula el front y el usuario
--   puede cambiarla.
-- * Submenu nuevo G02 "Paleta de colores" (/app/colores) dentro de Mantenimiento (G01).
--
-- Codigos de error (ERRCODE) que el backend debera capturar:
--   U0017 = ya existe un color con ese nombre
--   U0018 = se llego al limite de 999 colores
--
-- Se puede ejecutar mas de una vez sin duplicar ni borrar datos.
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) Tabla colores (vacia)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS public.colores (
    idcolor           char(3)      PRIMARY KEY,
    descripcion       varchar(150) NOT NULL,
    hex               char(7)      NOT NULL,
    familia           varchar(20)  NOT NULL,
    estado            char(1)      NOT NULL DEFAULT '1',
    codusuario        varchar(20),
    fecharegistro     timestamp    DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion timestamp    DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT ck_colores_estado  CHECK (estado IN ('0', '1')),
    CONSTRAINT ck_colores_hex     CHECK (hex ~ '^#[0-9A-F]{6}$'),
    CONSTRAINT ck_colores_familia CHECK (familia IN
        ('Rojos', 'Naranjas', 'Amarillos', 'Verdes', 'Azules', 'Morados', 'Rosados', 'Marrones', 'Neutros'))
);


-- ---------------------------------------------------------------------
-- 2) sp_colores_lista: p_solo_habilitados = TRUE para combos futuros;
--    por defecto trae todos (la pagina de la paleta filtra en pantalla).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION sp_colores_lista(p_solo_habilitados BOOLEAN DEFAULT FALSE)
RETURNS TABLE (
    idcolor     character,
    descripcion character varying,
    hex         character,
    familia     character varying,
    estado      character
)
LANGUAGE sql
AS $body$
    SELECT c.idcolor, c.descripcion, c.hex, c.familia, c.estado
      FROM colores c
     WHERE (NOT p_solo_habilitados OR c.estado = '1')
     ORDER BY c.idcolor;
$body$;


-- ---------------------------------------------------------------------
-- 3) fn_buscar_color_duplicado: id del color con el mismo nombre (sin mayusculas,
--    espacios ni tildes), o NULL. p_excluir permite ignorar el propio al editar.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_buscar_color_duplicado(
    p_descripcion character varying,
    p_excluir     character DEFAULT NULL)
RETURNS character
LANGUAGE sql
AS $body$
    SELECT c.idcolor
      FROM colores c
     WHERE translate(lower(btrim(c.descripcion)), 'áéíóúü', 'aeiouu')
         = translate(lower(btrim(p_descripcion)), 'áéíóúü', 'aeiouu')
       AND (p_excluir IS NULL OR c.idcolor <> p_excluir)
     LIMIT 1;
$body$;


-- ---------------------------------------------------------------------
-- 4) fn_buscar_color_por_hex: NOMBRE del color que ya tiene ese codigo hex, o NULL.
--    Solo sirve para AVISAR (no bloquea). p_excluir ignora el propio al editar.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_buscar_color_por_hex(
    p_hex     character varying,
    p_excluir character DEFAULT NULL)
RETURNS character varying
LANGUAGE sql
AS $body$
    SELECT c.descripcion
      FROM colores c
     WHERE c.hex = upper(btrim(p_hex))
       AND (p_excluir IS NULL OR c.idcolor <> p_excluir)
     ORDER BY c.idcolor
     LIMIT 1;
$body$;


-- ---------------------------------------------------------------------
-- 5) fn_insertar_color: genera el id y registra. Devuelve el id nuevo.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_insertar_color(
    p_descripcion   character varying,
    p_hex           character varying,
    p_familia       character varying,
    p_fecharegistro timestamp without time zone,
    p_codusuario    character varying)
RETURNS character
LANGUAGE plpgsql
AS $function$
DECLARE
    v_siguiente INTEGER;
    v_id        CHAR(3);
BEGIN
    -- Un registro a la vez: evita que dos usuarios obtengan el mismo id.
    PERFORM pg_advisory_xact_lock(hashtext('colores_insertar'));

    IF fn_buscar_color_duplicado(p_descripcion) IS NOT NULL THEN
        RAISE EXCEPTION 'Ya existe el color "%"', btrim(p_descripcion) USING ERRCODE = 'U0017';
    END IF;

    SELECT COALESCE(MAX(idcolor::INTEGER), 0) + 1
      INTO v_siguiente
      FROM colores
     WHERE idcolor ~ '^[0-9]+$';

    IF v_siguiente > 999 THEN
        RAISE EXCEPTION 'Se alcanzó el límite de 999 colores' USING ERRCODE = 'U0018';
    END IF;

    v_id := lpad(v_siguiente::TEXT, 3, '0');

    INSERT INTO colores (idcolor, descripcion, hex, familia, estado, codusuario, fecharegistro, fechamodificacion)
    VALUES (v_id, btrim(p_descripcion), upper(btrim(p_hex)), p_familia, '1', p_codusuario,
            p_fecharegistro, p_fecharegistro);

    RETURN v_id;
END;
$function$;


-- ---------------------------------------------------------------------
-- 6) fn_actualizar_color: cambia nombre, hex y familia. Devuelve 1 (ok) o 0 (no existe).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_actualizar_color(
    p_idcolor           character,
    p_descripcion       character varying,
    p_hex               character varying,
    p_familia           character varying,
    p_fechamodificacion timestamp without time zone,
    p_codusuario        character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM colores WHERE idcolor = p_idcolor) THEN
        RETURN 0;
    END IF;

    IF fn_buscar_color_duplicado(p_descripcion, p_idcolor) IS NOT NULL THEN
        RAISE EXCEPTION 'Ya existe el color "%"', btrim(p_descripcion) USING ERRCODE = 'U0017';
    END IF;

    UPDATE colores
       SET descripcion       = btrim(p_descripcion),
           hex               = upper(btrim(p_hex)),
           familia           = p_familia,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idcolor = p_idcolor;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 7) fn_cambiar_estado_color: habilita ('1') o deshabilita ('0').
--    Devuelve: 1 = hecho, 0 = no existe, -2 = estado invalido.
--    Siempre se puede deshabilitar (el catalogo no esta ligado a productos).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_cambiar_estado_color(
    p_idcolor           character,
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

    IF NOT EXISTS (SELECT 1 FROM colores WHERE idcolor = p_idcolor) THEN
        RETURN 0;
    END IF;

    UPDATE colores
       SET estado            = p_estado,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idcolor = p_idcolor
       AND estado <> p_estado;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 8) Submenu "Paleta de colores" (G02) dentro de Mantenimiento (G01), y permiso para el
--    usuario actual. Se puede ejecutar mas de una vez sin duplicar.
--    Otros usuarios necesitan su propia fila en usuario_perfil para verlo en el sidebar.
-- ---------------------------------------------------------------------
INSERT INTO menu
VALUES ('G02', 'Paleta de colores', '2', '/app/colores', '12345678', NULL, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT (codmenu) DO NOTHING;

INSERT INTO usuario_perfil
VALUES ('01', 'G02', 'A', '12345678', '01')
ON CONFLICT (codusuario, codmenu) DO NOTHING;


-- =====================================================================
-- PRUEBAS (ejecutar una por una; dentro de una transaccion que se deshace)
-- =====================================================================
-- SELECT * FROM menu WHERE codmenu LIKE 'G%';                  -- G01 Mantenimiento y G02 nuevo
-- SELECT * FROM sp_colores_lista();                            -- vacia
-- SELECT * FROM sp_menu_lista_hijos('12345678') WHERE codmenu = 'G02';
-- BEGIN;
--   SELECT fn_insertar_color('  Rojo cereza ', '#c41e3a', 'Rojos', now()::timestamp, '12345678');   -- 001
--   SELECT fn_buscar_color_por_hex('#C41E3A');                 -- 'Rojo cereza' (para avisar)
--   SELECT fn_insertar_color('Rojo CEREZA', '#FF0000', 'Rojos', now()::timestamp, '12345678');      -- U0017 nombre repetido
--   SELECT fn_insertar_color('Rojo vivo', '#C41E3A', 'Rojos', now()::timestamp, '12345678');        -- 002 (mismo hex: solo se avisa)
--   SELECT fn_actualizar_color('002', 'Rojo vivo', '#FF0000', 'Rojos', now()::timestamp, '12345678'); -- 1
--   SELECT fn_cambiar_estado_color('002', '0', now()::timestamp, '12345678');                       -- 1
--   SELECT * FROM sp_colores_lista(TRUE);                      -- solo la 001
--   SELECT fn_cambiar_estado_color('999', '0', now()::timestamp, '12345678');                       -- 0 (no existe)
-- ROLLBACK;
