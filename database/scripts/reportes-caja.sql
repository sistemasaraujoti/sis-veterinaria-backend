-- =====================================================================
-- Reportes de Caja (J04) - FASE 3-A (solo base de datos)
-- Repetible: DROP FUNCTION IF EXISTS + CREATE. No modifica tablas ni datos.
-- REQUIERE haber ejecutado antes: reportes-ventas.sql (fn_rep_validar_rango),
--   caja-nombre-usuario.sql (fn_usuario_nombre_corto) y caja-movimiento-medio.sql
--   (fn_caja_ventas_por_medio y la columna caja_movimiento.codtipopago).
--
-- Funciones:
--   fn_rep_caja_cierres        una fila por caja: apertura, cierre, esperado, contado y diferencia
--   fn_rep_caja_por_medio      por medio de pago: ventas, ingresos, egresos y neto de las cajas del periodo
--   fn_rep_caja_movimientos    ingresos y egresos manuales vigentes de las cajas del periodo
--
-- Criterios (decididos con el usuario 2026-11-19):
--   * La fecha de una caja es la de su APERTURA (una caja puede abarcar varios dias). Los tres reportes
--     filtran por fecha_apertura de la caja, asi sus totales se pueden cruzar entre si.
--   * Entran cajas abiertas y cerradas. Una caja abierta no tiene esperado/contado/diferencia todavia.
--   * Movimientos: solo los VIGENTES (estado 'E'); los anulados no se muestran ni suman.
--   * "Neto" por medio = ventas + ingresos - egresos (igual que la columna Neto S/ de la pantalla de Caja).
--     Las ventas incluyen la diferencia cobrada en los cambios de prenda (como fn_caja_ventas_por_medio).
--   * Rango maximo 366 dias. Errores de validacion: U0021 (el backend los devuelve como 400).
-- =====================================================================

DROP FUNCTION IF EXISTS fn_rep_caja_cierres(DATE, DATE, VARCHAR, BOOLEAN);
DROP FUNCTION IF EXISTS fn_rep_caja_por_medio(DATE, DATE);
DROP FUNCTION IF EXISTS fn_rep_caja_movimientos(DATE, DATE, CHAR, CHAR);


-- ---------------------------------------------------------------------
-- 1) Cierres de caja con diferencias
--    p_codusuario: DNI de quien abrio O cerro la caja (opcional).
--    p_solo_diferencias: true = solo cajas cerradas con diferencia distinta de 0.
--    Diferencia = contado - esperado (negativo = falto plata).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_caja_cierres(
    p_desde            DATE,
    p_hasta            DATE,
    p_codusuario       VARCHAR DEFAULT NULL,
    p_solo_diferencias BOOLEAN DEFAULT FALSE)
RETURNS TABLE (
    out_idcaja          BIGINT,
    out_estado          VARCHAR,
    out_apertura        TIMESTAMP,
    out_cierre          TIMESTAMP,
    out_usuario_apertura VARCHAR,
    out_usuario_cierre  VARCHAR,
    out_monto_inicial   NUMERIC,
    out_esperado        NUMERIC,
    out_contado         NUMERIC,
    out_diferencia      NUMERIC,
    out_observacion     VARCHAR)
LANGUAGE plpgsql
STABLE
AS $body$
DECLARE
    v_usuario VARCHAR := NULLIF(btrim(COALESCE(p_codusuario, '')), '');
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);

    RETURN QUERY
    SELECT c.idcaja,
           (CASE WHEN c.estado = 'A' THEN 'Abierta' ELSE 'Cerrada' END)::VARCHAR,
           c.fecha_apertura,
           c.fecha_cierre,
           fn_usuario_nombre_corto(c.usuario_apertura::VARCHAR),
           CASE WHEN c.usuario_cierre IS NULL THEN NULL
                ELSE fn_usuario_nombre_corto(c.usuario_cierre::VARCHAR) END,
           c.monto_inicial,
           c.efectivo_esperado,
           c.efectivo_contado,
           c.diferencia,
           COALESCE(btrim(c.observacion_cierre), '')::VARCHAR
      FROM caja_sesion c
     WHERE c.fecha_apertura >= p_desde
       AND c.fecha_apertura <  (p_hasta + 1)
       AND (v_usuario IS NULL
            OR btrim(c.usuario_apertura::text) = v_usuario
            OR btrim(COALESCE(c.usuario_cierre, '')::text) = v_usuario)
       AND (NOT COALESCE(p_solo_diferencias, FALSE)
            OR (c.estado = 'C' AND c.diferencia <> 0))
     ORDER BY c.fecha_apertura, c.idcaja;
END;
$body$;


-- ---------------------------------------------------------------------
-- 2) Resumen por medio de pago de las cajas del periodo
--    Suma, por medio, lo que devuelve fn_caja_ventas_por_medio de cada caja abierta en el rango.
--    Un medio que solo tuvo ingresos/egresos tambien sale (con ventas en 0).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_caja_por_medio(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    out_codtipopago VARCHAR,
    out_medio       VARCHAR,
    out_cantidad    BIGINT,
    out_ventas      NUMERIC,
    out_ingresos    NUMERIC,
    out_egresos     NUMERIC,
    out_neto        NUMERIC)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);

    RETURN QUERY
    SELECT btrim(f.codtipopago)::VARCHAR,
           btrim(f.descripcion)::VARCHAR,
           COALESCE(sum(f.cantidad), 0)::BIGINT,
           COALESCE(sum(f.total), 0),
           COALESCE(sum(f.ingresos), 0),
           COALESCE(sum(f.egresos), 0),
           COALESCE(sum(f.total), 0) + COALESCE(sum(f.ingresos), 0) - COALESCE(sum(f.egresos), 0)
      FROM caja_sesion c
     CROSS JOIN LATERAL fn_caja_ventas_por_medio(c.idcaja) f
     WHERE c.fecha_apertura >= p_desde
       AND c.fecha_apertura <  (p_hasta + 1)
     GROUP BY f.codtipopago, f.descripcion
     ORDER BY f.codtipopago;
