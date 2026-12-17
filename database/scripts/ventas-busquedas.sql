-- =====================================================================
-- Busquedas para la pantalla de Ventas (2026-10-21) - SOLO BASE DE DATOS
--
-- Antes la pantalla bajaba TODOS los clientes y productos y filtraba en el navegador.
-- Ahora cada busqueda se hace en el servidor y devuelve pocas filas:
--   * sp_cliente_buscar(p_texto, p_limite)  -> clientes habilitados (documento o nombre)
--   * sp_producto_buscar(p_texto, p_limite) -> productos (codigo, descripcion, material o categoria)
--
-- Criterios: sin mayusculas ni tildes (fn_normalizar_texto); el codigo / documento se busca
-- por PREFIJO (usa indice) y los nombres por "contiene" (usa indice trigram si se pudo crear
-- la extension pg_trgm; si no, igual funciona, solo que sin ese indice).
-- Idempotente: se puede ejecutar varias veces.
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1) Texto normalizado (minusculas, sin tildes). IMMUTABLE para poder usarla en indices.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_normalizar_texto(p_texto TEXT)
RETURNS TEXT
LANGUAGE sql
IMMUTABLE
AS $body$
    SELECT translate(lower(btrim(COALESCE(p_texto, ''))), 'áéíóúüñ', 'aeiouun');
$body$;

-- Escapa los comodines de LIKE (barra invertida, % y _) para buscar el texto tal cual.
-- Usa chr(92) (la barra invertida) en vez de un literal con barra, que algunos clientes SQL
-- interpretan mal como comilla escapada.
CREATE OR REPLACE FUNCTION fn_escapar_like(p_texto TEXT)
RETURNS TEXT
LANGUAGE sql
IMMUTABLE
AS $body$
    SELECT replace(replace(replace(p_texto,
                                   chr(92), chr(92) || chr(92)),
                           '%', chr(92) || '%'),
                   '_', chr(92) || '_');
$body$;

-- Texto en el que se busca el nombre de un cliente (razon social o apellidos + nombres).
CREATE OR REPLACE FUNCTION fn_cliente_busqueda(
    p_razonsocial VARCHAR, p_apellidopaterno VARCHAR, p_apellidomaterno VARCHAR, p_nombres VARCHAR)
RETURNS TEXT
LANGUAGE sql
IMMUTABLE
AS $body$
    SELECT fn_normalizar_texto(
        COALESCE(p_razonsocial, '') || ' ' || COALESCE(p_apellidopaterno, '') || ' ' ||
        COALESCE(p_apellidomaterno, '') || ' ' || COALESCE(p_nombres, ''));
$body$;


-- ---------------------------------------------------------------------
-- 2) Indices
-- ---------------------------------------------------------------------
-- Prefijo de documento y de codigo de producto (LIKE 'texto%')
CREATE INDEX IF NOT EXISTS ix_clientes_numerodocumento_prefijo
    ON public.clientes (numerodocumento varchar_pattern_ops);
CREATE INDEX IF NOT EXISTS ix_productos_idproducto_prefijo
    ON public.productos (upper(idproducto) text_pattern_ops);

-- "Contiene" en nombres: trigram (opcional; necesita permiso para crear la extension)
DO $$
BEGIN
    CREATE EXTENSION IF NOT EXISTS pg_trgm;

    CREATE INDEX IF NOT EXISTS ix_clientes_busqueda_trgm
        ON public.clientes USING gin (fn_cliente_busqueda(razonsocial, apellidopaterno, apellidomaterno, nombres) gin_trgm_ops);
    CREATE INDEX IF NOT EXISTS ix_productos_descripcion_trgm
        ON public.productos USING gin (fn_normalizar_texto(descripcion) gin_trgm_ops);
EXCEPTION WHEN OTHERS THEN
    RAISE NOTICE 'No se crearon los indices trigram (%). Las busquedas funcionan igual, solo mas lentas con muchos registros.', SQLERRM;
END
$$;


