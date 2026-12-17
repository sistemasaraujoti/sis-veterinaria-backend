-- =====================================================================
-- Mantenimiento de Comprobantes (2026-10-20) - SOLO BASE DE DATOS
--
-- Catalogo de TIPOS de comprobante (no las series ni el correlativo: eso se hara
-- con ventas, en una tabla aparte comprobante_serie).
--
-- * codigo char(2): catalogo 01 de SUNAT (01 factura, 03 boleta, 07 nota de credito,
--   08 nota de debito). '00' = nota de venta interna (no va a SUNAT).
-- * Un solo local: no hay codlocal.
-- * El IGV NO va aqui (esta en empresa y, para SUNAT, se define por item).
-- * La "eliminacion" es logica (estado '1' habilitado / '0' deshabilitado). Cuando existan
--   ventas habra que bloquear la baja de un tipo que ya tenga comprobantes emitidos.
-- * El codigo no se edita una vez creado.
--
-- Codigos de error (ERRCODE) que el backend debera capturar:
--   U0011 = datos invalidos (el mensaje dice cual)
--   U0012 = ya existe un comprobante con ese codigo
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) Tabla
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS public.comprobantes
(
    codigo            char(2)      NOT NULL,
    descripcion       varchar(50)  NOT NULL,
    prefijoserie      char(1),
    essunat           boolean      NOT NULL DEFAULT TRUE,
    requiereruc       boolean      NOT NULL DEFAULT FALSE,
    estado            char(1)      NOT NULL DEFAULT '1',
    codusuario        varchar(20),
    fecharegistro     timestamp    DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion timestamp    DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_comprobantes PRIMARY KEY (codigo),
    CONSTRAINT ck_comprobantes_estado CHECK (estado IN ('0', '1')),
    CONSTRAINT ck_comprobantes_prefijo CHECK (prefijoserie IS NULL OR prefijoserie ~ '^[A-Z]$')
);

-- No se repite la descripcion (sin mayusculas ni espacios)
CREATE UNIQUE INDEX IF NOT EXISTS ux_comprobantes_descripcion
    ON public.comprobantes (upper(btrim(descripcion)));


-- ---------------------------------------------------------------------
-- 2) Datos iniciales (solo si la tabla esta vacia)
-- ---------------------------------------------------------------------
INSERT INTO public.comprobantes (codigo, descripcion, prefijoserie, essunat, requiereruc)
SELECT v.codigo, v.descripcion, v.prefijoserie, v.essunat, v.requiereruc
  FROM (VALUES
        ('00', 'NOTA DE VENTA',    'N',  FALSE, FALSE),
        ('01', 'FACTURA',          'F',  TRUE,  TRUE),
        ('03', 'BOLETA DE VENTA',  'B',  TRUE,  FALSE),
        ('07', 'NOTA DE CREDITO',  NULL, TRUE,  FALSE),
        ('08', 'NOTA DE DEBITO',   NULL, TRUE,  FALSE)
       ) AS v(codigo, descripcion, prefijoserie, essunat, requiereruc)
 WHERE NOT EXISTS (SELECT 1 FROM public.comprobantes);


-- ---------------------------------------------------------------------
-- 3) fn_validar_comprobante: reglas comunes de registrar y actualizar.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_validar_comprobante(
    p_codigo       character varying,
    p_descripcion  character varying,
    p_prefijoserie character varying)
RETURNS void
LANGUAGE plpgsql
AS $function$
BEGIN
    IF p_codigo IS NULL OR p_codigo !~ '^[0-9A-Z]{2}$' THEN
        RAISE EXCEPTION 'El código debe tener 2 caracteres (números o letras)' USING ERRCODE = 'U0011';
    END IF;

    IF p_descripcion IS NULL THEN
        RAISE EXCEPTION 'Ingrese la descripción' USING ERRCODE = 'U0011';
    END IF;
    IF length(p_descripcion) > 50 THEN
        RAISE EXCEPTION 'La descripción admite hasta 50 caracteres' USING ERRCODE = 'U0011';
    END IF;

    IF p_prefijoserie IS NOT NULL AND p_prefijoserie !~ '^[A-Z]$' THEN
        RAISE EXCEPTION 'El prefijo de serie debe ser una letra' USING ERRCODE = 'U0011';
    END IF;
END;
$function$;


-- ---------------------------------------------------------------------
-- 4) fn_insertar_comprobante: devuelve el codigo registrado.
--    Descripcion y codigo se guardan en MAYUSCULAS; texto vacio = NULL (prefijo).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_insertar_comprobante(
    p_codigo         character varying,
    p_descripcion    character varying,
    p_prefijoserie   character varying,
    p_essunat        boolean,
    p_requiereruc    boolean,
    p_fecharegistro  timestamp without time zone,
    p_codusuario     character varying)
RETURNS character
LANGUAGE plpgsql
AS $function$
DECLARE
    v_codigo  VARCHAR(2)  := upper(NULLIF(btrim(p_codigo), ''));
    v_desc    VARCHAR(50) := upper(NULLIF(btrim(p_descripcion), ''));
    v_prefijo VARCHAR(1)  := upper(NULLIF(btrim(p_prefijoserie), ''));
