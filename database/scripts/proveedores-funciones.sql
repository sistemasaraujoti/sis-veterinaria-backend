-- =====================================================================
-- Funciones de proveedores (2026-10-19) - SOLO BASE DE DATOS
-- Requiere haber ejecutado antes proveedores-tabla.sql y clientes-funciones.sql
-- (usa fn_ruc_valido).
--
-- * El codigo (codproveedor) se genera solo: PRV0000001...
-- * Obligatorios: RUC (valido) y razon social. Lo demas es opcional.
-- * El RUC no se edita (corregirlo seria otro proveedor); se editan razon social y contacto.
-- * El proveedor generico (RUC 00000000000) no se edita ni se deshabilita.
--
-- Codigos de error (ERRCODE) que el backend debera capturar:
--   U0008 = datos invalidos (el mensaje dice cual)
--   U0009 = ya existe un proveedor con ese RUC
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) fn_validar_proveedor: reglas comunes de registrar y actualizar.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_validar_proveedor(
    p_ruc         character varying,
    p_razonsocial character varying,
    p_direccion   character varying,
    p_telefono    character varying,
    p_correo      character varying)
RETURNS void
LANGUAGE plpgsql
AS $function$
BEGIN
    IF p_ruc IS NULL OR NOT fn_ruc_valido(p_ruc) THEN
        RAISE EXCEPTION 'El RUC no es válido' USING ERRCODE = 'U0008';
    END IF;

    IF p_razonsocial IS NULL THEN
        RAISE EXCEPTION 'Ingrese la razón social' USING ERRCODE = 'U0008';
    END IF;
    IF length(p_razonsocial) > 100 THEN
        RAISE EXCEPTION 'La razón social admite hasta 100 caracteres' USING ERRCODE = 'U0008';
    END IF;

    IF p_direccion IS NOT NULL AND length(p_direccion) > 100 THEN
        RAISE EXCEPTION 'La dirección admite hasta 100 caracteres' USING ERRCODE = 'U0008';
    END IF;

    IF p_telefono IS NOT NULL AND length(p_telefono) > 10 THEN
        RAISE EXCEPTION 'El teléfono admite hasta 10 caracteres' USING ERRCODE = 'U0008';
    END IF;

    IF p_correo IS NOT NULL AND (length(p_correo) > 50 OR p_correo !~ '^[^@\s]+@[^@\s]+\.[^@\s]+$') THEN
        RAISE EXCEPTION 'El correo no es válido' USING ERRCODE = 'U0008';
    END IF;
END;
$function$;


-- ---------------------------------------------------------------------
-- 2) fn_insertar_proveedor: devuelve el codproveedor nuevo (PRV0000002...).
--    La razon social se guarda en MAYUSCULAS y el correo en minusculas;
--    un texto vacio se guarda como NULL.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_insertar_proveedor(
    p_ruc         character varying,
    p_razonsocial character varying,
    p_direccion   character varying,
    p_telefono    character varying,
    p_correo      character varying,
    p_fecreg      timestamp without time zone,
    p_codusuario  character varying)
RETURNS character varying
LANGUAGE plpgsql
AS $function$
DECLARE
    v_ruc    VARCHAR(11)  := btrim(p_ruc);
    v_razon  VARCHAR(100) := upper(NULLIF(btrim(p_razonsocial), ''));
    v_direc  VARCHAR(100) := NULLIF(btrim(p_direccion), '');
    v_telef  VARCHAR(10)  := NULLIF(btrim(p_telefono), '');
    v_correo VARCHAR(50)  := lower(NULLIF(btrim(p_correo), ''));
    v_cod    VARCHAR(11);
BEGIN
    IF v_ruc IS NULL OR v_ruc = '' THEN
        RAISE EXCEPTION 'Ingrese el RUC' USING ERRCODE = 'U0008';
    END IF;

    PERFORM fn_validar_proveedor(v_ruc, v_razon, v_direc, v_telef, v_correo);

    IF EXISTS (SELECT 1 FROM proveedores WHERE ruc = v_ruc) THEN
        RAISE EXCEPTION 'Ya existe un proveedor con el RUC %', v_ruc USING ERRCODE = 'U0009';
    END IF;

    INSERT INTO proveedores
        (razonsocial, direccion, ruc, telefono, correo, estado, codusuario, fecreg, fecmod)
    VALUES
        (v_razon, v_direc, v_ruc, v_telef, v_correo, '1', p_codusuario, p_fecreg, p_fecreg)
    RETURNING codproveedor INTO v_cod;

    RETURN v_cod;
END;
$function$;


-- ---------------------------------------------------------------------
-- 3) fn_actualizar_proveedor: edita razon social y contacto (no el RUC).
--    Devuelve: 1 = ok, 0 = no existe, -1 = es el proveedor generico (no se edita).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_actualizar_proveedor(
    p_codproveedor character varying,
    p_razonsocial  character varying,
    p_direccion    character varying,
    p_telefono     character varying,
    p_correo       character varying,
    p_fecmod       timestamp without time zone,
    p_codusuario   character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
DECLARE
    v_ruc    VARCHAR(11);
    v_razon  VARCHAR(100) := upper(NULLIF(btrim(p_razonsocial), ''));
    v_direc  VARCHAR(100) := NULLIF(btrim(p_direccion), '');
    v_telef  VARCHAR(10)  := NULLIF(btrim(p_telefono), '');
    v_correo VARCHAR(50)  := lower(NULLIF(btrim(p_correo), ''));
BEGIN
    SELECT ruc INTO v_ruc FROM proveedores WHERE codproveedor = p_codproveedor FOR UPDATE;

    IF NOT FOUND THEN
        RETURN 0;
    END IF;
    IF v_ruc = '00000000000' THEN
        RETURN -1;
    END IF;

    PERFORM fn_validar_proveedor(v_ruc, v_razon, v_direc, v_telef, v_correo);

    UPDATE proveedores
       SET razonsocial = v_razon,
           direccion   = v_direc,
           telefono    = v_telef,
           correo      = v_correo,
           fecmod      = p_fecmod,
           codusuario  = p_codusuario
     WHERE codproveedor = p_codproveedor;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 4) fn_cambiar_estado_proveedor: habilita ('1') o deshabilita ('0').
