-- =====================================================================
-- Funciones de clientes (propuesta 2026-10-13) - SOLO BASE DE DATOS
-- Requiere haber ejecutado antes clientes-tabla.sql.
--
-- * El id (idcliente) es interno. El codigo visible se arma a partir de el: CLI0000123.
-- * Registro rapido: basta documento + nombres + apellido paterno (DNI/CE/pasaporte)
--   o documento + razon social (RUC). Lo demas es opcional.
-- * El documento no se edita (corregirlo seria un cliente distinto); se pueden editar
--   nombre y datos de contacto.
-- * El cliente generico "CLIENTES VARIOS" (tipo '0') no se edita ni se deshabilita.
--
-- Codigos de error (ERRCODE) que el backend debera capturar:
--   U0006 = datos invalidos (el mensaje dice cual)
--   U0007 = ya existe un cliente con ese documento
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) fn_ruc_valido: formato + digito verificador (modulo 11) del RUC
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_ruc_valido(p_ruc varchar)
RETURNS boolean
LANGUAGE plpgsql
IMMUTABLE
AS $function$
DECLARE
    v_pesos   INTEGER[] := ARRAY[5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
    v_suma    INTEGER := 0;
    v_resto   INTEGER;
    v_digito  INTEGER;
    i         INTEGER;
BEGIN
    IF p_ruc IS NULL OR p_ruc !~ '^[0-9]{11}$' THEN
        RETURN FALSE;
    END IF;

    -- Prefijos validos: 10 (persona natural con negocio), 15, 16, 17 y 20 (empresas)
    IF substr(p_ruc, 1, 2) NOT IN ('10', '15', '16', '17', '20') THEN
        RETURN FALSE;
    END IF;

    FOR i IN 1..10 LOOP
        v_suma := v_suma + substr(p_ruc, i, 1)::INTEGER * v_pesos[i];
    END LOOP;

    v_resto  := v_suma % 11;
    v_digito := 11 - v_resto;
    IF v_digito = 10 THEN v_digito := 0; END IF;
    IF v_digito = 11 THEN v_digito := 1; END IF;

    RETURN v_digito = substr(p_ruc, 11, 1)::INTEGER;
END;
$function$;


-- ---------------------------------------------------------------------
-- 2) fn_validar_cliente: reglas comunes de registrar y actualizar.
--    Lanza U0006 con un mensaje claro si algo esta mal.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_validar_cliente(
    p_tipodocumento   character,
    p_numerodocumento character varying,
    p_nombres         character varying,
    p_apellidopaterno character varying,
    p_razonsocial     character varying,
    p_ubigeo          character,
    p_email           character varying)
RETURNS void
LANGUAGE plpgsql
AS $function$
BEGIN
    IF p_tipodocumento = '1' AND p_numerodocumento !~ '^[0-9]{8}$' THEN
        RAISE EXCEPTION 'El DNI debe tener 8 dígitos' USING ERRCODE = 'U0006';
    END IF;

    IF p_tipodocumento = '6' AND NOT fn_ruc_valido(p_numerodocumento) THEN
        RAISE EXCEPTION 'El RUC no es válido' USING ERRCODE = 'U0006';
    END IF;

    IF p_tipodocumento IN ('4', '7', 'A') AND p_numerodocumento !~ '^[A-Za-z0-9]{4,15}$' THEN
        RAISE EXCEPTION 'El número de documento no es válido' USING ERRCODE = 'U0006';
    END IF;

    IF p_tipodocumento = '6' THEN
        IF p_razonsocial IS NULL THEN
            RAISE EXCEPTION 'Ingrese la razón social' USING ERRCODE = 'U0006';
        END IF;
    ELSE
        IF p_nombres IS NULL THEN
            RAISE EXCEPTION 'Ingrese los nombres' USING ERRCODE = 'U0006';
        END IF;
        IF p_apellidopaterno IS NULL THEN
            RAISE EXCEPTION 'Ingrese el apellido paterno' USING ERRCODE = 'U0006';
        END IF;
    END IF;

    IF p_ubigeo IS NOT NULL AND p_ubigeo !~ '^[0-9]{6}$' THEN
        RAISE EXCEPTION 'El ubigeo debe tener 6 dígitos' USING ERRCODE = 'U0006';
    END IF;

    IF p_email IS NOT NULL AND p_email !~ '^[^@\s]+@[^@\s]+\.[^@\s]+$' THEN
        RAISE EXCEPTION 'El correo no es válido' USING ERRCODE = 'U0006';
    END IF;
