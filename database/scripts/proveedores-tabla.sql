-- =====================================================================
-- Tabla proveedores (2026-10-19) - SOLO LA TABLA
-- Version final: sin paterno, materno ni nombre (solo razon social).
-- datetime de SQL Server pasa a timestamp (como en menu y clientes).
--
-- Reglas acordadas:
--   * codproveedor se genera solo: PRV0000001, PRV0000002, ... (secuencia seq_proveedores).
--   * estado: '1' habilitado, '0' deshabilitado (la "eliminacion" es logica).
--   * ruc obligatorio y unico (11 digitos). El proveedor generico "PROVEEDORES VARIOS"
--     usa el RUC '00000000000' y no se edita ni se deshabilita.
--
-- Es seguro ejecutarlo aunque la tabla ya exista (agrega lo que falte).
-- =====================================================================

CREATE TABLE IF NOT EXISTS public.proveedores (
    codproveedor varchar(11)  NOT NULL,
    razonsocial  varchar(100) NULL,
    direccion    varchar(100) NULL,
    ruc          varchar(11)  NULL,
    telefono     varchar(10)  NULL,
    codpersona   char(2)      NULL,
    codlocal     char(2)      NULL,
    correo       varchar(50)  NULL,
    codusuario   varchar(20)  NULL,
    fecreg       timestamp    NULL,
    fecmod       timestamp    NULL,
    CONSTRAINT pk_proveedores PRIMARY KEY (codproveedor)
);

-- Codigo automatico
CREATE SEQUENCE IF NOT EXISTS public.seq_proveedores;

ALTER TABLE public.proveedores
    ALTER COLUMN codproveedor SET DEFAULT ('PRV' || lpad(nextval('public.seq_proveedores')::text, 7, '0'));

-- Estado
ALTER TABLE public.proveedores
    ADD COLUMN IF NOT EXISTS estado char(1) NOT NULL DEFAULT '1';

-- Fechas por defecto
ALTER TABLE public.proveedores ALTER COLUMN fecreg SET DEFAULT CURRENT_TIMESTAMP;
ALTER TABLE public.proveedores ALTER COLUMN fecmod SET DEFAULT CURRENT_TIMESTAMP;

-- RUC obligatorio, de 11 digitos y unico (falla si ya hay filas con ruc NULL)
ALTER TABLE public.proveedores ALTER COLUMN ruc SET NOT NULL;

ALTER TABLE public.proveedores DROP CONSTRAINT IF EXISTS ck_proveedores_estado;
ALTER TABLE public.proveedores ADD CONSTRAINT ck_proveedores_estado CHECK (estado IN ('0', '1'));

ALTER TABLE public.proveedores DROP CONSTRAINT IF EXISTS ck_proveedores_ruc;
ALTER TABLE public.proveedores ADD CONSTRAINT ck_proveedores_ruc CHECK (ruc ~ '^[0-9]{11}$');

ALTER TABLE public.proveedores DROP CONSTRAINT IF EXISTS uq_proveedores_ruc;
ALTER TABLE public.proveedores ADD CONSTRAINT uq_proveedores_ruc UNIQUE (ruc);

-- Busquedas por razon social desde la pagina de proveedores
CREATE INDEX IF NOT EXISTS ix_proveedores_razonsocial ON public.proveedores (razonsocial);


-- ---------------------------------------------------------------------
-- Proveedor generico (compras sin proveedor identificado)
-- ---------------------------------------------------------------------
INSERT INTO public.proveedores (razonsocial, ruc, codusuario)
VALUES ('PROVEEDORES VARIOS', '00000000000', '12345678')
ON CONFLICT (ruc) DO NOTHING;

-- SELECT * FROM proveedores;   -- debe verse PRV0000001 PROVEEDORES VARIOS
