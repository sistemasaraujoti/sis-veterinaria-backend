-- =====================================================================
-- Caja: mostrar "Primer nombre + apellido paterno" en lugar del DNI (2026-11-02)
-- SOLO BASE DE DATOS. Ejecutar una vez (los DROP van primero; es repetible).
-- Orden: despues de caja.sql, caja-detalle.sql y cambio-prenda.sql.
--
--   * fn_usuario_nombre_corto(dni): busca en la tabla usuario (columnas dni, nombre, paterno)
--     y devuelve "Juan Perez". Si el usuario no existe o no tiene nombre, devuelve el mismo DNI
--     (por eso nunca se pierde una fila, a diferencia de un INNER JOIN).
--   * fn_caja_abierta(): reemplaza el SQL suelto del repositorio (caja abierta + usuario resuelto).
--   * fn_caja_listar, fn_caja_movimientos y fn_caja_devoluciones devuelven las MISMAS columnas de
--     siempre, pero con el nombre ya resuelto en usuario_apertura / usuario_cierre / codusuario /
--     usuario_anulacion. No cambia ningun DTO.
--   * Se usa LANGUAGE sql: si una columna de usuario no existe, falla AQUI al crear la funcion.
-- =====================================================================

DROP FUNCTION IF EXISTS fn_caja_listar(DATE, DATE);
DROP FUNCTION IF EXISTS fn_caja_movimientos(BIGINT);
DROP FUNCTION IF EXISTS fn_caja_devoluciones(BIGINT);
DROP FUNCTION IF EXISTS fn_caja_abierta();


-- ---------------------------------------------------------------------
-- fn_usuario_nombre_corto
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_usuario_nombre_corto(p_dni VARCHAR)
RETURNS VARCHAR
LANGUAGE sql
STABLE
AS $function$
    SELECT COALESCE(
        (SELECT NULLIF(btrim(concat_ws(' ',
                    split_part(btrim(u.nombre::text), ' ', 1),
                    NULLIF(btrim(u.paterno::text), ''))), '')
           FROM usuario u
          WHERE btrim(u.dni::text) = btrim(p_dni::text)
          LIMIT 1),
        btrim(p_dni))::VARCHAR;
$function$;


-- ---------------------------------------------------------------------
-- fn_caja_abierta: la caja abierta con el usuario de apertura ya resuelto (0 o 1 fila)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_abierta()
RETURNS TABLE (
    idcaja           BIGINT,
    fecha_apertura   TIMESTAMP,
    usuario_apertura VARCHAR
)
LANGUAGE sql
AS $function$
    SELECT c.idcaja, c.fecha_apertura, fn_usuario_nombre_corto(c.usuario_apertura::VARCHAR)
      FROM caja_sesion c
     WHERE c.estado = 'A';
$function$;


-- ---------------------------------------------------------------------
-- fn_caja_movimientos (con nombre)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_movimientos(p_idcaja BIGINT)
RETURNS TABLE (
    idmovimiento     BIGINT,
    tipo             CHAR(1),
    monto            NUMERIC,
    concepto         VARCHAR,
    fecha            TIMESTAMP,
    codusuario       VARCHAR,
    estado           CHAR(1),
    motivo_anulacion VARCHAR
)
LANGUAGE sql
AS $function$
    SELECT m.idmovimiento, m.tipo, m.monto, m.concepto::VARCHAR, m.fecha,
           fn_usuario_nombre_corto(m.codusuario::VARCHAR), m.estado, m.motivo_anulacion::VARCHAR
      FROM caja_movimiento m
     WHERE m.idcaja = p_idcaja
     ORDER BY m.fecha, m.idmovimiento;
$function$;


-- ---------------------------------------------------------------------
-- fn_caja_devoluciones (con nombre)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_caja_devoluciones(p_idcaja BIGINT)
RETURNS TABLE (
    idventa           BIGINT,
    comprobante       VARCHAR,
    cliente_nombre    VARCHAR,
    codtipopago       VARCHAR,
    descripcion       VARCHAR,
    total             NUMERIC,
    fecharegistro     TIMESTAMP,
    fecha_anulacion   TIMESTAMP,
    usuario_anulacion VARCHAR,
    motivo_anulacion  VARCHAR,
    despues_cierre    BOOLEAN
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
           fn_usuario_nombre_corto(d.usuario_anulacion::VARCHAR),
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
-- fn_caja_listar (con nombre; misma forma que la de caja-detalle.sql)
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
    SELECT c.idcaja, c.estado, c.fecha_apertura, fn_usuario_nombre_corto(c.usuario_apertura::VARCHAR), c.monto_inicial,
           c.fecha_cierre, fn_usuario_nombre_corto(c.usuario_cierre::VARCHAR), r.total_ventas, r.ventas_efectivo,
           r.ingresos, r.egresos,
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
-- SELECT fn_usuario_nombre_corto('12345678');          -- "Nombre Paterno"
-- SELECT fn_usuario_nombre_corto('00000000');          -- no existe: devuelve 00000000
-- SELECT * FROM fn_caja_abierta();
-- SELECT * FROM fn_caja_listar(CURRENT_DATE - 30, CURRENT_DATE);
-- SELECT * FROM fn_caja_movimientos(fn_caja_actual());
