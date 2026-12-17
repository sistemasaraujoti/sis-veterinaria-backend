-- Historial de cajas: agrega ventas_efectivo, ingresos y egresos. Ejecutar una vez (DROP primero, luego CREATE).

DROP FUNCTION IF EXISTS fn_caja_listar(DATE, DATE);

CREATE OR REPLACE FUNCTION fn_caja_listar(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    idcaja             BIGINT,
    estado             CHAR(1),
    fecha_apertura     TIMESTAMP,
    usuario_apertura   VARCHAR,
    monto_inicial      NUMERIC,
    fecha_cierre       TIMESTAMP,
    usuario_cierre     VARCHAR,
    total_ventas       NUMERIC,
    ventas_efectivo    NUMERIC,
    ingresos           NUMERIC,
    egresos            NUMERIC,
    efectivo_esperado  NUMERIC,
    efectivo_contado   NUMERIC,
    diferencia         NUMERIC,
    observacion_cierre VARCHAR,
    anuladas_cantidad  BIGINT,
    anuladas_monto     NUMERIC
)
LANGUAGE sql
AS $function$
    SELECT c.idcaja, c.estado, c.fecha_apertura, c.usuario_apertura::VARCHAR, c.monto_inicial,
           c.fecha_cierre, c.usuario_cierre::VARCHAR, r.total_ventas, r.ventas_efectivo, r.ingresos, r.egresos,
           COALESCE(c.efectivo_esperado, r.efectivo_esperado), c.efectivo_contado, c.diferencia,
           c.observacion_cierre::VARCHAR, r.anuladas_cantidad, r.anuladas_monto
      FROM caja_sesion c
     CROSS JOIN LATERAL fn_caja_resumen(c.idcaja) r
     WHERE c.fecha_apertura::date BETWEEN p_desde AND p_hasta
     ORDER BY c.fecha_apertura DESC;
$function$;
