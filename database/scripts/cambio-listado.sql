-- =====================================================================
-- Cambio de prenda: listado de comprobantes por rango de fechas (Fase A)
-- Requiere: ventas-tablas.sql y cambio-prenda.sql (tabla venta_cambio)
--
-- Reglas:
--   * Filtra por fecharegistro (dia completo) entre p_desde y p_hasta, ambos incluidos.
--   * Rango maximo: 31 dias (cuenta ambos extremos). Desde no puede ser mayor que hasta.
--   * Una fila por comprobante, de lo mas reciente a lo mas antiguo.
--   * out_dias_restantes = 7 - dias desde la venta hasta p_hoy (la fecha de hoy la envia el
--     backend, UTC-5, igual que fn_registrar_cambio). Negativo = fuera de plazo.
--   * out_admite_cambio = no anulada y dentro del plazo. Si no, out_motivo_no_admite dice por que.
--   * out_cambios = cantidad de cambios ya registrados sobre el comprobante.
--   * Solo lectura: no modifica ninguna tabla. Se puede ejecutar varias veces.
-- =====================================================================

DROP FUNCTION IF EXISTS fn_ventas_listar_para_cambio(DATE, DATE, DATE);

CREATE OR REPLACE FUNCTION fn_ventas_listar_para_cambio(
    p_desde DATE,
    p_hasta DATE,
    p_hoy   DATE)
RETURNS TABLE (
    out_idventa           BIGINT,
    out_codigo            VARCHAR,
    out_serie             VARCHAR,
    out_numero            INTEGER,
    out_fecharegistro     TIMESTAMP,
    out_cliente_nombre    VARCHAR,
    out_total             NUMERIC,
    out_estado            VARCHAR,
    out_cambios           BIGINT,
    out_dias_restantes    INTEGER,
    out_admite_cambio     BOOLEAN,
    out_motivo_no_admite  VARCHAR)
LANGUAGE plpgsql
STABLE
AS $function$
DECLARE
    c_dias      CONSTANT INTEGER := 7;
    c_max_rango CONSTANT INTEGER := 31;
BEGIN
    IF p_desde IS NULL OR p_hasta IS NULL OR p_hoy IS NULL THEN
        RAISE EXCEPTION 'Falta indicar las fechas del listado' USING ERRCODE = 'U0016';
    END IF;
    IF p_desde > p_hasta THEN
        RAISE EXCEPTION 'La fecha "Desde" no puede ser mayor que "Hasta"' USING ERRCODE = 'U0016';
    END IF;
    IF p_hasta - p_desde + 1 > c_max_rango THEN
        RAISE EXCEPTION 'El rango no puede pasar de % dias', c_max_rango USING ERRCODE = 'U0016';
    END IF;

    RETURN QUERY
    SELECT v.idventa,
           btrim(v.codigo)::VARCHAR,
           btrim(v.serie)::VARCHAR,
           v.numero,
           v.fecharegistro,
           btrim(v.cliente_nombre)::VARCHAR,
           v.total,
           btrim(v.estado)::VARCHAR,
           COALESCE(c.cant, 0)::BIGINT,
           (c_dias - (p_hoy - v.fecharegistro::date))::INTEGER,
           (v.estado = 'E' AND (p_hoy - v.fecharegistro::date) <= c_dias),
           (CASE
                WHEN v.estado <> 'E' THEN 'La venta está anulada'
                WHEN (p_hoy - v.fecharegistro::date) > c_dias
                    THEN 'Pasaron más de ' || c_dias || ' días desde la venta: ya no admite cambios'
                ELSE NULL
            END)::VARCHAR
      FROM documento_venta_cabecera v
      LEFT JOIN (SELECT vc.idventa, count(*) AS cant
                   FROM venta_cambio vc
                  GROUP BY vc.idventa) c ON c.idventa = v.idventa
     WHERE v.fecharegistro >= p_desde::timestamp
       AND v.fecharegistro <  (p_hasta + 1)::timestamp
     ORDER BY v.fecharegistro DESC, v.idventa DESC;
END;
$function$;

-- ---------------------------------------------------------------------
-- Pruebas (ejecutar a mano, una por una)
-- ---------------------------------------------------------------------
-- Hoy:
--   SELECT * FROM fn_ventas_listar_para_cambio(CURRENT_DATE, CURRENT_DATE, CURRENT_DATE);
-- Octubre:
--   SELECT * FROM fn_ventas_listar_para_cambio(DATE '2026-10-01', DATE '2026-10-31', CURRENT_DATE);
-- Debe fallar (rango de 32 dias):
--   SELECT * FROM fn_ventas_listar_para_cambio(DATE '2026-09-30', DATE '2026-10-31', CURRENT_DATE);