END;
$function$;


-- ---------------------------------------------------------------------
-- 3) fn_insertar_cliente: registro (rapido o completo). Devuelve el idcliente nuevo.
--    Los textos se limpian (espacios) y los nombres/razon social se guardan en MAYUSCULAS,
--    como van en los comprobantes. Un texto vacio se guarda como NULL.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_insertar_cliente(
    p_tipodocumento   character,
    p_numerodocumento character varying,
    p_nombres         character varying,
    p_apellidopaterno character varying,
    p_apellidomaterno character varying,
    p_razonsocial     character varying,
    p_nombrecomercial character varying,
    p_direccion       character varying,
    p_ubigeo          character,
    p_email           character varying,
    p_telefono        character varying,
    p_fecharegistro   timestamp without time zone,
    p_codusuario      character varying)
RETURNS bigint
LANGUAGE plpgsql
AS $function$
DECLARE
    v_numero  VARCHAR(15) := upper(btrim(p_numerodocumento));
    v_nombres VARCHAR(100) := upper(NULLIF(btrim(p_nombres), ''));
    v_apepat  VARCHAR(60)  := upper(NULLIF(btrim(p_apellidopaterno), ''));
    v_apemat  VARCHAR(60)  := upper(NULLIF(btrim(p_apellidomaterno), ''));
    v_razon   VARCHAR(250) := upper(NULLIF(btrim(p_razonsocial), ''));
    v_comerc  VARCHAR(250) := upper(NULLIF(btrim(p_nombrecomercial), ''));
    v_direc   VARCHAR(250) := NULLIF(btrim(p_direccion), '');
    v_ubigeo  CHAR(6)      := NULLIF(btrim(p_ubigeo), '');
    v_email   VARCHAR(100) := lower(NULLIF(btrim(p_email), ''));
    v_telef   VARCHAR(20)  := NULLIF(btrim(p_telefono), '');
    v_id      BIGINT;
BEGIN
    IF p_tipodocumento IS NULL OR p_tipodocumento NOT IN ('1', '4', '6', '7', 'A') THEN
        -- El tipo '0' (sin documento) es solo el cliente generico, que ya existe.
        RAISE EXCEPTION 'El tipo de documento no es válido' USING ERRCODE = 'U0006';
    END IF;
    IF v_numero IS NULL OR v_numero = '' THEN
        RAISE EXCEPTION 'Ingrese el número de documento' USING ERRCODE = 'U0006';
    END IF;

    PERFORM fn_validar_cliente(p_tipodocumento, v_numero, v_nombres, v_apepat, v_razon, v_ubigeo, v_email);

    IF EXISTS (SELECT 1 FROM clientes WHERE tipodocumento = p_tipodocumento AND numerodocumento = v_numero) THEN
        RAISE EXCEPTION 'Ya existe un cliente con el documento %', v_numero USING ERRCODE = 'U0007';
    END IF;

    INSERT INTO clientes
        (tipodocumento, numerodocumento, nombres, apellidopaterno, apellidomaterno,
         razonsocial, nombrecomercial, direccion, ubigeo, email, telefono,
         estado, codusuario, fecharegistro, fechamodificacion)
    VALUES
        (p_tipodocumento, v_numero, v_nombres, v_apepat, v_apemat,
         v_razon, v_comerc, v_direc, v_ubigeo, v_email, v_telef,
         '1', p_codusuario, p_fecharegistro, p_fecharegistro)
    RETURNING idcliente INTO v_id;

    RETURN v_id;
END;
$function$;


