-- =====================================================================
-- Fase 3.5 (2026-10-27) - SOLO BASE DE DATOS
-- Requiere: empresa-tabla.sql, sunat-fase0.sql y ventas-tablas.sql ya ejecutados. Es repetible.
--
-- 1) Limite de fecha de emision: una boleta o factura no puede tener fecha futura ni anterior a
--    7 dias respecto del dia de registro. SUNAT admite informar la boleta hasta el septimo dia calendario
--    contado desde el dia siguiente a la emision (guia del Resumen Diario v2); pasado ese plazo ya no
--    se podria informar a tiempo. La nota de venta (00) no va a SUNAT y no tiene limite.
--    Se valida con un trigger para no tocar fn_registrar_venta. Cuando haya roles por usuario, quien tenga
--    permiso podra saltarse el limite (se cambiara aqui el trigger o la funcion).
--    Codigo de error: U0014 (el backend lo muestra como mensaje de venta invalida).
--
-- 2) Regimen de la empresa editable desde la pantalla: fn_guardar_empresa y sp_empresa_obtener
--    ahora reciben/devuelven empresa.regimen ('R' Nuevo RUS, 'E' RER, 'M' RMT, 'G' General).
--    Si no se envia regimen, se conserva el que ya tenia (o 'R' en la primera vez).
-- =====================================================================

-- ---------------------------------------------------------------------
-- 1) Limite de fecha de emision
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION tg_venta_fecha_emision()
RETURNS trigger
LANGUAGE plpgsql
AS $function$
DECLARE
    c_dias_plazo CONSTANT INTEGER := 7;   -- plazo SUNAT para informar boletas
    v_hoy        DATE;
BEGIN
    IF NEW.codigo NOT IN ('01', '03') THEN
        RETURN NEW;
    END IF;

    -- fecharegistro viene en hora de Peru (la manda el backend); si falta, se usa la fecha de la base
    v_hoy := COALESCE(NEW.fecharegistro::date, CURRENT_DATE);

    IF NEW.fecha_emision > v_hoy THEN
        RAISE EXCEPTION 'La fecha de emisión no puede ser posterior a hoy' USING ERRCODE = 'U0014';
    END IF;
    IF NEW.fecha_emision < v_hoy - c_dias_plazo THEN
        RAISE EXCEPTION 'La fecha de emisión no puede ser anterior a % días: SUNAT ya no recibiría la boleta a tiempo',
            c_dias_plazo USING ERRCODE = 'U0014';
    END IF;
    RETURN NEW;
END;
$function$;

DROP TRIGGER IF EXISTS tg_documento_venta_fecha ON public.documento_venta_cabecera;
CREATE TRIGGER tg_documento_venta_fecha
    BEFORE INSERT ON public.documento_venta_cabecera
    FOR EACH ROW EXECUTE FUNCTION tg_venta_fecha_emision();


-- ---------------------------------------------------------------------
-- 2) Regimen en la empresa
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS fn_guardar_empresa(
    character varying, character varying, character varying, character varying, character varying,
    character varying, character varying, character varying, character varying, character varying,
    character varying, character varying, numeric, timestamp without time zone, character varying);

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
    p_regimen         character varying,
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
    v_regimen VARCHAR(1)   := upper(NULLIF(btrim(p_regimen), ''));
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
    IF v_regimen IS NOT NULL AND v_regimen NOT IN ('R', 'E', 'M', 'G') THEN
        RAISE EXCEPTION 'El régimen debe ser Nuevo RUS, RER, RMT o General' USING ERRCODE = 'U0010';
    END IF;

    INSERT INTO empresa
        (idempresa, razonsocial, nombrecomercial, ruc, direccion, ubigeo, departamento, provincia,
         distrito, telefono, correo, moneda, codmoneda, igv, regimen, codusuario, fecreg, fecmod)
    VALUES
        (1, v_razon, v_comerc, v_ruc, v_direc, v_ubigeo, v_depto, v_prov,
         v_dist, v_telef, v_correo, v_moneda, v_codmon, p_igv, COALESCE(v_regimen, 'R'), p_codusuario, p_fecha, p_fecha)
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
           regimen         = COALESCE(v_regimen, empresa.regimen),
           codusuario      = EXCLUDED.codusuario,
           fecmod          = EXCLUDED.fecmod;

    -- Nuevo RUS sin categoria: queda en la 1 (la que ya usaba sunat-fase0.sql)
    UPDATE empresa SET categoria_rus = 1 WHERE idempresa = 1 AND regimen = 'R' AND categoria_rus IS NULL;
END;
$function$;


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
    tienelogo       BOOLEAN,
    regimen         VARCHAR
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
           (e.logo IS NOT NULL),
           e.regimen::VARCHAR
      FROM empresa e
     WHERE e.idempresa = 1;
$body$;


-- =====================================================================
-- PRUEBAS (ejecutar por separado; terminan en ROLLBACK)
-- =====================================================================
-- SELECT regimen, categoria_rus FROM empresa;                              -- 'R', 1
-- SELECT * FROM sp_empresa_obtener();                                      -- ahora trae regimen
--
-- Fecha: en la pantalla de ventas, probar boleta con fecha de hace 8 dias (debe fallar con el mensaje)
-- y con hace 7 dias (debe pasar). Una nota de venta (00) con fecha antigua tambien pasa.
-- Para ver el trigger por SQL (cada una debe fallar con U0014):
-- BEGIN;
--   INSERT INTO documento_venta_cabecera (codigo, fecha_emision, fecharegistro) VALUES ('03', CURRENT_DATE - 8, now()::timestamp);
-- ROLLBACK;


-- ---------------------------------------------------------------------
-- 3) Categoria del Nuevo RUS: la empresa usara la categoria 2 (tope mensual S/ 8,000).
--    El aviso del tope en Ventas lee empresa.categoria_rus (1 = S/ 5,000, 2 = S/ 8,000).
--    No hay pantalla para este dato: se cambia por SQL.
-- ---------------------------------------------------------------------
UPDATE public.empresa SET categoria_rus = 2 WHERE idempresa = 1 AND regimen = 'R';

-- SELECT regimen, categoria_rus FROM empresa;     -- 'R', 2