END;
$body$;


-- ---------------------------------------------------------------------
-- 3) Ingresos y egresos manuales (vigentes) de las cajas del periodo
--    p_tipo: 'I' ingresos, 'E' egresos, NULL = ambos.
--    p_codtipopago: codigo de tipo_pago (ej. '01' efectivo), NULL = todos.
--    out_medio_corregido = 'Si' cuando el medio se cambio despues de registrar el movimiento.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_caja_movimientos(
    p_desde       DATE,
    p_hasta       DATE,
    p_tipo        CHAR DEFAULT NULL,
    p_codtipopago CHAR DEFAULT NULL)
RETURNS TABLE (
    out_idcaja          BIGINT,
    out_fecha           TIMESTAMP,
    out_tipo            VARCHAR,
    out_concepto        VARCHAR,
    out_medio           VARCHAR,
    out_monto           NUMERIC,
    out_usuario         VARCHAR,
    out_medio_corregido VARCHAR)
LANGUAGE plpgsql
STABLE
AS $body$
DECLARE
    v_tipo  CHAR(1) := upper(NULLIF(btrim(COALESCE(p_tipo, '')), ''));
    v_medio CHAR(2) := NULLIF(btrim(COALESCE(p_codtipopago, '')), '');
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);

    IF v_tipo IS NOT NULL AND v_tipo NOT IN ('I', 'E') THEN
        RAISE EXCEPTION 'Tipo de movimiento: ingreso (I) o egreso (E)' USING ERRCODE = 'U0021';
    END IF;

    RETURN QUERY
    SELECT m.idcaja,
           m.fecha,
           (CASE WHEN m.tipo = 'I' THEN 'Ingreso' ELSE 'Egreso' END)::VARCHAR,
           btrim(m.concepto)::VARCHAR,
           btrim(tp.descripcion)::VARCHAR,
           m.monto,
           fn_usuario_nombre_corto(m.codusuario::VARCHAR),
           (CASE WHEN m.medio_original IS NOT NULL THEN 'Si' ELSE '' END)::VARCHAR
      FROM caja_movimiento m
      JOIN caja_sesion c  ON c.idcaja  = m.idcaja
      JOIN tipo_pago   tp ON tp.codigo = m.codtipopago
     WHERE c.fecha_apertura >= p_desde
       AND c.fecha_apertura <  (p_hasta + 1)
       AND m.estado = 'E'
       AND (v_tipo  IS NULL OR m.tipo = v_tipo)
       AND (v_medio IS NULL OR m.codtipopago = v_medio)
     ORDER BY m.fecha, m.idmovimiento;
END;
$body$;


-- =====================================================================
-- PRUEBAS (ejecutar una por una; solo leen datos)
-- =====================================================================
-- SELECT * FROM fn_rep_caja_cierres(DATE '2026-11-01', CURRENT_DATE);
-- SELECT * FROM fn_rep_caja_cierres(DATE '2026-11-01', CURRENT_DATE, NULL, TRUE);        -- solo con diferencia
-- SELECT * FROM fn_rep_caja_cierres(DATE '2026-11-01', CURRENT_DATE, '12345678');        -- por usuario (DNI)
-- SELECT * FROM fn_rep_caja_por_medio(DATE '2026-11-01', CURRENT_DATE);
-- SELECT * FROM fn_rep_caja_movimientos(DATE '2026-11-01', CURRENT_DATE);
-- SELECT * FROM fn_rep_caja_movimientos(DATE '2026-11-01', CURRENT_DATE, 'E');           -- solo egresos
-- SELECT * FROM fn_rep_caja_movimientos(DATE '2026-11-01', CURRENT_DATE, NULL, '02');    -- solo Yape
--
-- Controles cruzados (deben dar 0 / TRUE con el mismo rango):
--  a) Ingresos y egresos: reporte 2 = reporte 3
--     SELECT (SELECT COALESCE(sum(out_ingresos),0) FROM fn_rep_caja_por_medio(DATE '2026-11-01', CURRENT_DATE))
--          = (SELECT COALESCE(sum(out_monto),0) FROM fn_rep_caja_movimientos(DATE '2026-11-01', CURRENT_DATE, 'I')) AS ingresos_ok,
--            (SELECT COALESCE(sum(out_egresos),0) FROM fn_rep_caja_por_medio(DATE '2026-11-01', CURRENT_DATE))
--          = (SELECT COALESCE(sum(out_monto),0) FROM fn_rep_caja_movimientos(DATE '2026-11-01', CURRENT_DATE, 'E')) AS egresos_ok;
--  b) Diferencia de una caja cerrada = contado - esperado
--     SELECT * FROM fn_rep_caja_cierres(DATE '2026-11-01', CURRENT_DATE)
--      WHERE out_estado = 'Cerrada' AND out_diferencia <> out_contado - out_esperado;      -- debe dar 0 filas
--  c) Una caja puntual: el efectivo del reporte 2 de un dia con una sola caja debe coincidir con
--     SELECT * FROM fn_caja_ventas_por_medio(<idcaja>);
--
-- Deben FALLAR con U0021:
-- SELECT * FROM fn_rep_caja_cierres(DATE '2026-11-10', DATE '2026-11-01');
-- SELECT * FROM fn_rep_caja_por_medio(NULL, CURRENT_DATE);
-- SELECT * FROM fn_rep_caja_movimientos(DATE '2026-11-01', CURRENT_DATE, 'X');