-- ---------------------------------------------------------------------
-- 4) fn_actualizar_cliente: edita nombre y datos de contacto (no el documento).
--    Devuelve: 1 = ok, 0 = no existe, -1 = es el cliente generico (no se edita).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_actualizar_cliente(
    p_idcliente         bigint,
    p_nombres           character varying,
    p_apellidopaterno   character varying,
    p_apellidomaterno   character varying,
    p_razonsocial       character varying,
    p_nombrecomercial   character varying,
    p_direccion         character varying,
    p_ubigeo            character,
    p_email             character varying,
    p_telefono          character varying,
    p_fechamodificacion timestamp without time zone,
    p_codusuario        character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
DECLARE
    v_tipo    CHAR(1);
    v_numero  VARCHAR(15);
    v_nombres VARCHAR(100) := upper(NULLIF(btrim(p_nombres), ''));
    v_apepat  VARCHAR(60)  := upper(NULLIF(btrim(p_apellidopaterno), ''));
    v_apemat  VARCHAR(60)  := upper(NULLIF(btrim(p_apellidomaterno), ''));
    v_razon   VARCHAR(250) := upper(NULLIF(btrim(p_razonsocial), ''));
    v_comerc  VARCHAR(250) := upper(NULLIF(btrim(p_nombrecomercial), ''));
    v_ubigeo  CHAR(6)      := NULLIF(btrim(p_ubigeo), '');
    v_email   VARCHAR(100) := lower(NULLIF(btrim(p_email), ''));
BEGIN
    SELECT tipodocumento, numerodocumento INTO v_tipo, v_numero
      FROM clientes WHERE idcliente = p_idcliente FOR UPDATE;

    IF NOT FOUND THEN
        RETURN 0;
    END IF;
    IF v_tipo = '0' THEN
        RETURN -1;
    END IF;

    PERFORM fn_validar_cliente(v_tipo, v_numero, v_nombres, v_apepat, v_razon, v_ubigeo, v_email);

    UPDATE clientes
       SET nombres           = v_nombres,
           apellidopaterno   = v_apepat,
           apellidomaterno   = v_apemat,
           razonsocial       = v_razon,
           nombrecomercial   = v_comerc,
           direccion         = NULLIF(btrim(p_direccion), ''),
           ubigeo            = v_ubigeo,
           email             = v_email,
           telefono          = NULLIF(btrim(p_telefono), ''),
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idcliente = p_idcliente;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 5) fn_cambiar_estado_cliente: habilita ('1') o deshabilita ('0').
--    Devuelve: 1 = hecho, 0 = no existe, -2 = estado invalido, -3 = cliente generico.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_cambiar_estado_cliente(
    p_idcliente         bigint,
    p_estado            character,
    p_fechamodificacion timestamp without time zone,
    p_codusuario        character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
DECLARE
    v_tipo CHAR(1);
BEGIN
    IF p_estado NOT IN ('0', '1') THEN
        RETURN -2;
    END IF;

    SELECT tipodocumento INTO v_tipo FROM clientes WHERE idcliente = p_idcliente;
    IF NOT FOUND THEN
        RETURN 0;
    END IF;
    IF v_tipo = '0' THEN
        RETURN -3;
    END IF;

    UPDATE clientes
       SET estado            = p_estado,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idcliente = p_idcliente
       AND estado <> p_estado;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 6) sp_clientes_lista: para la pagina de mantenimiento.
--    Con p_solo_habilitados = TRUE solo trae los habilitados.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_clientes_lista(BOOLEAN);

CREATE OR REPLACE FUNCTION sp_clientes_lista(p_solo_habilitados BOOLEAN DEFAULT FALSE)
RETURNS TABLE (
    idcliente          BIGINT,
    codigo             VARCHAR,
    tipodocumento      CHAR(1),
    numerodocumento    VARCHAR,
    nombrecompleto     VARCHAR,
    nombres            VARCHAR,
    apellidopaterno    VARCHAR,
    apellidomaterno    VARCHAR,
    razonsocial        VARCHAR,
    nombrecomercial    VARCHAR,
    direccion          VARCHAR,
    ubigeo             CHAR(6),
    email              VARCHAR,
    telefono           VARCHAR,
    estado             CHAR(1)
)
LANGUAGE sql
AS $body$
    SELECT c.idcliente,
           ('CLI' || lpad(c.idcliente::TEXT, 7, '0'))::VARCHAR,
           c.tipodocumento,
           c.numerodocumento::VARCHAR,
           COALESCE(c.razonsocial,
                    btrim(concat_ws(' ', c.apellidopaterno, c.apellidomaterno, c.nombres)))::VARCHAR,
           c.nombres::VARCHAR,
           c.apellidopaterno::VARCHAR,
           c.apellidomaterno::VARCHAR,
           c.razonsocial::VARCHAR,
           c.nombrecomercial::VARCHAR,
           c.direccion::VARCHAR,
           c.ubigeo,
           c.email::VARCHAR,
           c.telefono::VARCHAR,
           c.estado
      FROM clientes c
     WHERE (NOT p_solo_habilitados OR c.estado = '1')
     ORDER BY c.idcliente;
