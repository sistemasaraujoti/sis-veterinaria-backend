-- =====================================================================
-- Series y correlativo de comprobantes (2026-10-20) - SOLO BASE DE DATOS
-- Requiere haber ejecutado antes comprobantes-tabla.sql.
--
-- * Una fila por serie: F001, B001, N001... con el ULTIMO correlativo emitido.
-- * Formato SUNAT: serie de 4 caracteres, correlativo de hasta 8 digitos.
--     01 factura          -> empieza con F  (F001)
--     03 boleta           -> empieza con B  (B001)
--     07 / 08 notas       -> F o B segun el documento que modifican (FC01, BC01, FD01, BD01)
--     00 nota de venta    -> la que indique comprobantes.prefijoserie (N001); no va a SUNAT
-- * El correlativo se pide con fn_siguiente_correlativo DENTRO de la misma transaccion que
--   guarda la venta: la fila queda bloqueada hasta el commit, asi dos cajeros no obtienen el
--   mismo numero y, si la venta falla (rollback), el numero no se pierde (sin saltos).
-- * Un solo local: la serie no lleva codlocal.
-- * Por ahora no hay pantalla: las series se administran desde la base con estas funciones.
--
-- Codigo de error (ERRCODE) que el backend debera capturar:
--   U0013 = serie invalida, inexistente/deshabilitada, repetida o correlativo agotado
--           (el mensaje dice cual)
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) Tabla
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS public.comprobante_serie
(
    codigo            char(2)     NOT NULL,
    serie             char(4)     NOT NULL,
    correlativo       integer     NOT NULL DEFAULT 0,
    estado            char(1)     NOT NULL DEFAULT '1',
    codusuario        varchar(20),
    fecharegistro     timestamp   DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion timestamp   DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_comprobante_serie PRIMARY KEY (codigo, serie),
    CONSTRAINT fk_comprobante_serie_tipo FOREIGN KEY (codigo) REFERENCES public.comprobantes (codigo),
    CONSTRAINT ck_comprobante_serie_estado CHECK (estado IN ('0', '1')),
    CONSTRAINT ck_comprobante_serie_formato CHECK (serie ~ '^[A-Z0-9]{4}$'),
    CONSTRAINT ck_comprobante_serie_correlativo CHECK (correlativo BETWEEN 0 AND 99999999)
);

-- Una misma serie no puede usarse en dos tipos de comprobante
CREATE UNIQUE INDEX IF NOT EXISTS ux_comprobante_serie_serie
    ON public.comprobante_serie (serie);


-- ---------------------------------------------------------------------
-- 2) fn_validar_serie: la serie debe ser coherente con el tipo de comprobante.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_validar_serie(
    p_codigo character varying,
    p_serie  character varying)
RETURNS void
LANGUAGE plpgsql
AS $function$
DECLARE
    v_prefijo VARCHAR(1);
    v_essunat BOOLEAN;
BEGIN
    SELECT c.prefijoserie, c.essunat
      INTO v_prefijo, v_essunat
      FROM comprobantes c
     WHERE c.codigo = p_codigo;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'No existe el comprobante %', p_codigo USING ERRCODE = 'U0013';
    END IF;

    IF p_serie IS NULL OR p_serie !~ '^[A-Z0-9]{4}$' THEN
        RAISE EXCEPTION 'La serie debe tener 4 caracteres (letras mayúsculas o números)' USING ERRCODE = 'U0013';
    END IF;

    IF v_prefijo IS NOT NULL THEN
        -- factura F, boleta B, nota de venta N...
        IF left(p_serie, 1) <> v_prefijo THEN
            RAISE EXCEPTION 'La serie de este comprobante debe empezar con %', v_prefijo USING ERRCODE = 'U0013';
        END IF;
    ELSIF v_essunat THEN
        -- notas de credito / debito: F o B segun el documento que modifican
        IF left(p_serie, 1) NOT IN ('F', 'B') THEN
            RAISE EXCEPTION 'La serie de este comprobante debe empezar con F o B' USING ERRCODE = 'U0013';
        END IF;
    END IF;
END;
$function$;


-- ---------------------------------------------------------------------
-- 3) fn_insertar_serie: crea una serie. p_correlativo_inicial = ultimo numero ya usado
--    (0 si es nueva; otro valor si se continua una numeracion anterior).
--    Devuelve la serie registrada.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_insertar_serie(
    p_codigo               character varying,
    p_serie                character varying,
    p_correlativo_inicial  integer,
    p_fecharegistro        timestamp without time zone,
    p_codusuario           character varying)
RETURNS character
LANGUAGE plpgsql
AS $function$
DECLARE
    v_serie VARCHAR(4) := upper(NULLIF(btrim(p_serie), ''));
    v_inicial INTEGER  := COALESCE(p_correlativo_inicial, 0);
