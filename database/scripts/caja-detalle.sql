-- =====================================================================
-- Caja: devoluciones por anulacion + detalle de una caja (2026-10-30)
-- SOLO BASE DE DATOS. Ejecutar una vez (los DROP van primero; es repetible).
--
--   * Una venta registrada dentro de la caja y ANULADA dentro de la misma caja se muestra como
--     "devolucion": la venta cuenta y la devolucion la resta (neto cero), pero queda a la vista.
--     El efectivo esperado NO cambia (una venta anulada antes del cierre ya no sumaba).
--   * Una venta anulada DESPUES del cierre sigue igual: el cierre no se corrige y se informa aparte.
--   * fn_caja_devoluciones lista ambos casos (despues_cierre = false / true).
--   * fn_caja_resumen y fn_caja_listar suman devoluciones_cantidad / devoluciones_monto /
--     devoluciones_efectivo.
-- =====================================================================

DROP FUNCTION IF EXISTS fn_caja_listar(DATE, DATE);
DROP FUNCTION IF EXISTS fn_caja_resumen(BIGINT);
DROP FUNCTION IF EXISTS fn_caja_devoluciones(BIGINT);


-- ---------------------------------------------------------------------
-- fn_caja_resumen (con devoluciones)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_resumen(p_idcaja BIGINT)
RETURNS TABLE (
    idcaja                BIGINT,
    estado                CHAR(1),
    monto_inicial         NUMERIC,
    ventas_efectivo       NUMERIC,
    total_ventas          NUMERIC,
    cantidad_ventas       BIGINT,
    ingresos              NUMERIC,
    egresos               NUMERIC,
    efectivo_esperado     NUMERIC,
    anuladas_cantidad     BIGINT,
    anuladas_monto        NUMERIC,
    devoluciones_cantidad BIGINT,
    devoluciones_monto    NUMERIC,
    devoluciones_efectivo NUMERIC
)
LANGUAGE sql
AS $function$
    SELECT c.idcaja,
           c.estado,
           c.monto_inicial,
           COALESCE(v.ventas_efectivo, 0),
           COALESCE(v.total_ventas, 0),
           COALESCE(v.cantidad_ventas, 0),
           COALESCE(m.ingresos, 0),
           COALESCE(m.egresos, 0),
           c.monto_inicial + COALESCE(v.ventas_efectivo, 0) + COALESCE(m.ingresos, 0) - COALESCE(m.egresos, 0),
           COALESCE(v.anuladas_cantidad, 0),
           COALESCE(v.anuladas_monto, 0),
           COALESCE(v.devoluciones_cantidad, 0),
           COALESCE(v.devoluciones_monto, 0),
           COALESCE(v.devoluciones_efectivo, 0)
      FROM caja_sesion c
      LEFT JOIN LATERAL (
            SELECT sum(d.total) FILTER (WHERE d.codtipopago = '01' AND d.estado = 'E'
                                          OR (d.codtipopago = '01' AND d.estado = 'A'
                                              AND c.fecha_cierre IS NOT NULL AND d.fecha_anulacion > c.fecha_cierre))
                                                                         AS ventas_efectivo,
                   sum(d.total) FILTER (WHERE d.estado = 'E'
                                          OR (c.fecha_cierre IS NOT NULL AND d.fecha_anulacion > c.fecha_cierre))
                                                                         AS total_ventas,
                   count(*)     FILTER (WHERE d.estado = 'E'
                                          OR (c.fecha_cierre IS NOT NULL AND d.fecha_anulacion > c.fecha_cierre))
                                                                         AS cantidad_ventas,
                   count(*)     FILTER (WHERE d.estado = 'A' AND c.fecha_cierre IS NOT NULL
                                          AND d.fecha_anulacion > c.fecha_cierre)
                                                                         AS anuladas_cantidad,
                   sum(d.total) FILTER (WHERE d.estado = 'A' AND c.fecha_cierre IS NOT NULL
                                          AND d.fecha_anulacion > c.fecha_cierre)
                                                                         AS anuladas_monto,
                   count(*)     FILTER (WHERE d.estado = 'A'
                                          AND (c.fecha_cierre IS NULL OR d.fecha_anulacion <= c.fecha_cierre))
                                                                         AS devoluciones_cantidad,
                   sum(d.total) FILTER (WHERE d.estado = 'A'
                                          AND (c.fecha_cierre IS NULL OR d.fecha_anulacion <= c.fecha_cierre))
                                                                         AS devoluciones_monto,
                   sum(d.total) FILTER (WHERE d.estado = 'A' AND d.codtipopago = '01'
                                          AND (c.fecha_cierre IS NULL OR d.fecha_anulacion <= c.fecha_cierre))
                                                                         AS devoluciones_efectivo
              FROM documento_venta_cabecera d
             WHERE d.fecharegistro >= c.fecha_apertura
               AND (c.fecha_cierre IS NULL OR d.fecharegistro <= c.fecha_cierre)
           ) v ON TRUE
      LEFT JOIN LATERAL (
            SELECT sum(mm.monto) FILTER (WHERE mm.tipo = 'I') AS ingresos,
                   sum(mm.monto) FILTER (WHERE mm.tipo = 'E') AS egresos
              FROM caja_movimiento mm
             WHERE mm.idcaja = c.idcaja AND mm.estado = 'E'
           ) m ON TRUE
     WHERE c.idcaja = p_idcaja;
