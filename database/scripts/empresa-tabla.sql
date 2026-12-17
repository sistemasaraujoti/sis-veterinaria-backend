-- =====================================================================
-- Tabla empresa + funciones (2026-10-19) - SOLO BASE DE DATOS
-- (El RUC solo se valida por formato: 11 digitos. No usa fn_ruc_valido.)
--
-- Datos de la empresa que usa el sistema. Sirve para la pantalla "Configuracion de la
-- empresa" y para tomar los datos al emitir comprobantes.
--
--   * UNA sola fila (idempresa = 1, lo garantiza un CHECK).
--   * La fila no existe al principio: se crea al guardar por primera vez (fn_guardar_empresa).
--   * El logo se guarda en la misma tabla (bytea) y se pide aparte para no cargarlo
--     en cada consulta de los datos.
--   * igv: fraccion (0.1800 = 18 %). moneda: simbolo (S/). codmoneda: codigo ISO (PEN).
--
-- Codigo de error (ERRCODE) que el backend debera capturar:
--   U0010 = datos invalidos (el mensaje dice cual)
-- =====================================================================

CREATE TABLE IF NOT EXISTS public.empresa (
    idempresa       smallint      NOT NULL DEFAULT 1,
    razonsocial     varchar(250)  NOT NULL,
    nombrecomercial varchar(250)  NULL,
    ruc             char(11)      NOT NULL,
    direccion       varchar(250)  NOT NULL,
    ubigeo          char(6)       NULL,
    departamento    varchar(50)   NULL,
    provincia       varchar(50)   NULL,
    distrito        varchar(50)   NULL,
    telefono        varchar(20)   NULL,
    correo          varchar(100)  NOT NULL,
    moneda          varchar(5)    NOT NULL DEFAULT 'S/',
    codmoneda       char(3)       NOT NULL DEFAULT 'PEN',
    igv             numeric(5,4)  NOT NULL DEFAULT 0.1800,

    -- Logo (imagen)
    logo            bytea         NULL,
    logotipo        varchar(50)   NULL,   -- p. ej. image/png

    -- Control (igual que las otras tablas)
    codusuario      varchar(20)   NULL,
    fecreg          timestamp     NULL DEFAULT CURRENT_TIMESTAMP,
    fecmod          timestamp     NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_empresa PRIMARY KEY (idempresa),
    CONSTRAINT ck_empresa_unica CHECK (idempresa = 1),
    CONSTRAINT ck_empresa_ruc CHECK (ruc ~ '^[0-9]{11}$'),
    CONSTRAINT ck_empresa_ubigeo CHECK (ubigeo IS NULL OR ubigeo ~ '^[0-9]{6}$'),
    CONSTRAINT ck_empresa_codmoneda CHECK (codmoneda ~ '^[A-Z]{3}$'),
    CONSTRAINT ck_empresa_igv CHECK (igv >= 0 AND igv <= 1)
);


-- ---------------------------------------------------------------------
-- 1) fn_guardar_empresa: crea la fila la primera vez y la actualiza despues.
--    No toca el logo. Texto vacio = NULL (en los opcionales).
--    Razon social, nombre comercial, departamento, provincia y distrito en MAYUSCULAS;
--    correo en minusculas; codmoneda en MAYUSCULAS.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_guardar_empresa(
    p_razonsocial     character varying,
    p_nombrecomercial character varying,
    p_ruc             character varying,
    p_direccion       character varying,
    p_ubigeo          character varying,
    p_departamento    character varying,
    p_provincia       character varying,
    p_distrito        character varying,
    p_telefono        character varying,
    p_correo          character varying,
    p_moneda          character varying,
    p_codmoneda       character varying,
    p_igv             numeric,
    p_fecha           timestamp without time zone,
    p_codusuario      character varying)
RETURNS void
LANGUAGE plpgsql
AS $function$
DECLARE
    v_razon   VARCHAR(250) := upper(NULLIF(btrim(p_razonsocial), ''));
    v_comerc  VARCHAR(250) := upper(NULLIF(btrim(p_nombrecomercial), ''));
    v_ruc     VARCHAR(11)  := NULLIF(btrim(p_ruc), '');
    v_direc   VARCHAR(250) := NULLIF(btrim(p_direccion), '');
    v_ubigeo  VARCHAR(6)   := NULLIF(btrim(p_ubigeo), '');
    v_depto   VARCHAR(50)  := upper(NULLIF(btrim(p_departamento), ''));
    v_prov    VARCHAR(50)  := upper(NULLIF(btrim(p_provincia), ''));
    v_dist    VARCHAR(50)  := upper(NULLIF(btrim(p_distrito), ''));
    v_telef   VARCHAR(20)  := NULLIF(btrim(p_telefono), '');
    v_correo  VARCHAR(100) := lower(NULLIF(btrim(p_correo), ''));
    v_moneda  VARCHAR(5)   := NULLIF(btrim(p_moneda), '');
    v_codmon  VARCHAR(3)   := upper(NULLIF(btrim(p_codmoneda), ''));
