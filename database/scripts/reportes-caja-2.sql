-- =====================================================================
-- Reportes de Caja (J04), segunda tanda - FASE 3-A (solo base de datos)
-- Repetible: DROP FUNCTION IF EXISTS + CREATE. No modifica tablas ni datos.
-- REQUIERE haber ejecutado antes: reportes-ventas.sql (fn_rep_validar_rango), caja-nombre-usuario.sql
--   (fn_usuario_nombre_corto), caja-movimiento-medio.sql (fn_caja_resumen, fn_caja_ventas_por_medio)
--   y cambio-prenda.sql (tabla venta_cambio).
--
-- Funciones:
--   fn_rep_caja_mensual     resumen por mes: cajas, ventas, ingresos, egresos, neto y diferencias
--   fn_rep_caja_detalle     detalle de UNA caja (para imprimir): apertura, ventas por medio, ingresos,
--                           egresos y cierre
--   fn_rep_cambios_prenda   cambios de prenda del periodo (prenda que vuelve, prenda que se lleva, diferencia)
--
-- Criterios:
--   * Mensual y detalle usan las mismas funciones de Caja (fn_caja_resumen / fn_caja_ventas_por_medio),
--     asi sus numeros coinciden con la pantalla de Caja y con los reportes de la primera tanda.
--   * Mensual: el mes es el de la APERTURA de la caja. Ventas = total de ventas de la caja (incluye la
--     diferencia cobrada en cambios de prenda); Ingresos/Egresos = TODOS los medios (efectivo y digitales);
--     Neto = ventas + ingresos - egresos (igual que "Neto S/" de Caja). Diferencia = suma de las cajas CERRADAS.
--   * Detalle: una sola tabla con secciones (Caja, Ventas, Ingresos, Egresos, Cierre). Los medios sin
--     movimiento no salen. Si la caja sigue abierta, el esperado es "a la fecha" y no hay contado ni diferencia.
--   * Cambios de prenda: fecha = fecha del CAMBIO (no de la venta original). Una fila por cambio.
--     La diferencia nunca es negativa (no se devuelve dinero en los cambios).
--   * Rango maximo 366 dias. Errores de validacion: U0021 (el backend los devuelve como 400).
-- =====================================================================

DROP FUNCTION IF EXISTS fn_rep_caja_mensual(DATE, DATE);
DROP FUNCTION IF EXISTS fn_rep_caja_detalle(BIGINT);
DROP FUNCTION IF EXISTS fn_rep_cambios_prenda(DATE, DATE);


-- ---------------------------------------------------------------------
-- 4) Resumen mensual de caja (por mes de apertura)
--    out_periodo = 'AAAA-MM'.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_caja_mensual(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    out_periodo          VARCHAR,
    out_cajas            BIGINT,
    out_ventas           NUMERIC,
    out_ingresos         NUMERIC,
    out_egresos          NUMERIC,
    out_neto             NUMERIC,
    out_con_diferencia   BIGINT,
    out_diferencia       NUMERIC)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);

    RETURN QUERY
    SELECT to_char(c.fecha_apertura, 'YYYY-MM')::VARCHAR,
           count(*)::BIGINT,
           COALESCE(sum(r.total_ventas), 0),
           COALESCE(sum(r.ingresos + r.ingresos_digital), 0),
           COALESCE(sum(r.egresos + r.egresos_digital), 0),
           COALESCE(sum(r.total_ventas + r.ingresos + r.ingresos_digital - r.egresos - r.egresos_digital), 0),
           count(*) FILTER (WHERE c.estado = 'C' AND c.diferencia <> 0)::BIGINT,
           COALESCE(sum(c.diferencia) FILTER (WHERE c.estado = 'C'), 0)
      FROM caja_sesion c
     CROSS JOIN LATERAL fn_caja_resumen(c.idcaja) r
     WHERE c.fecha_apertura >= p_desde
       AND c.fecha_apertura <  (p_hasta + 1)
     GROUP BY to_char(c.fecha_apertura, 'YYYY-MM')
     ORDER BY 1;
END;
$body$;


-- ---------------------------------------------------------------------
-- 5) Detalle de una caja (imprimible)
--    Filas: seccion, concepto, cantidad (solo ventas), monto (NULL en las filas solo de texto).
--    Orden: Caja, Ventas, Ingresos, Egresos, Cierre.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_caja_detalle(p_idcaja BIGINT)
RETURNS TABLE (
    out_seccion  VARCHAR,
    out_concepto VARCHAR,
    out_cantidad BIGINT,
    out_monto    NUMERIC)
LANGUAGE plpgsql
STABLE
AS $body$
DECLARE
    v_caja caja_sesion%ROWTYPE;