BEGIN
    PERFORM fn_validar_serie(p_codigo, v_serie);

    IF v_inicial < 0 OR v_inicial > 99999999 THEN
        RAISE EXCEPTION 'El correlativo debe estar entre 0 y 99999999' USING ERRCODE = 'U0013';
    END IF;

    IF EXISTS (SELECT 1 FROM comprobante_serie WHERE serie = v_serie) THEN
        RAISE EXCEPTION 'Ya existe la serie %', v_serie USING ERRCODE = 'U0013';
    END IF;

    INSERT INTO comprobante_serie
        (codigo, serie, correlativo, estado, codusuario, fecharegistro, fechamodificacion)
    VALUES
        (p_codigo, v_serie, v_inicial, '1', p_codusuario, p_fecharegistro, p_fecharegistro);

    RETURN v_serie;
END;
$function$;


-- ---------------------------------------------------------------------
-- 4) fn_siguiente_correlativo: reserva y devuelve el siguiente numero de la serie.
--    LLAMAR DENTRO DE LA TRANSACCION DE LA VENTA (el UPDATE bloquea la fila hasta el commit).
--    Falla (U0013) si la serie no existe, no corresponde al tipo, esta deshabilitada
--    o llego a 99999999.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_siguiente_correlativo(
    p_codigo character varying,
    p_serie  character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
DECLARE
    v_numero INTEGER;
BEGIN
    UPDATE comprobante_serie
       SET correlativo = correlativo + 1
     WHERE codigo = p_codigo
       AND serie  = p_serie
       AND estado = '1'
       AND correlativo < 99999999
    RETURNING correlativo INTO v_numero;

    IF v_numero IS NULL THEN
        IF EXISTS (SELECT 1 FROM comprobante_serie
                    WHERE codigo = p_codigo AND serie = p_serie AND estado = '1') THEN
            RAISE EXCEPTION 'La serie % llegó al correlativo máximo (99999999)', p_serie USING ERRCODE = 'U0013';
        END IF;
        RAISE EXCEPTION 'La serie % no existe o está deshabilitada', p_serie USING ERRCODE = 'U0013';
    END IF;

    RETURN v_numero;
END;
$function$;


-- ---------------------------------------------------------------------
-- 5) fn_cambiar_estado_serie: habilita ('1') o deshabilita ('0').
--    Devuelve: 1 = hecho, 0 = no existe, -2 = estado invalido.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_cambiar_estado_serie(
    p_codigo            character varying,
    p_serie             character varying,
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

    IF NOT EXISTS (SELECT 1 FROM comprobante_serie WHERE codigo = p_codigo AND serie = p_serie) THEN
        RETURN 0;
    END IF;

    UPDATE comprobante_serie
       SET estado            = p_estado,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE codigo = p_codigo
       AND serie  = p_serie
       AND estado <> p_estado;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 6) sp_comprobante_serie_lista: series de un tipo (o de todos si p_codigo es NULL).
--    out_siguiente = el numero que se emitira a continuacion.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_comprobante_serie_lista(VARCHAR, BOOLEAN);

CREATE OR REPLACE FUNCTION sp_comprobante_serie_lista(
    p_codigo           VARCHAR DEFAULT NULL,
    p_solo_habilitadas BOOLEAN DEFAULT FALSE)
RETURNS TABLE (
    codigo        VARCHAR,
    descripcion   VARCHAR,
    serie         VARCHAR,
    correlativo   INTEGER,
    siguiente     INTEGER,
    estado        CHAR(1)
)
LANGUAGE sql
AS $body$
    SELECT s.codigo::VARCHAR,
           c.descripcion::VARCHAR,
           s.serie::VARCHAR,
           s.correlativo,
           s.correlativo + 1,
           s.estado
      FROM comprobante_serie s
      JOIN comprobantes c ON c.codigo = s.codigo
     WHERE (p_codigo IS NULL OR s.codigo = p_codigo)
       AND (NOT p_solo_habilitadas OR s.estado = '1')
     ORDER BY s.codigo, s.serie;
$body$;


