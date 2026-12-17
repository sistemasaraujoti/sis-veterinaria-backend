-- =====================================================================
-- SUNAT - Fase 2 (2026-10-23) - SOLO BASE DE DATOS
-- Requiere: sunat-fase0.sql. Es repetible: se puede ejecutar mas de una vez sin dano.
--
-- Las boletas NO se envian una por una: se informan en un Resumen Diario (sendSummary).
-- SUNAT responde con un ticket y luego se consulta (getStatus) para bajar el CDR.
--
-- resumen_sunat.estado:     'T' enviado, con ticket, esperando respuesta de SUNAT
--                           'E' aceptado        'R' rechazado       'X' no se pudo enviar
-- documento_sunat.estado:   'P' pendiente  'T' dentro de un resumen en proceso
--                           'E' aceptado   'R' rechazado   'X' error de envio
--   Las boletas en P, R o X vuelven a entrar en el siguiente resumen que se envie.
--   (SUNAT permite reenviar un resumen rechazado con el mismo nombre de archivo.)
-- =====================================================================

CREATE TABLE IF NOT EXISTS public.resumen_sunat
(
    idresumen         bigserial     NOT NULL,
    fecha_generacion  date          NOT NULL,   -- dia en que se genera (va en el nombre: RUC-RC-AAAAMMDD-N)
    correlativo       integer       NOT NULL,
    fecha_referencia  date          NOT NULL,   -- dia de emision de las boletas que informa
    estado            char(1)       NOT NULL DEFAULT 'X',
    nombre_archivo    varchar(60)   NOT NULL,   -- sin extension
    cantidad          integer       NOT NULL,
    ticket            varchar(40)   NULL,
    xml_firmado       text          NULL,
    cdr_zip           bytea         NULL,
    codigo_respuesta  varchar(10)   NULL,       -- 0 = aceptado
    mensaje_respuesta varchar(500)  NULL,
    fecha_envio       timestamp     NULL,
    fecha_consulta    timestamp     NULL,
    fecharegistro     timestamp     NULL DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion timestamp     NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_resumen_sunat PRIMARY KEY (idresumen),
    CONSTRAINT uq_resumen_sunat UNIQUE (fecha_generacion, correlativo),
    CONSTRAINT ck_rs_estado CHECK (estado IN ('T', 'E', 'R', 'X'))
);

ALTER TABLE public.documento_sunat ADD COLUMN IF NOT EXISTS idresumen bigint NULL;

ALTER TABLE public.documento_sunat DROP CONSTRAINT IF EXISTS fk_ds_resumen;
ALTER TABLE public.documento_sunat ADD CONSTRAINT fk_ds_resumen
    FOREIGN KEY (idresumen) REFERENCES public.resumen_sunat (idresumen);

ALTER TABLE public.documento_sunat DROP CONSTRAINT IF EXISTS ck_ds_estado;
ALTER TABLE public.documento_sunat ADD CONSTRAINT ck_ds_estado CHECK (estado IN ('P', 'T', 'E', 'R', 'X'));

CREATE INDEX IF NOT EXISTS ix_ds_resumen ON public.documento_sunat (idresumen);

-- Verificacion:
-- SELECT * FROM resumen_sunat;
-- SELECT idventa, estado, idresumen, codigo_respuesta, mensaje_respuesta FROM documento_sunat ORDER BY idventa;