BEGIN
    IF p_idcaja IS NULL THEN
        RAISE EXCEPTION 'Indique la caja' USING ERRCODE = 'U0021';
    END IF;

    SELECT * INTO v_caja FROM caja_sesion c WHERE c.idcaja = p_idcaja;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La caja % no existe', p_idcaja USING ERRCODE = 'U0021';
    END IF;

    RETURN QUERY
    SELECT x.seccion::VARCHAR, x.concepto::VARCHAR, x.cantidad, x.monto
      FROM (
            -- Caja: datos de apertura y cierre
            SELECT 1 AS orden, 1 AS sub, 'Caja' AS seccion,
                   ('Abierta el ' || to_char(v_caja.fecha_apertura, 'DD/MM/YYYY HH24:MI')
                    || ' por ' || fn_usuario_nombre_corto(v_caja.usuario_apertura::VARCHAR)) AS concepto,
                   NULL::BIGINT AS cantidad, NULL::NUMERIC AS monto
            UNION ALL
            SELECT 1, 2, 'Caja',
                   CASE WHEN v_caja.estado = 'C'
                        THEN 'Cerrada el ' || to_char(v_caja.fecha_cierre, 'DD/MM/YYYY HH24:MI')
                             || ' por ' || fn_usuario_nombre_corto(v_caja.usuario_cierre::VARCHAR)
                        ELSE 'Caja abierta (aun no se cierra)' END,
                   NULL::BIGINT, NULL::NUMERIC
            UNION ALL
            SELECT 1, 3, 'Caja', 'Monto inicial', NULL::BIGINT, v_caja.monto_inicial
            -- Ventas por medio (incluye la diferencia cobrada en cambios de prenda)
            UNION ALL
            SELECT 2, row_number() OVER (ORDER BY f.codtipopago)::INTEGER, 'Ventas',
                   btrim(f.descripcion), f.cantidad, f.total
              FROM fn_caja_ventas_por_medio(p_idcaja) f
             WHERE f.cantidad > 0
            -- Ingresos manuales por medio
            UNION ALL
            SELECT 3, row_number() OVER (ORDER BY f.codtipopago)::INTEGER, 'Ingresos',
                   btrim(f.descripcion), NULL::BIGINT, f.ingresos
              FROM fn_caja_ventas_por_medio(p_idcaja) f
             WHERE f.ingresos > 0
            -- Egresos manuales por medio
            UNION ALL
            SELECT 4, row_number() OVER (ORDER BY f.codtipopago)::INTEGER, 'Egresos',
                   btrim(f.descripcion), NULL::BIGINT, f.egresos
              FROM fn_caja_ventas_por_medio(p_idcaja) f
             WHERE f.egresos > 0
            -- Cierre del efectivo
            UNION ALL
            SELECT 5, 1, 'Cierre',
                   CASE WHEN v_caja.estado = 'C' THEN 'Efectivo esperado' ELSE 'Efectivo esperado a la fecha' END,
                   NULL::BIGINT, r.efectivo_esperado
              FROM fn_caja_resumen(p_idcaja) r
            UNION ALL
            SELECT 5, 2, 'Cierre', 'Efectivo contado', NULL::BIGINT, v_caja.efectivo_contado
             WHERE v_caja.estado = 'C'
            UNION ALL
            SELECT 5, 3, 'Cierre', 'Diferencia (contado - esperado)', NULL::BIGINT, v_caja.diferencia
             WHERE v_caja.estado = 'C'
            UNION ALL
            SELECT 5, 4, 'Cierre', 'Observacion: ' || btrim(v_caja.observacion_cierre), NULL::BIGINT, NULL::NUMERIC
             WHERE v_caja.estado = 'C' AND btrim(COALESCE(v_caja.observacion_cierre, '')) <> ''
           ) x
     ORDER BY x.orden, x.sub;
END;
$body$;


-- ---------------------------------------------------------------------
-- 6) Cambios de prenda del periodo
--    out_devuelve = prenda que VUELVE (la del comprobante); out_entrega = prenda que SE LLEVA.
--    Cada una como "categoria producto - material - talla".
--    out_medio = medio con que se cobro la diferencia ('' si no hubo diferencia).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_rep_cambios_prenda(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    out_fecha       TIMESTAMP,
    out_comprobante VARCHAR,
    out_devuelve    VARCHAR,
    out_entrega     VARCHAR,
    out_cantidad    INTEGER,
    out_diferencia  NUMERIC,
    out_medio       VARCHAR,
    out_usuario     VARCHAR,
    out_motivo      VARCHAR)
