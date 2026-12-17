-- =====================================================================
-- Tipos de pago (medios de pago de la venta) (2026-10-21) - SOLO BASE DE DATOS
--
-- Catalogo simple: Efectivo, Yape, Plin, Tarjeta, Transferencia.
-- * SIN mantenimiento en el front: se administra por SQL (INSERT / UPDATE estado).
-- * Solo lo lee el combo "Tipo de pago" de la pantalla de ventas.
-- * Cuando exista la tabla de ventas, la venta guardara el codigo del tipo de pago.
-- * Estado '1' habilitado / '0' deshabilitado (el combo solo muestra los habilitados).
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) Tabla
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS public.tipo_pago
(
    codigo            char(2)      NOT NULL,
    descripcion       varchar(50)  NOT NULL,
    estado            char(1)      NOT NULL DEFAULT '1',
    codusuario        varchar(20),
    fecharegistro     timestamp    DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion timestamp    DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_tipo_pago PRIMARY KEY (codigo),
    CONSTRAINT ck_tipo_pago_estado CHECK (estado IN ('0', '1')),
    CONSTRAINT ck_tipo_pago_codigo CHECK (codigo ~ '^[0-9A-Z]{2}$')
);

-- No se repite la descripcion (sin mayusculas ni espacios)
CREATE UNIQUE INDEX IF NOT EXISTS ux_tipo_pago_descripcion
    ON public.tipo_pago (upper(btrim(descripcion)));


-- ---------------------------------------------------------------------
-- 2) Datos iniciales (solo si la tabla esta vacia)
-- ---------------------------------------------------------------------
INSERT INTO public.tipo_pago (codigo, descripcion, codusuario)
SELECT v.codigo, v.descripcion, '12345678'
  FROM (VALUES
        ('01', 'EFECTIVO'),
        ('02', 'YAPE'),
        ('03', 'PLIN'),
        ('04', 'TARJETA'),
        ('05', 'TRANSFERENCIA')
       ) AS v(codigo, descripcion)
 WHERE NOT EXISTS (SELECT 1 FROM public.tipo_pago);


-- ---------------------------------------------------------------------
-- 3) sp_tipos_pago_lista: combo de ventas (con TRUE solo los habilitados).
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_tipos_pago_lista(BOOLEAN);

CREATE OR REPLACE FUNCTION sp_tipos_pago_lista(p_solo_habilitados BOOLEAN DEFAULT FALSE)
RETURNS TABLE (
    codigo        VARCHAR,
    descripcion   VARCHAR,
    estado        CHAR(1)
)
LANGUAGE sql
AS $body$
    SELECT t.codigo::VARCHAR,
           t.descripcion::VARCHAR,
           t.estado
      FROM tipo_pago t
     WHERE (NOT p_solo_habilitados OR t.estado = '1')
     ORDER BY t.codigo;
$body$;


-- =====================================================================
-- PRUEBAS
-- =====================================================================
-- SELECT * FROM sp_tipos_pago_lista();        -- 5 filas
-- SELECT * FROM sp_tipos_pago_lista(TRUE);    -- 5 filas (todas habilitadas)
--
-- Para agregar o deshabilitar uno a mano:
-- INSERT INTO tipo_pago (codigo, descripcion, codusuario) VALUES ('06', 'DEPOSITO', '12345678');
-- UPDATE tipo_pago SET estado = '0', fechamodificacion = now() WHERE codigo = '03';