--    Devuelve: 1 = hecho, 0 = no existe, -2 = estado invalido, -3 = proveedor generico.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_cambiar_estado_proveedor(
    p_codproveedor character varying,
    p_estado       character,
    p_fecmod       timestamp without time zone,
    p_codusuario   character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
DECLARE
    v_ruc VARCHAR(11);
BEGIN
    IF p_estado NOT IN ('0', '1') THEN
        RETURN -2;
    END IF;

    SELECT ruc INTO v_ruc FROM proveedores WHERE codproveedor = p_codproveedor;
    IF NOT FOUND THEN
        RETURN 0;
    END IF;
    IF v_ruc = '00000000000' THEN
        RETURN -3;
    END IF;

    UPDATE proveedores
       SET estado     = p_estado,
           fecmod     = p_fecmod,
           codusuario = p_codusuario
     WHERE codproveedor = p_codproveedor
       AND estado <> p_estado;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 5) sp_proveedores_lista: para la pagina de mantenimiento y para combos.
--    Con p_solo_habilitados = TRUE solo trae los habilitados.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_proveedores_lista(BOOLEAN);

CREATE OR REPLACE FUNCTION sp_proveedores_lista(p_solo_habilitados BOOLEAN DEFAULT FALSE)
RETURNS TABLE (
    codproveedor VARCHAR,
    ruc          VARCHAR,
    razonsocial  VARCHAR,
    direccion    VARCHAR,
    telefono     VARCHAR,
    correo       VARCHAR,
    estado       CHAR(1)
)
LANGUAGE sql
AS $body$
    SELECT p.codproveedor::VARCHAR,
           p.ruc::VARCHAR,
           p.razonsocial::VARCHAR,
           p.direccion::VARCHAR,
           p.telefono::VARCHAR,
           p.correo::VARCHAR,
           p.estado
      FROM proveedores p
     WHERE (NOT p_solo_habilitados OR p.estado = '1')
     ORDER BY p.codproveedor;
$body$;


-- ---------------------------------------------------------------------
-- 6) sp_buscar_proveedor_ruc: busqueda por RUC (compras). Devuelve 0 o 1 fila.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_buscar_proveedor_ruc(VARCHAR);

CREATE OR REPLACE FUNCTION sp_buscar_proveedor_ruc(p_ruc VARCHAR)
RETURNS TABLE (
    codproveedor VARCHAR,
    ruc          VARCHAR,
    razonsocial  VARCHAR,
    direccion    VARCHAR,
    telefono     VARCHAR,
    correo       VARCHAR,
    estado       CHAR(1)
)
LANGUAGE sql
AS $body$
    SELECT l.codproveedor, l.ruc, l.razonsocial, l.direccion, l.telefono, l.correo, l.estado
      FROM sp_proveedores_lista(FALSE) l
     WHERE l.ruc = btrim(p_ruc);
$body$;


-- =====================================================================
-- PRUEBAS (ejecutar una por una)
-- =====================================================================
-- SELECT * FROM sp_proveedores_lista();     -- solo PRV0000001 PROVEEDORES VARIOS
--
-- BEGIN;
--   SELECT fn_insertar_proveedor('20131312955', ' sunat ', 'AV. GARCILASO 1', '012345678', 'INFO@SUNAT.GOB.PE', now()::timestamp, '12345678');   -- PRV0000002
--   SELECT * FROM sp_buscar_proveedor_ruc('20131312955');
--   SELECT fn_actualizar_proveedor('PRV0000002', 'SUNAT SA', NULL, '999111222', NULL, now()::timestamp, '12345678');   -- 1
--   SELECT fn_cambiar_estado_proveedor('PRV0000002', '0', now()::timestamp, '12345678');   -- 1
--   SELECT * FROM sp_proveedores_lista(TRUE);                                              -- ya no sale
--   SELECT fn_cambiar_estado_proveedor('PRV0000001', '0', now()::timestamp, '12345678');   -- -3 (generico)
-- ROLLBACK;
-- -- Cada una debe fallar (ejecutar por separado):
-- -- SELECT fn_insertar_proveedor('20131312954', 'X', NULL, NULL, NULL, now()::timestamp, 'x');   -- U0008 RUC invalido
-- -- SELECT fn_insertar_proveedor('20131312955', NULL, NULL, NULL, NULL, now()::timestamp, 'x');  -- U0008 falta razon social
-- -- SELECT fn_insertar_proveedor('20131312955', 'X', NULL, NULL, NULL, now()::timestamp, 'x');   -- U0009 (si ya existe)
-- -- Nota: la secuencia avanza aunque se haga ROLLBACK (los codigos pueden saltar, es normal).