-- ---------------------------------------------------------------------
-- 3) sp_cliente_buscar: clientes HABILITADOS por documento (prefijo) o nombre (contiene).
--    Misma forma que sp_clientes_lista. Orden: documento exacto, documento que empieza,
--    nombre que empieza, el resto. Maximo p_limite filas (1 a 50, por defecto 10).
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_cliente_buscar(VARCHAR, INTEGER);

CREATE OR REPLACE FUNCTION sp_cliente_buscar(p_texto VARCHAR, p_limite INTEGER DEFAULT 10)
RETURNS TABLE (
    idcliente          BIGINT,
    codigo             VARCHAR,
    tipodocumento      CHAR(1),
    numerodocumento    VARCHAR,
    nombrecompleto     VARCHAR,
    nombres            VARCHAR,
    apellidopaterno    VARCHAR,
    apellidomaterno    VARCHAR,
    razonsocial        VARCHAR,
    nombrecomercial    VARCHAR,
    direccion          VARCHAR,
    ubigeo             CHAR(6),
    email              VARCHAR,
    telefono           VARCHAR,
    estado             CHAR(1)
)
LANGUAGE sql
AS $body$
    SELECT c.idcliente,
           ('CLI' || lpad(c.idcliente::TEXT, 7, '0'))::VARCHAR,
           c.tipodocumento,
           c.numerodocumento::VARCHAR,
           COALESCE(c.razonsocial,
                    btrim(concat_ws(' ', c.apellidopaterno, c.apellidomaterno, c.nombres)))::VARCHAR,
           c.nombres::VARCHAR,
           c.apellidopaterno::VARCHAR,
           c.apellidomaterno::VARCHAR,
           c.razonsocial::VARCHAR,
           c.nombrecomercial::VARCHAR,
           c.direccion::VARCHAR,
           c.ubigeo,
           c.email::VARCHAR,
           c.telefono::VARCHAR,
           c.estado
      FROM clientes c
     WHERE c.estado = '1'
       AND fn_normalizar_texto(p_texto) <> ''
       AND (   c.numerodocumento LIKE fn_escapar_like(upper(btrim(p_texto))) || '%'
            OR fn_cliente_busqueda(c.razonsocial, c.apellidopaterno, c.apellidomaterno, c.nombres)
               LIKE '%' || fn_escapar_like(fn_normalizar_texto(p_texto)) || '%')
     ORDER BY (c.numerodocumento = upper(btrim(p_texto))) DESC,
              (c.numerodocumento LIKE fn_escapar_like(upper(btrim(p_texto))) || '%') DESC,
              (fn_cliente_busqueda(c.razonsocial, c.apellidopaterno, c.apellidomaterno, c.nombres)
                 LIKE fn_escapar_like(fn_normalizar_texto(p_texto)) || '%') DESC,
              c.idcliente
     LIMIT LEAST(GREATEST(COALESCE(p_limite, 10), 1), 50);
$body$;


-- ---------------------------------------------------------------------
-- 4) sp_producto_buscar: una fila por codigo y material (misma forma que sp_lista_producto).
--    Busca por codigo (prefijo) o por descripcion / material / categoria (contiene).
--    Primero se eligen las claves (codigo + material) que coinciden y recien despues se
--    calculan stock y tallas, solo de esas pocas.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS public.sp_producto_buscar(VARCHAR, INTEGER);

CREATE OR REPLACE FUNCTION public.sp_producto_buscar(p_texto VARCHAR, p_limite INTEGER DEFAULT 8)
 RETURNS TABLE(
    out_idproducto            character varying,
    out_descripcion_categoria character varying,
    out_idmaterial            character,
    out_descripcion_material  character varying,
    out_descripcion_producto  character varying,
    out_preciocompra          numeric,
    out_precioventa           numeric,
    out_descripcion_talla     text,
    out_stock                 bigint,
    out_stockminimo           integer)
 LANGUAGE sql