LANGUAGE plpgsql
STABLE
AS $body$
BEGIN
    PERFORM fn_rep_validar_rango(p_desde, p_hasta);

    RETURN QUERY
    SELECT vc.fecha,
           (btrim(v.serie) || '-' || lpad(v.numero::TEXT, 8, '0'))::VARCHAR,
           (btrim(concat_ws(' ', btrim(cd.descripcion), btrim(pd.descripcion)))
               || ' - ' || COALESCE(btrim(md.descripcion), '') || ' - ' || COALESCE(btrim(td.descripcion), ''))::VARCHAR,
           (btrim(concat_ws(' ', btrim(ce.descripcion), btrim(pe.descripcion)))
               || ' - ' || COALESCE(btrim(me.descripcion), '') || ' - ' || COALESCE(btrim(te.descripcion), ''))::VARCHAR,
           vc.cantidad,
           vc.diferencia,
           COALESCE(btrim(tp.descripcion), '')::VARCHAR,
           fn_usuario_nombre_corto(vc.codusuario::VARCHAR),
           btrim(vc.motivo)::VARCHAR
      FROM venta_cambio vc
      JOIN documento_venta_cabecera v ON v.idventa = vc.idventa
      LEFT JOIN productos  pd ON pd.idproducto = vc.dev_idproducto AND pd.idcategoria = vc.dev_idcategoria
                             AND pd.idmaterial = vc.dev_idmaterial AND pd.idtalla = vc.dev_idtalla
      LEFT JOIN categorias cd ON cd.idcategoria = vc.dev_idcategoria
      LEFT JOIN materiales md ON md.idmaterial  = vc.dev_idmaterial
      LEFT JOIN tallas     td ON td.idtalla     = vc.dev_idtalla
      LEFT JOIN productos  pe ON pe.idproducto = vc.ent_idproducto AND pe.idcategoria = vc.ent_idcategoria
                             AND pe.idmaterial = vc.ent_idmaterial AND pe.idtalla = vc.ent_idtalla
      LEFT JOIN categorias ce ON ce.idcategoria = vc.ent_idcategoria
      LEFT JOIN materiales me ON me.idmaterial  = vc.ent_idmaterial
      LEFT JOIN tallas     te ON te.idtalla     = vc.ent_idtalla
      LEFT JOIN tipo_pago  tp ON tp.codigo = vc.codtipopago
     WHERE vc.fecha >= p_desde
       AND vc.fecha <  (p_hasta + 1)
     ORDER BY vc.fecha, vc.idcambio;
END;
$body$;


-- =====================================================================
-- PRUEBAS (ejecutar una por una; solo leen datos)
-- =====================================================================
-- SELECT * FROM fn_rep_caja_mensual(DATE '2026-01-01', CURRENT_DATE);
-- SELECT * FROM fn_rep_caja_detalle((SELECT max(idcaja) FROM caja_sesion));     -- la ultima caja
-- SELECT * FROM fn_rep_caja_detalle(1);
-- SELECT * FROM fn_rep_cambios_prenda(DATE '2026-11-01', CURRENT_DATE);
--
-- Controles cruzados (con el mismo rango):
--  a) Mensual = primera tanda: ventas del mes = suma de "Ventas S/" de fn_rep_caja_por_medio del mismo mes,
--     e ingresos/egresos iguales a los de fn_rep_caja_por_medio.
--     SELECT (SELECT sum(out_ventas)   FROM fn_rep_caja_mensual(DATE '2026-11-01', DATE '2026-11-30'))
--          = (SELECT sum(out_ventas)   FROM fn_rep_caja_por_medio(DATE '2026-11-01', DATE '2026-11-30')) AS ventas_ok,
--            (SELECT sum(out_ingresos) FROM fn_rep_caja_mensual(DATE '2026-11-01', DATE '2026-11-30'))
--          = (SELECT sum(out_ingresos) FROM fn_rep_caja_por_medio(DATE '2026-11-01', DATE '2026-11-30')) AS ingresos_ok,
--            (SELECT sum(out_neto)     FROM fn_rep_caja_mensual(DATE '2026-11-01', DATE '2026-11-30'))
--          = (SELECT sum(out_neto)     FROM fn_rep_caja_por_medio(DATE '2026-11-01', DATE '2026-11-30')) AS neto_ok;
--  b) Detalle: la fila "Diferencia" debe ser igual a la del Historial de Caja de esa caja, y
--     "Efectivo esperado" igual a caja_sesion.efectivo_esperado.
--  c) Cambios: SUM(out_diferencia) del periodo = SELECT sum(diferencia) FROM venta_cambio WHERE fecha >= ... AND fecha < ...;
--
-- Deben FALLAR con U0021:
-- SELECT * FROM fn_rep_caja_detalle(999999);
-- SELECT * FROM fn_rep_caja_detalle(NULL);
-- SELECT * FROM fn_rep_caja_mensual(DATE '2026-11-10', DATE '2026-11-01');
-- SELECT * FROM fn_rep_cambios_prenda(NULL, CURRENT_DATE);