BEGIN
    IF v_razon IS NULL THEN
        RAISE EXCEPTION 'Ingrese la razón social' USING ERRCODE = 'U0010';
    END IF;
    IF length(v_razon) > 250 OR length(v_comerc) > 250 OR length(v_direc) > 250 THEN
        RAISE EXCEPTION 'Razón social, nombre comercial y dirección admiten hasta 250 caracteres' USING ERRCODE = 'U0010';
    END IF;
    -- Solo se exige el formato (11 digitos); no se valida el digito verificador.
    IF v_ruc IS NULL OR v_ruc !~ '^[0-9]{11}$' THEN
        RAISE EXCEPTION 'El RUC debe tener 11 dígitos' USING ERRCODE = 'U0010';
    END IF;
    IF v_direc IS NULL THEN
        RAISE EXCEPTION 'Ingrese la dirección' USING ERRCODE = 'U0010';
    END IF;
    IF v_ubigeo IS NOT NULL AND v_ubigeo !~ '^[0-9]{6}$' THEN
        RAISE EXCEPTION 'El ubigeo debe tener 6 dígitos' USING ERRCODE = 'U0010';
    END IF;
    IF length(v_depto) > 50 OR length(v_prov) > 50 OR length(v_dist) > 50 THEN
        RAISE EXCEPTION 'Departamento, provincia y distrito admiten hasta 50 caracteres' USING ERRCODE = 'U0010';
    END IF;
    IF length(v_telef) > 20 THEN
        RAISE EXCEPTION 'El teléfono admite hasta 20 caracteres' USING ERRCODE = 'U0010';
    END IF;
    IF v_correo IS NULL OR length(v_correo) > 100 OR v_correo !~ '^[^@\s]+@[^@\s]+\.[^@\s]+$' THEN
        RAISE EXCEPTION 'El correo no es válido' USING ERRCODE = 'U0010';
    END IF;
    IF v_moneda IS NULL OR length(v_moneda) > 5 THEN
        RAISE EXCEPTION 'Ingrese el símbolo de la moneda (hasta 5 caracteres)' USING ERRCODE = 'U0010';
    END IF;
    IF v_codmon IS NULL OR v_codmon !~ '^[A-Z]{3}$' THEN
        RAISE EXCEPTION 'El código de moneda debe tener 3 letras (por ejemplo PEN)' USING ERRCODE = 'U0010';
    END IF;
    IF p_igv IS NULL OR p_igv < 0 OR p_igv > 1 THEN
        RAISE EXCEPTION 'El IGV debe estar entre 0 y 1 (por ejemplo 0.18)' USING ERRCODE = 'U0010';
    END IF;

    INSERT INTO empresa
        (idempresa, razonsocial, nombrecomercial, ruc, direccion, ubigeo, departamento, provincia,
         distrito, telefono, correo, moneda, codmoneda, igv, codusuario, fecreg, fecmod)
    VALUES
        (1, v_razon, v_comerc, v_ruc, v_direc, v_ubigeo, v_depto, v_prov,
         v_dist, v_telef, v_correo, v_moneda, v_codmon, p_igv, p_codusuario, p_fecha, p_fecha)
    ON CONFLICT (idempresa) DO UPDATE
       SET razonsocial     = EXCLUDED.razonsocial,
           nombrecomercial = EXCLUDED.nombrecomercial,
           ruc             = EXCLUDED.ruc,
           direccion       = EXCLUDED.direccion,
           ubigeo          = EXCLUDED.ubigeo,
           departamento    = EXCLUDED.departamento,
           provincia       = EXCLUDED.provincia,
           distrito        = EXCLUDED.distrito,
           telefono        = EXCLUDED.telefono,
           correo          = EXCLUDED.correo,
           moneda          = EXCLUDED.moneda,
           codmoneda       = EXCLUDED.codmoneda,
           igv             = EXCLUDED.igv,
           codusuario      = EXCLUDED.codusuario,
           fecmod          = EXCLUDED.fecmod;
END;
$function$;


-- ---------------------------------------------------------------------
-- 2) sp_empresa_obtener: los datos de la empresa (0 o 1 fila). No trae el logo,
--    solo si tiene (tienelogo).
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_empresa_obtener();