BEGIN
    PERFORM fn_validar_comprobante(v_codigo, v_desc, v_prefijo);

    IF EXISTS (SELECT 1 FROM comprobantes WHERE codigo = v_codigo) THEN
        RAISE EXCEPTION 'Ya existe un comprobante con el código %', v_codigo USING ERRCODE = 'U0012';
    END IF;
    IF EXISTS (SELECT 1 FROM comprobantes WHERE upper(btrim(descripcion)) = v_desc) THEN
        RAISE EXCEPTION 'Ya existe un comprobante con esa descripción' USING ERRCODE = 'U0012';
    END IF;

    INSERT INTO comprobantes
        (codigo, descripcion, prefijoserie, essunat, requiereruc, estado, codusuario, fecharegistro, fechamodificacion)
    VALUES
        (v_codigo, v_desc, v_prefijo, COALESCE(p_essunat, TRUE), COALESCE(p_requiereruc, FALSE), '1',
         p_codusuario, p_fecharegistro, p_fecharegistro);

    RETURN v_codigo;
END;
$function$;


-- ---------------------------------------------------------------------
-- 5) fn_actualizar_comprobante: edita descripcion, prefijo y marcas (no el codigo).
--    Devuelve: 1 = ok, 0 = no existe.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_actualizar_comprobante(
    p_codigo          character varying,
    p_descripcion     character varying,
    p_prefijoserie    character varying,
    p_essunat         boolean,
    p_requiereruc     boolean,
    p_fechamodificacion timestamp without time zone,
    p_codusuario      character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
DECLARE
    v_desc    VARCHAR(50) := upper(NULLIF(btrim(p_descripcion), ''));
    v_prefijo VARCHAR(1)  := upper(NULLIF(btrim(p_prefijoserie), ''));
BEGIN
    IF NOT EXISTS (SELECT 1 FROM comprobantes WHERE codigo = p_codigo) THEN
        RETURN 0;
    END IF;

    PERFORM fn_validar_comprobante(p_codigo, v_desc, v_prefijo);

    IF EXISTS (SELECT 1 FROM comprobantes
                WHERE upper(btrim(descripcion)) = v_desc AND codigo <> p_codigo) THEN
        RAISE EXCEPTION 'Ya existe un comprobante con esa descripción' USING ERRCODE = 'U0012';
    END IF;

    UPDATE comprobantes
       SET descripcion       = v_desc,
           prefijoserie      = v_prefijo,
           essunat           = COALESCE(p_essunat, TRUE),
           requiereruc       = COALESCE(p_requiereruc, FALSE),
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE codigo = p_codigo;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 6) fn_cambiar_estado_comprobante: habilita ('1') o deshabilita ('0').
--    Devuelve: 1 = hecho, 0 = no existe, -2 = estado invalido.
--    (Cuando existan ventas: devolver -1 si el tipo ya tiene comprobantes emitidos.)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_cambiar_estado_comprobante(
    p_codigo            character varying,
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

    IF NOT EXISTS (SELECT 1 FROM comprobantes WHERE codigo = p_codigo) THEN
        RETURN 0;
    END IF;

    UPDATE comprobantes
       SET estado            = p_estado,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE codigo = p_codigo
       AND estado <> p_estado;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 7) sp_comprobantes_lista: pagina de mantenimiento y (con TRUE) combos de ventas.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_comprobantes_lista(BOOLEAN);

CREATE OR REPLACE FUNCTION sp_comprobantes_lista(p_solo_habilitados BOOLEAN DEFAULT FALSE)
RETURNS TABLE (
    codigo        VARCHAR,
    descripcion   VARCHAR,
    prefijoserie  VARCHAR,
    essunat       BOOLEAN,
    requiereruc   BOOLEAN,
    estado        CHAR(1)
)
LANGUAGE sql
AS $body$
    SELECT c.codigo::VARCHAR,
           c.descripcion::VARCHAR,
           c.prefijoserie::VARCHAR,
           c.essunat,
           c.requiereruc,
           c.estado
      FROM comprobantes c
     WHERE (NOT p_solo_habilitados OR c.estado = '1')
     ORDER BY c.codigo;
$body$;


-- ---------------------------------------------------------------------
-- 8) Menu: E03 "Comprobantes" ya existe (/app/configuracion/comprobantes); no hay que tocarlo.
-- ---------------------------------------------------------------------


-- =====================================================================
-- PRUEBAS (ejecutar una por una)
-- =====================================================================
-- SELECT * FROM sp_comprobantes_lista();
--
-- BEGIN;
--   SELECT fn_insertar_comprobante('09', ' guia de remision ', 'T', TRUE, FALSE, now()::timestamp, '12345678');   -- '09'
--   SELECT fn_actualizar_comprobante('09', 'GUIA DE REMISION REMITENTE', 'T', TRUE, FALSE, now()::timestamp, '12345678');   -- 1
--   SELECT fn_cambiar_estado_comprobante('09', '0', now()::timestamp, '12345678');   -- 1
--   SELECT * FROM sp_comprobantes_lista(TRUE);                                        -- ya no sale
-- ROLLBACK;
-- -- Cada una debe fallar (ejecutar por separado):
-- -- SELECT fn_insertar_comprobante('1', 'X', NULL, TRUE, FALSE, now()::timestamp, 'x');            -- U0011 codigo
-- -- SELECT fn_insertar_comprobante('01', 'OTRA', NULL, TRUE, FALSE, now()::timestamp, 'x');        -- U0012 codigo repetido
-- -- SELECT fn_insertar_comprobante('99', 'factura', NULL, TRUE, FALSE, now()::timestamp, 'x');     -- U0012 descripcion repetida