AS $body$
    WITH claves AS (
        SELECT p.idproducto, p.idmaterial
          FROM productos p
         INNER JOIN categorias c ON p.idcategoria = c.idcategoria
          LEFT JOIN materiales m ON p.idmaterial  = m.idmaterial
         WHERE fn_normalizar_texto(p_texto) <> ''
           AND (   upper(p.idproducto) LIKE fn_escapar_like(upper(btrim(p_texto))) || '%'
                -- Cada palabra escrita debe aparecer en categoria, descripcion o material (en cualquier orden):
                -- "polos manga larga color negro" encuentra categoria "polos manga larga" + descripcion "color negro".
                OR NOT EXISTS (
                       SELECT 1
                         FROM regexp_split_to_table(fn_normalizar_texto(p_texto), '\s+') AS w
                        WHERE w <> ''
                          AND fn_normalizar_texto(concat_ws(' ', c.descripcion, p.descripcion, m.descripcion))
                              NOT LIKE '%' || fn_escapar_like(w) || '%'))
         GROUP BY p.idproducto, p.idmaterial
         ORDER BY bool_or(upper(p.idproducto) = upper(btrim(p_texto))) DESC, p.idproducto, p.idmaterial
         LIMIT LEAST(GREATEST(COALESCE(p_limite, 8), 1), 50)
    )
    SELECT
        t1.idproducto,
        t1.descripcion_categoria,
        t1.idmaterial,
        t1.descripcion_material,
        t1.descripcion_producto,
        t1.preciocompra,
        t1.precioventa,
        CASE WHEN t2.stock = 0 THEN 'Sin Stock' ELSE t3.out_descripcion_talla END,
        t2.stock,
        t1.stockminimo
    FROM (
        SELECT DISTINCT ON (p.idproducto, p.idmaterial)
            p.idproducto,
            c.descripcion AS descripcion_categoria,
            p.idmaterial,
            m.descripcion AS descripcion_material,
            p.descripcion AS descripcion_producto,
            p.preciocompra,
            p.precioventa,
            p.stockminimo
        FROM productos p
        INNER JOIN claves k ON k.idproducto = p.idproducto AND k.idmaterial = p.idmaterial
        INNER JOIN categorias c ON p.idcategoria = c.idcategoria
        LEFT JOIN  materiales m ON p.idmaterial  = m.idmaterial
        ORDER BY p.idproducto, p.idmaterial, p.fecharegistro DESC
    ) AS t1
    INNER JOIN (
        SELECT p.idproducto, p.idmaterial, SUM(p.stock) AS stock
        FROM productos p
        INNER JOIN claves k ON k.idproducto = p.idproducto AND k.idmaterial = p.idmaterial
        GROUP BY p.idproducto, p.idmaterial
    ) AS t2 ON t1.idproducto = t2.idproducto AND t1.idmaterial = t2.idmaterial
    INNER JOIN (
        SELECT
            p.idproducto,
            p.idmaterial,
            STRING_AGG(t.descripcion, ',' ORDER BY t.descripcion) AS out_descripcion_talla
        FROM productos p
        INNER JOIN claves k ON k.idproducto = p.idproducto AND k.idmaterial = p.idmaterial
        INNER JOIN tallas t ON p.idtalla = t.idtalla
        WHERE p.stock >= 0
        GROUP BY p.idproducto, p.idmaterial
    ) AS t3 ON t1.idproducto = t3.idproducto AND t1.idmaterial = t3.idmaterial
    ORDER BY (upper(t1.idproducto) = upper(btrim(p_texto))) DESC, t1.idproducto, t1.idmaterial
$body$;


-- =====================================================================
-- PRUEBAS (ejecutar una por una)
-- =====================================================================
-- SELECT * FROM sp_cliente_buscar('4330');            -- documentos que empiezan con 4330
-- SELECT * FROM sp_cliente_buscar('araujo', 5);       -- por apellido (sin importar mayusculas ni tildes)
-- SELECT * FROM sp_cliente_buscar('');                -- vacio: 0 filas
-- SELECT * FROM sp_cliente_buscar('%');               -- el % se trata como texto, no como comodin
--
-- SELECT * FROM sp_producto_buscar('P00');            -- codigos que empiezan con P00 (ajustar a un codigo real)
-- SELECT * FROM sp_producto_buscar('polo', 5);        -- por descripcion, material o categoria
-- SELECT * FROM sp_producto_buscar('polos manga larga color blanco');  -- varias palabras, en cualquier orden
-- SELECT * FROM sp_producto_buscar('');               -- vacio: 0 filas