CREATE OR REPLACE FUNCTION sp_empresa_obtener()
RETURNS TABLE (
    razonsocial     VARCHAR,
    nombrecomercial VARCHAR,
    ruc             VARCHAR,
    direccion       VARCHAR,
    ubigeo          VARCHAR,
    departamento    VARCHAR,
    provincia       VARCHAR,
    distrito        VARCHAR,
    telefono        VARCHAR,
    correo          VARCHAR,
    moneda          VARCHAR,
    codmoneda       VARCHAR,
    igv             NUMERIC,
    tienelogo       BOOLEAN
)
LANGUAGE sql
AS $body$
    SELECT e.razonsocial::VARCHAR,
           e.nombrecomercial::VARCHAR,
           e.ruc::VARCHAR,
           e.direccion::VARCHAR,
           e.ubigeo::VARCHAR,
           e.departamento::VARCHAR,
           e.provincia::VARCHAR,
           e.distrito::VARCHAR,
           e.telefono::VARCHAR,
           e.correo::VARCHAR,
           e.moneda::VARCHAR,
           e.codmoneda::VARCHAR,
           e.igv,
           (e.logo IS NOT NULL)
      FROM empresa e
     WHERE e.idempresa = 1;
$body$;


-- ---------------------------------------------------------------------
-- 3) fn_guardar_logo_empresa: guarda o reemplaza el logo (maximo 1 MB).
--    Devuelve: 1 = hecho, 0 = todavia no se guardaron los datos de la empresa.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_guardar_logo_empresa(
    p_logo       bytea,
    p_logotipo   character varying,
    p_fecha      timestamp without time zone,
    p_codusuario character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
BEGIN
    IF p_logo IS NULL OR octet_length(p_logo) = 0 THEN
        RAISE EXCEPTION 'Seleccione una imagen' USING ERRCODE = 'U0010';
    END IF;
    IF octet_length(p_logo) > 1048576 THEN
        RAISE EXCEPTION 'El logo no debe pesar más de 1 MB' USING ERRCODE = 'U0010';
    END IF;
    IF p_logotipo IS NULL OR p_logotipo !~ '^image/' THEN
        RAISE EXCEPTION 'El archivo debe ser una imagen' USING ERRCODE = 'U0010';
    END IF;

    UPDATE empresa
       SET logo = p_logo, logotipo = p_logotipo, fecmod = p_fecha, codusuario = p_codusuario
     WHERE idempresa = 1;

    IF NOT FOUND THEN
        RETURN 0;
    END IF;
    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 4) fn_eliminar_logo_empresa: quita el logo. Devuelve 1 (quitado) o 0 (no tenia).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_eliminar_logo_empresa(
    p_fecha      timestamp without time zone,
    p_codusuario character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
BEGIN
    UPDATE empresa
       SET logo = NULL, logotipo = NULL, fecmod = p_fecha, codusuario = p_codusuario
     WHERE idempresa = 1 AND logo IS NOT NULL;

    IF NOT FOUND THEN
        RETURN 0;
    END IF;
    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 5) sp_empresa_logo: el logo y su tipo (0 o 1 fila).
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_empresa_logo();

CREATE OR REPLACE FUNCTION sp_empresa_logo()
RETURNS TABLE (logo BYTEA, logotipo VARCHAR)
LANGUAGE sql
AS $body$
    SELECT e.logo, e.logotipo::VARCHAR
      FROM empresa e
     WHERE e.idempresa = 1 AND e.logo IS NOT NULL;
$body$;


-- =====================================================================
-- PRUEBAS (ejecutar una por una)
-- =====================================================================
-- SELECT * FROM sp_empresa_obtener();     -- 0 filas la primera vez
--
-- BEGIN;
--   SELECT fn_guardar_empresa('Tienda de Ropa "Mi Juanita"', NULL, '20131312955', 'Ciudad Blanca Parte Alta 2',
--                             NULL, NULL, NULL, NULL, '922804671', 'GMASIAS@GMAIL.COM', 'S/', 'pen', 0.18,
--                             now()::timestamp, '12345678');
--   SELECT * FROM sp_empresa_obtener();     -- razon social en MAYUSCULAS, correo en minusculas, codmoneda PEN
--   SELECT fn_guardar_logo_empresa('\x89504e47'::bytea, 'image/png', now()::timestamp, '12345678');   -- 1
--   SELECT tienelogo FROM sp_empresa_obtener();                                                          -- true
--   SELECT fn_eliminar_logo_empresa(now()::timestamp, '12345678');                                       -- 1
-- ROLLBACK;
-- -- Cada una debe fallar (ejecutar por separado):
-- -- SELECT fn_guardar_empresa('X', NULL, '20131312954', 'D', NULL, NULL, NULL, NULL, NULL, 'a@b.co', 'S/', 'PEN', 0.18, now()::timestamp, 'x');   -- U0010 RUC invalido
-- -- SELECT fn_guardar_empresa('X', NULL, '20131312955', 'D', NULL, NULL, NULL, NULL, NULL, 'a@b.co', 'S/', 'PEN', 18, now()::timestamp, 'x');     -- U0010 IGV fuera de rango