-- ---------------------------------------------------------------------
-- 6b) fn_actualizar_serie: cambia la serie (nombre) y/o el ultimo correlativo usado.
--     El tipo de comprobante (codigo) no se cambia. El "siguiente" se recalcula solo
--     (sp_comprobante_serie_lista lo calcula como correlativo + 1).
--     Devuelve: 1 = ok, 0 = no existe la serie.
--     Errores U0013: serie invalida o repetida, correlativo fuera de 0..99999999.
--
--     PENDIENTE (cuando exista la tabla de ventas / comprobantes emitidos): esta funcion
--     debe BLOQUEAR (U0013) estos dos casos, porque SUNAT ya tendria esos numeros:
--       a) bajar el correlativo por debajo del mayor numero ya emitido en la serie;
--       b) renombrar una serie que ya tenga comprobantes emitidos.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_actualizar_serie(
    p_codigo            character varying,
    p_serie_actual      character varying,
    p_serie_nueva       character varying,
    p_correlativo       integer,
    p_fechamodificacion timestamp without time zone,
    p_codusuario        character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
DECLARE
    v_nueva VARCHAR(4) := upper(NULLIF(btrim(p_serie_nueva), ''));
    v_corr  INTEGER    := COALESCE(p_correlativo, -1);
BEGIN
    -- Bloquea la fila: si alguien emite justo ahora, espera a que termine
    PERFORM 1 FROM comprobante_serie
     WHERE codigo = p_codigo AND serie = p_serie_actual
       FOR UPDATE;
    IF NOT FOUND THEN
        RETURN 0;
    END IF;

    PERFORM fn_validar_serie(p_codigo, v_nueva);

    IF v_corr < 0 OR v_corr > 99999999 THEN
        RAISE EXCEPTION 'El correlativo debe estar entre 0 y 99999999' USING ERRCODE = 'U0013';
    END IF;

    IF v_nueva <> p_serie_actual
       AND EXISTS (SELECT 1 FROM comprobante_serie WHERE serie = v_nueva) THEN
        RAISE EXCEPTION 'Ya existe la serie %', v_nueva USING ERRCODE = 'U0013';
    END IF;

    UPDATE comprobante_serie
       SET serie             = v_nueva,
           correlativo       = v_corr,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE codigo = p_codigo
       AND serie  = p_serie_actual;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 7) Series iniciales (solo si la tabla esta vacia).
--    Las notas de credito/debito llevan F o B segun el documento que modifican.
-- ---------------------------------------------------------------------
INSERT INTO public.comprobante_serie (codigo, serie)
SELECT v.codigo, v.serie
  FROM (VALUES
        ('00', 'N001'),
        ('01', 'F001'),
        ('03', 'B001'),
        ('07', 'FC01'),
        ('07', 'BC01'),
        ('08', 'FD01'),
        ('08', 'BD01')
       ) AS v(codigo, serie)
 WHERE NOT EXISTS (SELECT 1 FROM public.comprobante_serie);


-- =====================================================================
-- PRUEBAS (ejecutar una por una)
-- =====================================================================
-- SELECT * FROM sp_comprobante_serie_lista();              -- 7 series, correlativo 0, siguiente 1
-- SELECT * FROM sp_comprobante_serie_lista('01', TRUE);    -- solo F001
--
-- BEGIN;
--   SELECT fn_siguiente_correlativo('01', 'F001');          -- 1
--   SELECT fn_siguiente_correlativo('01', 'F001');          -- 2
--   SELECT fn_insertar_serie('01', 'f002', 0, now()::timestamp, '12345678');   -- 'F002'
--   SELECT fn_cambiar_estado_serie('01', 'F002', '0', now()::timestamp, '12345678');   -- 1
-- ROLLBACK;                                                 -- F001 vuelve a 0 (sin saltos)
--
-- -- Cada una debe fallar (ejecutar por separado):
-- -- SELECT fn_insertar_serie('01', 'B002', 0, now()::timestamp, 'x');   -- U0013 factura debe empezar con F
-- -- SELECT fn_insertar_serie('03', 'F002', 0, now()::timestamp, 'x');   -- U0013 boleta debe empezar con B
-- -- SELECT fn_insertar_serie('07', 'X001', 0, now()::timestamp, 'x');   -- U0013 nota debe empezar con F o B
-- -- SELECT fn_insertar_serie('01', 'F01',  0, now()::timestamp, 'x');   -- U0013 4 caracteres
-- -- SELECT fn_insertar_serie('01', 'F001', 0, now()::timestamp, 'x');   -- U0013 serie repetida
-- -- SELECT fn_siguiente_correlativo('01', 'B001');                       -- U0013 no corresponde al tipo
--
-- BEGIN;
--   SELECT fn_actualizar_serie('01', 'F001', 'F001', 150, now()::timestamp, '12345678');   -- 1 (siguiente = 151)
--   SELECT * FROM sp_comprobante_serie_lista('01');
--   SELECT fn_actualizar_serie('01', 'F001', 'F009', 150, now()::timestamp, '12345678');   -- 1 (renombra)
--   SELECT fn_actualizar_serie('01', 'XXXX', 'F001', 0, now()::timestamp, '12345678');     -- 0 (no existe)
-- ROLLBACK;
-- -- Cada una debe fallar (ejecutar por separado):
-- -- SELECT fn_actualizar_serie('01', 'F001', 'B009', 0, now()::timestamp, 'x');            -- U0013 factura debe empezar con F
-- -- SELECT fn_actualizar_serie('01', 'F001', 'B001', 0, now()::timestamp, 'x');            -- U0013 (prefijo / repetida)
-- -- SELECT fn_actualizar_serie('01', 'F001', 'F001', 100000000, now()::timestamp, 'x');    -- U0013 correlativo fuera de rango
