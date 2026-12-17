-- =====================================================================
-- SUNAT - Fase 3.1 (2026-10-27) - BAJA de una boleta ya ACEPTADA - SOLO BASE DE DATOS
-- Requiere: sunat-fase0.sql, sunat-fase2.sql y anular-venta.sql ya ejecutados. Es repetible.
--
-- Flujo: el usuario pide anular una boleta aceptada -> se envia un Resumen Diario con esa boleta
-- como anulada (ConditionCode 3) -> SUNAT da un ticket -> al consultarlo:
--   * aceptada: la venta pasa a Anulada y se devuelve el stock (fn_anular_venta)
--   * rechazada: la boleta sigue aceptada; la baja se puede pedir de nuevo
--
-- resumen_sunat.tipo:            'A' alta (informa boletas)   'B' baja (anula una boleta)
-- documento_sunat.baja_estado:   NULL sin baja   'T' baja en proceso (con ticket)
--                                'E' baja aceptada por SUNAT   'R' baja rechazada
-- El estado de la boleta (documento_sunat.estado) NO cambia: sigue 'E'.
-- El CDR de la baja queda en resumen_sunat.cdr_zip (descarga por el id del resumen de baja).
-- =====================================================================

ALTER TABLE public.resumen_sunat ADD COLUMN IF NOT EXISTS tipo char(1) NOT NULL DEFAULT 'A';

ALTER TABLE public.resumen_sunat DROP CONSTRAINT IF EXISTS ck_rs_tipo;
ALTER TABLE public.resumen_sunat ADD CONSTRAINT ck_rs_tipo CHECK (tipo IN ('A', 'B'));

ALTER TABLE public.documento_sunat ADD COLUMN IF NOT EXISTS baja_estado     char(1)      NULL;
ALTER TABLE public.documento_sunat ADD COLUMN IF NOT EXISTS idresumen_baja  bigint       NULL;
ALTER TABLE public.documento_sunat ADD COLUMN IF NOT EXISTS baja_motivo     varchar(250) NULL;
ALTER TABLE public.documento_sunat ADD COLUMN IF NOT EXISTS baja_usuario    varchar(20)  NULL;
ALTER TABLE public.documento_sunat ADD COLUMN IF NOT EXISTS baja_codigo     varchar(10)  NULL;
ALTER TABLE public.documento_sunat ADD COLUMN IF NOT EXISTS baja_mensaje    varchar(500) NULL;

ALTER TABLE public.documento_sunat DROP CONSTRAINT IF EXISTS ck_ds_baja_estado;
ALTER TABLE public.documento_sunat ADD CONSTRAINT ck_ds_baja_estado CHECK (baja_estado IN ('T', 'E', 'R'));

ALTER TABLE public.documento_sunat DROP CONSTRAINT IF EXISTS fk_ds_resumen_baja;
ALTER TABLE public.documento_sunat ADD CONSTRAINT fk_ds_resumen_baja
    FOREIGN KEY (idresumen_baja) REFERENCES public.resumen_sunat (idresumen);

CREATE INDEX IF NOT EXISTS ix_ds_resumen_baja ON public.documento_sunat (idresumen_baja);


-- ---------------------------------------------------------------------
-- fn_anular_venta: ahora acepta una boleta 'E' SOLO si SUNAT ya aceptó su baja (baja_estado = 'E').
-- El resto queda igual que en anular-venta.sql.
-- ---------------------------------------------------------------------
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
    v_sunat    RECORD;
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

    -- ---- SUNAT: si la aceptó, solo se anula cuando SUNAT ya aceptó la baja ------------------------
    SELECT ds.estado, ds.baja_estado INTO v_sunat
      FROM documento_sunat ds
     WHERE ds.idventa = p_idventa
       FOR UPDATE;
    IF v_sunat.estado = 'E' AND v_sunat.baja_estado IS DISTINCT FROM 'E' THEN
        RAISE EXCEPTION 'SUNAT ya aceptó este comprobante: hay que darlo de baja en SUNAT y esperar que la acepte'
            USING ERRCODE = 'U0014';
    END IF;
    IF v_sunat.estado = 'T' THEN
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

-- Verificacion:
-- SELECT idventa, estado, baja_estado, idresumen_baja, baja_motivo, baja_mensaje FROM documento_sunat ORDER BY idventa;
-- SELECT idresumen, tipo, estado, nombre_archivo, ticket FROM resumen_sunat ORDER BY idresumen;