$function$;


-- ---------------------------------------------------------------------
-- fn_caja_devoluciones: ventas de la caja que se anularon (dentro de la caja = devolucion;
-- despues del cierre = observacion). Mismas reglas de pertenencia que el resumen.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_devoluciones(p_idcaja BIGINT)
RETURNS TABLE (
    idventa          BIGINT,
    comprobante      VARCHAR,
    cliente_nombre   VARCHAR,
    codtipopago      VARCHAR,
    descripcion      VARCHAR,
    total            NUMERIC,
    fecharegistro    TIMESTAMP,
    fecha_anulacion  TIMESTAMP,
    usuario_anulacion VARCHAR,
    motivo_anulacion VARCHAR,
    despues_cierre   BOOLEAN
)
LANGUAGE sql
AS $function$
    SELECT d.idventa,
           (d.serie || '-' || lpad(d.numero::text, 8, '0'))::VARCHAR,
           d.cliente_nombre::VARCHAR,
           d.codtipopago::VARCHAR,
           tp.descripcion::VARCHAR,
           d.total,
           d.fecharegistro,
           d.fecha_anulacion,
           d.usuario_anulacion::VARCHAR,
           d.motivo_anulacion::VARCHAR,
           (c.fecha_cierre IS NOT NULL AND d.fecha_anulacion > c.fecha_cierre)
      FROM caja_sesion c
      JOIN documento_venta_cabecera d
        ON d.fecharegistro >= c.fecha_apertura
       AND (c.fecha_cierre IS NULL OR d.fecharegistro <= c.fecha_cierre)
       AND d.estado = 'A'
      JOIN tipo_pago tp ON tp.codigo = d.codtipopago
     WHERE c.idcaja = p_idcaja
     ORDER BY d.fecha_anulacion, d.idventa;
$function$;


-- ---------------------------------------------------------------------
-- fn_caja_listar (con devoluciones)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_listar(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    idcaja                BIGINT,
    estado                CHAR(1),
    fecha_apertura        TIMESTAMP,
    usuario_apertura      VARCHAR,
    monto_inicial         NUMERIC,
    fecha_cierre          TIMESTAMP,
    usuario_cierre        VARCHAR,
    total_ventas          NUMERIC,
    ventas_efectivo       NUMERIC,
    ingresos              NUMERIC,
    egresos               NUMERIC,
    efectivo_esperado     NUMERIC,
    efectivo_contado      NUMERIC,
    diferencia            NUMERIC,
    observacion_cierre    VARCHAR,
    anuladas_cantidad     BIGINT,
    anuladas_monto        NUMERIC,
    devoluciones_cantidad BIGINT,
    devoluciones_monto    NUMERIC
)
LANGUAGE sql
AS $function$
    SELECT c.idcaja, c.estado, c.fecha_apertura, c.usuario_apertura::VARCHAR, c.monto_inicial,
           c.fecha_cierre, c.usuario_cierre::VARCHAR, r.total_ventas, r.ventas_efectivo, r.ingresos, r.egresos,
           COALESCE(c.efectivo_esperado, r.efectivo_esperado), c.efectivo_contado, c.diferencia,
           c.observacion_cierre::VARCHAR, r.anuladas_cantidad, r.anuladas_monto,
           r.devoluciones_cantidad, r.devoluciones_monto
      FROM caja_sesion c
     CROSS JOIN LATERAL fn_caja_resumen(c.idcaja) r
     WHERE c.fecha_apertura::date BETWEEN p_desde AND p_hasta
     ORDER BY c.fecha_apertura DESC;
$function$;


-- =====================================================================
-- PRUEBAS
-- =====================================================================
-- SELECT * FROM fn_caja_resumen(fn_caja_actual());     -- devoluciones_* en 0 si no se anulo nada
-- (con la caja abierta: hacer una venta y anularla desde el sistema)
-- SELECT * FROM fn_caja_devoluciones(fn_caja_actual());
-- SELECT * FROM fn_caja_listar(CURRENT_DATE - 30, CURRENT_DATE);
