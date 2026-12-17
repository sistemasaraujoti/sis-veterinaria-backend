-- =====================================================================
-- Tabla clientes (propuesta 2026-10-13) - SOLO LA TABLA
--
-- Personas naturales (DNI, carnet de extranjeria, pasaporte) y empresas (RUC),
-- pensada para la emision de comprobantes electronicos con SUNAT.
--
-- tipodocumento (catalogo 06 de SUNAT):
--   '0' sin documento (cliente generico)   '1' DNI     '4' carnet de extranjeria
--   '6' RUC                                '7' pasaporte  'A' cedula diplomatica
--
-- Nombre:
--   * Persona natural (DNI/CE/pasaporte): nombres + apellidopaterno (+ apellidomaterno).
--   * RUC (empresa o persona con negocio): razonsocial (y opcionalmente nombrecomercial).
--   Los campos que no aplican quedan en NULL.
--
-- Cuando existan comprobantes: copiar documento, nombre y direccion DENTRO del comprobante
-- al emitirlo (no depender solo de esta fila), porque el cliente puede cambiar despues.
-- =====================================================================

CREATE TABLE IF NOT EXISTS public.clientes (
    idcliente           bigint GENERATED ALWAYS AS IDENTITY,
    tipodocumento       char(1)       NOT NULL,
    numerodocumento     varchar(15)   NOT NULL,

    -- Persona natural
    nombres             varchar(100)  NULL,
    apellidopaterno     varchar(60)   NULL,
    apellidomaterno     varchar(60)   NULL,

    -- Empresa / RUC
    razonsocial         varchar(250)  NULL,
    nombrecomercial     varchar(250)  NULL,

    -- Ubicacion y contacto
    direccion           varchar(250)  NULL,
    ubigeo              char(6)       NULL,
    email               varchar(100)  NULL,
    telefono            varchar(20)   NULL,

    -- Datos de la consulta a SUNAT / RENIEC (para mas adelante)
    estadocontribuyente varchar(20)   NULL,   -- p. ej. ACTIVO
    condiciondomicilio  varchar(20)   NULL,   -- p. ej. HABIDO
    fechaconsulta       timestamp     NULL,

    -- Control (igual que las otras tablas)
    estado              char(1)       NOT NULL DEFAULT '1',   -- '1' habilitado, '0' deshabilitado
    codusuario          varchar(20)   NULL,
    fecharegistro       timestamp     NULL DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion   timestamp     NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_clientes PRIMARY KEY (idcliente),

    -- Un documento no se repite
    CONSTRAINT uq_clientes_documento UNIQUE (tipodocumento, numerodocumento),

    CONSTRAINT ck_clientes_estado CHECK (estado IN ('0', '1')),
    CONSTRAINT ck_clientes_tipodoc CHECK (tipodocumento IN ('0', '1', '4', '6', '7', 'A')),

    -- Formato del documento
    CONSTRAINT ck_clientes_dni CHECK (tipodocumento <> '1' OR numerodocumento ~ '^[0-9]{8}$'),
    CONSTRAINT ck_clientes_ruc CHECK (tipodocumento <> '6' OR numerodocumento ~ '^[0-9]{11}$'),

    -- Nombre obligatorio segun el tipo de documento
    CONSTRAINT ck_clientes_nombre_ruc CHECK (
        tipodocumento <> '6' OR (razonsocial IS NOT NULL AND btrim(razonsocial) <> '')),
    CONSTRAINT ck_clientes_nombre_persona CHECK (
        tipodocumento NOT IN ('1', '4', '7', 'A')
        OR (nombres IS NOT NULL AND btrim(nombres) <> ''
            AND apellidopaterno IS NOT NULL AND btrim(apellidopaterno) <> '')),

    CONSTRAINT ck_clientes_ubigeo CHECK (ubigeo IS NULL OR ubigeo ~ '^[0-9]{6}$')
);

-- Busquedas por nombre o razon social desde la pagina de clientes
CREATE INDEX IF NOT EXISTS ix_clientes_apellidos ON public.clientes (apellidopaterno, apellidomaterno, nombres);
CREATE INDEX IF NOT EXISTS ix_clientes_razonsocial ON public.clientes (razonsocial);


-- ---------------------------------------------------------------------
-- Cliente generico para boletas sin datos ("CLIENTES VARIOS")
-- ---------------------------------------------------------------------
INSERT INTO public.clientes (tipodocumento, numerodocumento, razonsocial, codusuario)
VALUES ('0', '00000000', 'CLIENTES VARIOS', '12345678')
ON CONFLICT (tipodocumento, numerodocumento) DO NOTHING;


-- =====================================================================
-- PRUEBAS (dentro de una transaccion que se deshace)
-- =====================================================================
-- BEGIN;
--   INSERT INTO clientes (tipodocumento, numerodocumento, nombres, apellidopaterno, apellidomaterno, codusuario)
--   VALUES ('1', '12345678', 'JUAN', 'ARAUJO', 'PEREZ', '12345678');                       -- ok
--   INSERT INTO clientes (tipodocumento, numerodocumento, razonsocial, direccion, ubigeo, codusuario)
--   VALUES ('6', '20123456789', 'EMPRESA DE PRUEBA S.A.C.', 'AV. LIMA 123', '150101', '12345678');  -- ok
--   SELECT * FROM clientes ORDER BY idcliente;
-- ROLLBACK;
-- -- Cada una de estas debe fallar (ejecutar por separado):
-- -- INSERT INTO clientes (tipodocumento, numerodocumento, nombres, apellidopaterno) VALUES ('1', '123', 'A', 'B');   -- DNI de 3 digitos
-- -- INSERT INTO clientes (tipodocumento, numerodocumento) VALUES ('6', '20123456789');                              -- RUC sin razon social
-- -- INSERT INTO clientes (tipodocumento, numerodocumento, nombres) VALUES ('1', '12345678', 'JUAN');                -- DNI sin apellido paterno
