-- =====================================================================
-- Anulacion INTERNA de una venta (2026-10-25) - SOLO BASE DE DATOS
-- Requiere: ventas-tablas.sql, sunat-fase0.sql y sunat-fase2.sql ya ejecutados.
--
-- Decisiones (acordadas con el usuario):
--   * Es una anulacion interna: NO se comunica con SUNAT. Solo se puede anular si SUNAT nunca
--     aceptó la boleta (documento_sunat.estado P, R o X, o si no tiene fila: nota de venta).
--   * Estado 'E' (aceptada) o 'T' (en proceso) se rechazan: anularlas exige una baja ante SUNAT
--     (Fase 3 aparte).
--   * Devuelve el stock exacto que desconto la venta (detalle.cantidad) y deja una ENTRADA en
--     movimiento_stock (origen 'ANULACION VENTA', idreferencia = numero legible de la venta).
--   * Guarda estado 'A', fecha, usuario y motivo (columnas que ya existian en la cabecera).
--   * No se borra nada: la venta y su detalle quedan como evidencia.
--
-- Codigo de error (ERRCODE) que el backend captura:
--   U0014 = no se puede anular (el mensaje dice por que)
-- =====================================================================

CREATE OR REPLACE FUNCTION fn_anular_venta(
    p_idventa      BIGINT,
    p_motivo       VARCHAR,
    p_codusuario   VARCHAR,
    p_fecha        TIMESTAMP)
RETURNS TABLE (
    out_idventa  BIGINT,
    out_codigo   CHAR(2),
    out_serie    CHAR(4),
    out_numero   INTEGER,
    out_total    NUMERIC)
LANGUAGE plpgsql
AS $function$
DECLARE
    v_motivo   VARCHAR(250);
    v_venta    RECORD;
    v_sunat    CHAR(1);
    v_ref      VARCHAR(20);
    r          RECORD;
    v_prod     RECORD;
    v_nuevo    INTEGER;
BEGIN
    -- ---- Datos obligatorios --------------------------------------------------------------
    v_motivo := NULLIF(btrim(p_motivo), '');
    IF v_motivo IS NULL THEN
        RAISE EXCEPTION 'Falta el motivo de la anulación' USING ERRCODE = 'U0014';
    END IF;
    IF length(v_motivo) > 250 THEN
        RAISE EXCEPTION 'El motivo de la anulación no puede pasar de 250 caracteres' USING ERRCODE = 'U0014';
    END IF;
    IF NULLIF(btrim(p_codusuario), '') IS NULL THEN
        RAISE EXCEPTION 'Falta el usuario que anula la venta' USING ERRCODE = 'U0014';
    END IF;

    -- ---- La venta (se bloquea para que dos personas no la anulen a la vez) -------------------
    SELECT v.idventa, v.codigo, v.serie, v.numero, v.total, v.estado
      INTO v_venta
      FROM documento_venta_cabecera v
     WHERE v.idventa = p_idventa
       FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La venta no existe' USING ERRCODE = 'U0014';
    END IF;
    IF v_venta.estado = 'A' THEN
        RAISE EXCEPTION 'La venta ya está anulada' USING ERRCODE = 'U0014';
    END IF;

    -- ---- SUNAT: solo si nunca la aceptó ------------------------------------------------------
    SELECT ds.estado INTO v_sunat
      FROM documento_sunat ds
     WHERE ds.idventa = p_idventa
       FOR UPDATE;
    IF v_sunat = 'E' THEN
        RAISE EXCEPTION 'SUNAT ya aceptó este comprobante: no se puede anular solo en el sistema (hay que darlo de baja en SUNAT)'
            USING ERRCODE = 'U0014';
    END IF;
    IF v_sunat = 'T' THEN
        RAISE EXCEPTION 'El comprobante está en un resumen en proceso en SUNAT: espere la respuesta antes de anularlo'
            USING ERRCODE = 'U0014';
    END IF;

    -- ---- Devuelve el stock (orden fijo para evitar bloqueos cruzados con otras ventas) ------
    v_ref := v_venta.serie || '-' || lpad(v_venta.numero::TEXT, 8, '0');

    FOR r IN
        SELECT d.idproducto, d.idcategoria, d.idmaterial, d.idtalla, d.cantidad
          FROM documento_venta_detalle d
         WHERE d.idventa = p_idventa
         ORDER BY d.idproducto, d.idmaterial, d.idtalla
    LOOP
        SELECT COALESCE(p.stock, 0) AS stock
          INTO v_prod
          FROM productos p
         WHERE p.idproducto = r.idproducto AND p.idmaterial = r.idmaterial AND p.idtalla = r.idtalla
           FOR UPDATE;
        IF NOT FOUND THEN
            RAISE EXCEPTION 'No existe el producto % (material %, talla %) para devolver el stock',
                r.idproducto, r.idmaterial, r.idtalla USING ERRCODE = 'U0014';
        END IF;

        UPDATE productos
           SET stock             = v_prod.stock + r.cantidad,
               fechamodificacion = p_fecha,
               codusuario        = p_codusuario
         WHERE idproducto = r.idproducto AND idmaterial = r.idmaterial AND idtalla = r.idtalla
        RETURNING stock INTO v_nuevo;

        INSERT INTO movimiento_stock
            (idproducto, idcategoria, idmaterial, idtalla, tipo, cantidad, origen, idreferencia,
             stockanterior, stockposterior, fecha, codusuario)
        VALUES
            (r.idproducto, r.idcategoria, r.idmaterial, r.idtalla, 'E', r.cantidad, 'ANULACION VENTA', v_ref,
             v_nuevo - r.cantidad, v_nuevo, p_fecha, p_codusuario);
    END LOOP;

    -- ---- Marca la venta como anulada --------------------------------------------------------------
    UPDATE documento_venta_cabecera
       SET estado            = 'A',
           fecha_anulacion   = p_fecha,
           usuario_anulacion = p_codusuario,
           motivo_anulacion  = v_motivo,
           fechamodificacion = p_fecha
     WHERE idventa = p_idventa;

    RETURN QUERY SELECT v_venta.idventa, v_venta.codigo::CHAR(2), v_venta.serie::CHAR(4),
                        v_venta.numero, v_venta.total;
END;
$function$;


-- =====================================================================
-- PRUEBAS (ejecutar cada bloque por separado; terminan en ROLLBACK)
--   SELECT idventa, serie, numero, estado FROM documento_venta_cabecera ORDER BY idventa;
-- =====================================================================
-- BEGIN;
--   SELECT stock FROM productos WHERE idproducto = 'XXXXXXXX';                       -- stock antes
--   SELECT * FROM fn_anular_venta(1, 'Venta de prueba', '12345678', now()::timestamp);
--   SELECT stock FROM productos WHERE idproducto = 'XXXXXXXX';                       -- subio lo vendido
--   SELECT * FROM movimiento_stock ORDER BY idmovimiento DESC LIMIT 2;               -- 'E' / 'ANULACION VENTA' / 'B001-00000001'
--   SELECT estado, motivo_anulacion, usuario_anulacion FROM documento_venta_cabecera WHERE idventa = 1;  -- 'A'
-- ROLLBACK;
--
-- Cada una debe fallar con U0014 (por separado, dentro de BEGIN ... ROLLBACK):
--   * motivo vacio                        -> "Falta el motivo"
--   * venta inexistente (idventa 999999)  -> "La venta no existe"
--   * anular dos veces la misma           -> "La venta ya está anulada"
--   * boleta con documento_sunat 'E'      -> "SUNAT ya aceptó..."   (ej. B001-3)