$body$;


-- ---------------------------------------------------------------------
-- 7) sp_buscar_cliente_documento: lo que usa el vendedor en caja.
--    Devuelve 0 o 1 fila (misma forma que sp_clientes_lista).
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_buscar_cliente_documento(CHAR, VARCHAR);

CREATE OR REPLACE FUNCTION sp_buscar_cliente_documento(
    p_tipodocumento   CHAR(1),
    p_numerodocumento VARCHAR)
RETURNS TABLE (
    idcliente          BIGINT,
    codigo             VARCHAR,
    tipodocumento      CHAR(1),
    numerodocumento    VARCHAR,
    nombrecompleto     VARCHAR,
    nombres            VARCHAR,
    apellidopaterno    VARCHAR,
    apellidomaterno    VARCHAR,
    razonsocial        VARCHAR,
    nombrecomercial    VARCHAR,
    direccion          VARCHAR,
    ubigeo             CHAR(6),
    email              VARCHAR,
    telefono           VARCHAR,
    estado             CHAR(1)
)
LANGUAGE sql
AS $body$
    SELECT l.idcliente, l.codigo, l.tipodocumento, l.numerodocumento, l.nombrecompleto,
           l.nombres, l.apellidopaterno, l.apellidomaterno, l.razonsocial, l.nombrecomercial,
           l.direccion, l.ubigeo, l.email, l.telefono, l.estado
      FROM sp_clientes_lista(FALSE) l
     WHERE l.tipodocumento   = p_tipodocumento
       AND l.numerodocumento = upper(btrim(p_numerodocumento));
$body$;


-- =====================================================================
-- PRUEBAS (ejecutar una por una)
-- =====================================================================
-- SELECT fn_ruc_valido('20131312955');   -- true  (RUC de SUNAT)
-- SELECT fn_ruc_valido('20131312954');   -- false (digito verificador incorrecto)
-- SELECT * FROM sp_clientes_lista();     -- solo el cliente generico (CLI0000001)
--
-- BEGIN;
--   SELECT fn_insertar_cliente('1', '12345678', ' juan ', 'araujo', NULL, NULL, NULL, NULL, NULL, NULL, NULL, now()::timestamp, '12345678');   -- id nuevo
--   SELECT * FROM sp_buscar_cliente_documento('1', '12345678');          -- JUAN, nombrecompleto "ARAUJO JUAN"
--   SELECT fn_actualizar_cliente(2, 'JUAN', 'ARAUJO', 'PEREZ', NULL, NULL, 'AV. LIMA 123', '150101', 'JUAN@CORREO.COM', '999111222', now()::timestamp, '12345678');   -- 1
--   SELECT fn_cambiar_estado_cliente(2, '0', now()::timestamp, '12345678');   -- 1
--   SELECT * FROM sp_clientes_lista(TRUE);                                    -- ya no sale
--   SELECT fn_cambiar_estado_cliente(1, '0', now()::timestamp, '12345678');   -- -3 (generico)
-- ROLLBACK;
-- -- Cada una debe fallar (ejecutar por separado):
-- -- SELECT fn_insertar_cliente('1', '123', 'A', 'B', NULL, NULL, NULL, NULL, NULL, NULL, NULL, now()::timestamp, 'x');   -- U0006 DNI 8 digitos
-- -- SELECT fn_insertar_cliente('6', '20131312954', NULL, NULL, NULL, 'X', NULL, NULL, NULL, NULL, NULL, now()::timestamp, 'x');   -- U0006 RUC invalido
-- -- SELECT fn_insertar_cliente('1', '12345678', 'A', 'B', NULL, NULL, NULL, NULL, NULL, NULL, NULL, now()::timestamp, 'x');   -- U0007 (si ya existe)
