select*from menu;
alter table menu 
add constraint pk_menu primary key(codmenu);
select*from usuario;
SELECT * FROM sp_menu_lista();
SELECT * FROM fn_obtener_usuario_por_dni('12345678');

---------------------
create table usuario_perfil
(
codperfil char(2),
codmenu char(3),
estado char(1),
codusuario varchar(20),
codlocal char(2)
);

ALTER TABLE usuario_perfil
  ADD CONSTRAINT pk_usuario_perfil PRIMARY KEY (codusuario, codmenu);

select * from usuario_perfil order by codmenu ;
delete from usuario_perfil ;

insert into usuario_perfil values('01','C01','A','12345678','01') ;

insert into usuario_perfil values('01','C02','A','12345678','01') ;
insert into usuario_perfil values('01','C03','A','12345678','01') ;
insert into usuario_perfil values('01','C04','A','12345678','01') ;
insert into usuario_perfil values('01','C05','A','12345678','01') ;

select*from menu order by codmenu  codmenu where nivel ='1';

insert into menu values('C02','Articulos','2','/app/articulos','12345678',null,CURRENT_TIMESTAMP,CURRENT_TIMESTAMP);
insert into menu values('C03','Categorias','2','/app/categorias','12345678',null,CURRENT_TIMESTAMP,CURRENT_TIMESTAMP);
insert into menu values('C04','Tallas','2','/app/tallas','12345678',null,CURRENT_TIMESTAMP,CURRENT_TIMESTAMP);
insert into menu values('C05','Unidad Medida','2','/app/unidadmedida','12345678',null,CURRENT_TIMESTAMP,CURRENT_TIMESTAMP);
insert into menu values('H02','Entradas/Salidas','2','/app/entradasalida','12345678',null,CURRENT_TIMESTAMP,CURRENT_TIMESTAMP);

update  menu set url='/app/Tallas' where codmenu='C04';
update  menu set url='/app/Unidadmedida' where codmenu='C05';



delete from menu where codmenu not in ('A01','B01','C01','D01','E01','F01','G01','H01','I01','J01');



CREATE OR REPLACE FUNCTION public.sp_menu_lista()
 RETURNS TABLE(codmenu character, nombremenu character varying, nivel character)
 LANGUAGE plpgsql
AS $function$
BEGIN
  RETURN QUERY
  SELECT m.codmenu, m.nombremenu, m.nivel FROM menu m where m.nivel='1' ORDER BY m.codmenu;
END;
$function$
;



select * from usuario_perfil order by codmenu ;

select*from menu;

CREATE OR REPLACE function sp_menu_lista_hijos(p_codusuario varchar(30))
returns table (codmenu CHAR(3), nombremenu VARCHAR(30), nivel CHAR(1), url VARCHAR(50), codusuario varchar(20))
LANGUAGE sql
AS $$
select m.codmenu, m.nombremenu, m.nivel, m.url, up.codusuario  from menu m
left join usuario_perfil up
on m.codmenu=up.codmenu
where up.codusuario =p_codusuario and up.estado='A' order by m.codmenu;
$$;

SELECT * FROM sp_menu_lista_hijos('12345678');

insert into menu values('E02','Empresa','2','/app/configuracion/empresa','12345678',null,CURRENT_TIMESTAMP,CURRENT_TIMESTAMP);
insert into menu values('E03','Comprobantes','2','/app/configuracion/comprobantes','12345678',null,CURRENT_TIMESTAMP,CURRENT_TIMESTAMP);

insert into usuario_perfil values('01','E01','A','12345678','01') ;
insert into usuario_perfil values('01','E02','A','12345678','01') ;
insert into usuario_perfil values('01','E03','A','12345678','01') ;
insert into usuario_perfil values('01','H01','A','12345678','01') ;
insert into usuario_perfil values('01','H02','A','12345678','01') ;


CREATE TABLE categorias
(
    IdCategoria CHAR(3) PRIMARY KEY NOT NULL,
    descripcion VARCHAR(150),
    codusuario VARCHAR(20),
    fecharegistro TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

insert into categorias values ('001','polos','12345678','2026-09-29','2026-09-29');
insert into categorias values ('002','polos manga larga','12345678','2026-09-29','2026-09-29');

select*from categorias ;



CREATE OR REPLACE FUNCTION sp_categoria_lista()
RETURNS TABLE(idcategoria character, descripcion character varying)
LANGUAGE sql
AS $$
    SELECT c.idcategoria, c.descripcion
    FROM categorias c
    ORDER BY c.descripcion;
$$;

SELECT * FROM sp_categoria_lista();



create table tallas
(
	IdTalla char(3) primary key not null,
	descripcion varchar(20),
	codusuario varchar(20),
	fecharegistro TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

insert into tallas values ('001','XS','12345678','2026-09-29','2026-09-29');
insert into tallas values ('002','S','12345678','2026-09-29','2026-09-29');
insert into tallas values ('003','M','12345678','2026-09-29','2026-09-29');
insert into tallas values ('004','L','12345678','2026-09-29','2026-09-29');
insert into tallas values ('005','XL','12345678','2026-09-29','2026-09-29');

select*from tallas;

create or replace function sp_tallas_lista()
returns table(idtalla character, descripcion character varying)
LANGUAGE sql
as $$
	select t.idtalla, t.descripcion 
	from tallas t
	order by t.idtalla;
$$;

select*from sp_tallas_lista();

update categorias set descripcion ='polos manga corta' where  idcategoria='001'

drop table productos
CREATE TABLE productos
(
    IdProducto          VARCHAR(8) NOT NULL,
    IdCategoria         CHAR(3) NOT NULL,
    IdTalla             CHAR(3) NOT NULL,
    Descripcion         VARCHAR(150),
    preciocompra        NUMERIC(12,2) NOT NULL DEFAULT 0 CHECK (preciocompra >= 0),
    precioventa         NUMERIC(12,2) NOT NULL DEFAULT 0 CHECK (precioventa >= 0),
    precioventamayor    NUMERIC(12,2) NOT NULL DEFAULT 0 CHECK (precioventamayor >= 0),
    precioventaoferta   NUMERIC(12,2) NOT NULL DEFAULT 0 CHECK (precioventaoferta >= 0),
    fechaRegistro       TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    fechamodificacion   TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    estado              BOOLEAN DEFAULT TRUE,
    codusuario          VARCHAR(20),
    stock               INT DEFAULT 0 CHECK (stock >= 0),
    stockMinimo         INT DEFAULT 0 CHECK (stockMinimo >= 0), -- <--- Se agregó la coma aquí
    
    CONSTRAINT pk_productos PRIMARY KEY (IdProducto, IdCategoria, IdTalla)
);


select*from productos


/*
 IdCategoria
 IdTalla
 Descripcion
 * */


CREATE OR REPLACE FUNCTION fn_insertar_producto(
    p_IdProducto         VARCHAR(8),
    p_IdCategoria        CHAR(3),
    p_IdTalla            CHAR(3),
    p_Descripcion        VARCHAR(150),
    p_preciocompra       NUMERIC(12,2),
    p_precioventa        NUMERIC(12,2),
    p_precioventamayor   NUMERIC(12,2),
    p_precioventaoferta  NUMERIC(12,2),
    p_fechaRegistro      TIMESTAMP WITH TIME ZONE,  -- Cambiado aquí
    p_fechamodificacion  TIMESTAMP WITH TIME ZONE,  -- Cambiado aquí
    p_estado             BOOLEAN,
    p_codusuario         VARCHAR(20),
    p_stock              INT,
    p_stockMinimo        INT
) RETURNS VOID 
LANGUAGE plpgsql
AS $$
BEGIN
    INSERT INTO productos (
        IdProducto, IdCategoria, IdTalla, Descripcion, 
        preciocompra, precioventa, precioventamayor, precioventaoferta, 
        fechaRegistro, fechamodificacion, estado, codusuario, 
        stock, stockMinimo
    ) VALUES (
        p_IdProducto, p_IdCategoria, p_IdTalla, p_Descripcion, 
        p_preciocompra, p_precioventa, p_precioventamayor, p_precioventaoferta, 
        p_fechaRegistro, p_fechamodificacion, p_estado, p_codusuario, 
        p_stock, p_stockMinimo
    );
END;
$$;


SELECT fn_insertar_producto(
    'P002', 'CAT', 'T02', 'Pantalón Jeans', 
    25.00, 50.00, 45.00, 40.00, 
    NOW(), NOW(), TRUE, 'USUARIO02', 
    50, 5
);


select*from productos

truncate table productos

DROP FUNCTION public.fn_insertar_producto(
    character varying, character, character, character varying,
    numeric, numeric, numeric, numeric,
    timestamp with time zone, timestamp with time zone,
    boolean, character varying, integer, integer);



-- DROP FUNCTION public.fn_insertar_producto(varchar, bpchar, bpchar, varchar, numeric, numeric, numeric, numeric, timestamp, timestamp, bool, varchar, int4, int4);

CREATE OR REPLACE FUNCTION public.fn_insertar_producto(p_idproducto character varying, p_idcategoria character, p_idtalla character, p_descripcion character varying, p_preciocompra numeric, p_precioventa numeric, p_precioventamayor numeric, p_precioventaoferta numeric, p_fecharegistro timestamp without time zone, p_fechamodificacion timestamp without time zone, p_estado boolean, p_codusuario character varying, p_stock integer, p_stockminimo integer)
 RETURNS void
 LANGUAGE plpgsql
AS $function$
BEGIN
    INSERT INTO productos (
        IdProducto, IdCategoria, IdTalla, Descripcion, 
        preciocompra, precioventa, precioventamayor, precioventaoferta, 
        fechaRegistro, fechamodificacion, estado, codusuario, 
        stock, stockMinimo
    ) VALUES (
        p_IdProducto, p_IdCategoria, p_IdTalla, p_Descripcion, 
        p_preciocompra, p_precioventa, p_precioventamayor, p_precioventaoferta, 
        p_fechaRegistro, p_fechamodificacion, p_estado, p_codusuario, 
        p_stock, p_stockMinimo
    );
END;
$function$
;




UPDATE productos
SET fecharegistro = fecharegistro - interval '5 hours',
    fechamodificacion = fechamodificacion - interval '5 hours';

ALTER DATABASE ventasalmacen SET timezone = 'America/Lima';

select*from categorias 
select*from productos


select distinct on (p.idproducto)  p.idproducto,c.descripcion,p.descripcion, p.preciocompra, p.precioventa, p.stock, p.stockminimo 
from productos p
inner join categorias c
on p.idcategoria = c.idcategoria order by p.idproducto , p.fecharegistro


select  p.idproducto,c.descripcion,p.descripcion, p.preciocompra, p.precioventa, p.stock, p.stockminimo 
from productos p
inner join categorias c
on p.idcategoria = c.idcategoria order by p.idproducto , p.fecharegistro

DROP FUNCTION SP_LISTA_PRODUCTO()

CREATE OR REPLACE FUNCTION PUBLIC.SP_LISTA_PRODUCTO()
RETURNS TABLE(
    out_idproducto character varying,
    out_descripcion_categoria character varying,
    out_descripcion_producto character varying,
    out_preciocompra numeric,
    out_precioventa numeric,
    out_descripcion_talla TEXT,
    out_stock bigint,
    out_stockminimo integer
)
LANGUAGE plpgsql
AS $function$
BEGIN
    RETURN QUERY
    SELECT 
        t1.idproducto,
        t1.descripcion_categoria,
        t1.descripcion_producto,
        t1.preciocompra, 
        t1.precioventa,
        t3.out_descripcion_talla,
        t2.stock,
        t1.stockminimo
    FROM (
        SELECT DISTINCT ON (p.idproducto)  
            p.idproducto,
            c.descripcion AS descripcion_categoria,
            p.descripcion AS descripcion_producto,
            p.preciocompra, 
            p.precioventa, 
            p.stock, 
            p.stockminimo 
        FROM productos p
        INNER JOIN categorias c ON p.idcategoria = c.idcategoria 
        ORDER BY p.idproducto, p.fecharegistro DESC
    ) AS t1
    INNER JOIN (
        SELECT idproducto, SUM(stock) AS stock 
        FROM productos 
        GROUP BY idproducto
    ) AS t2 ON t1.idproducto = t2.idproducto
    INNER JOIN (
        SELECT 
            p.idproducto,
            STRING_AGG(t.descripcion, ',' ORDER BY t.descripcion) AS out_descripcion_talla
        FROM productos p
        INNER JOIN tallas t ON p.idtalla = t.idtalla
        WHERE p.stock >= 0
        GROUP BY p.idproducto
    ) AS t3 ON t1.idproducto = t3.idproducto;  -- ✅ AQUÍ falta el punto y coma
END;
$function$;

SELECT * FROM SP_LISTA_PRODUCTO();


select*from tallas

select p.idproducto,p.descripcion as out_descripcion_producto, t.descripcion as out_descripcion_talla,p.stock from productos p 
inner join tallas t
on p.idtalla = t.idtalla 
where p.idproducto='B00EE08Y'

DROP FUNCTION IF EXISTS SP_LISTA_PRODUCTO_DETALLE(VARCHAR);

CREATE OR REPLACE FUNCTION SP_LISTA_PRODUCTO_DETALLE(p_idproducto VARCHAR(8))
RETURNS TABLE (
    idproducto VARCHAR(8),
    out_descripcion_producto VARCHAR,
    out_descripcion_talla VARCHAR,
    stock INTEGER,
    idcategoria CHAR(3),
    idtalla CHAR(3),
    preciocompra NUMERIC(12,2),
    precioventa NUMERIC(12,2),
    precioventamayor NUMERIC(12,2),
    precioventaoferta NUMERIC(12,2),
    stockminimo INTEGER
) 
AS $$
BEGIN
    RETURN QUERY
    SELECT 
        p.idproducto,
        p.descripcion AS out_descripcion_producto,
        t.descripcion AS out_descripcion_talla,
        p.stock, 
        p.idcategoria,
        p.idtalla,
        p.preciocompra,
        p.precioventa,
        p.precioventamayor,
        p.precioventaoferta,       
        p.stockminimo
        
    FROM productos p
    INNER JOIN tallas t ON p.idtalla = t.idtalla
    INNER JOIN categorias c ON p.IdCategoria = c.IdCategoria
    WHERE p.idproducto = p_idproducto;
END;
$$ LANGUAGE plpgsql;


SELECT * FROM SP_LISTA_PRODUCTO_DETALLE('B00EE08Y');




 SELECT 
        p.idproducto,
        p.descripcion AS out_descripcion_producto,
        t.descripcion AS out_descripcion_talla,
        p.stock, p.idcategoria,
        p.preciocompra,
        p.precioventa,
        p.precioventamayor,
        p.precioventaoferta,
        p.stock,
        p.stockminimo
    FROM productos p
    INNER JOIN tallas t ON p.idtalla = t.idtalla
    INNER JOIN categorias c ON p.IdCategoria = c.IdCategoria
    WHERE p.idproducto = 'DD6ONEIJ';


select*from productos


----------------------------------------------------------------------------------------------------------------

CREATE OR REPLACE FUNCTION fn_actualizar_producto(
    p_idproducto                   VARCHAR(8),
    p_idcategoria                  CHAR(3),
    p_idtalla                      CHAR(3),
    p_descripcion                  VARCHAR(150),
    p_preciocompra                 NUMERIC(12,2),
    p_precioventa                  NUMERIC(12,2),
    p_precioventamayor             NUMERIC(12,2),
    p_precioventaoferta            NUMERIC(12,2),
    p_stock                        INTEGER,
    p_stockminimo                  INTEGER,
    p_actualizar_descripcion_todas BOOLEAN,
    p_fechamodificacion            TIMESTAMP,
    p_codusuario                   VARCHAR(20)
)
RETURNS INTEGER
AS $$
DECLARE
    v_filas INTEGER;
BEGIN
    -- 1) Solo la fila exacta (código + categoría + talla): precios, stock y mínimo.
    UPDATE productos
       SET preciocompra      = p_preciocompra,
           precioventa       = p_precioventa,
           precioventamayor  = p_precioventamayor,
           precioventaoferta = p_precioventaoferta,
           stock             = p_stock,
           stockminimo       = p_stockminimo,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idproducto  = p_idproducto
       AND idcategoria = p_idcategoria
       AND idtalla     = p_idtalla;

    GET DIAGNOSTICS v_filas = ROW_COUNT;

    -- Si la fila no existe, no se toca nada más.
    IF v_filas = 0 THEN
        RETURN 0;
    END IF;

    -- 2) Solo si la descripción cambió: se aplica a todas las tallas del código.
    IF p_actualizar_descripcion_todas THEN
        UPDATE productos
           SET descripcion       = p_descripcion,
               fechamodificacion = p_fechamodificacion,
               codusuario        = p_codusuario
         WHERE idproducto  = p_idproducto
           AND idcategoria = p_idcategoria;
    END IF;

    RETURN v_filas;
END;
$$ LANGUAGE plpgsql;

-----------------------------------------------------------

-- DROP FUNCTION public.sp_lista_producto();

CREATE OR REPLACE FUNCTION public.sp_lista_producto()
 RETURNS TABLE(out_idproducto character varying, out_descripcion_categoria character varying, out_descripcion_producto character varying, out_preciocompra numeric, out_precioventa numeric, out_descripcion_talla text, out_stock bigint, out_stockminimo integer)
 LANGUAGE plpgsql
AS $function$
BEGIN
    RETURN QUERY
    SELECT 
        t1.idproducto,
        t1.descripcion_categoria,
        t1.descripcion_producto,
        t1.preciocompra, 
        t1.precioventa,
       case when t2.stock=0 then 'Sin Stock' else t3.out_descripcion_talla end as out_descripcion_talla ,
        t2.stock,
        t1.stockminimo
    FROM (
        SELECT DISTINCT ON (p.idproducto)  
            p.idproducto,
            c.descripcion AS descripcion_categoria,
            p.descripcion AS descripcion_producto,
            p.preciocompra, 
            p.precioventa, 
            p.stock, 
            p.stockminimo 
        FROM productos p
        INNER JOIN categorias c ON p.idcategoria = c.idcategoria 
        ORDER BY p.idproducto, p.fecharegistro DESC
    ) AS t1
    INNER JOIN (
        SELECT idproducto, SUM(stock) AS stock 
        FROM productos 
        GROUP BY idproducto
    ) AS t2 ON t1.idproducto = t2.idproducto
    INNER JOIN (
        SELECT 
            p.idproducto,
            STRING_AGG(t.descripcion, ',' ORDER BY t.descripcion) AS out_descripcion_talla
        FROM productos p
        INNER JOIN tallas t ON p.idtalla = t.idtalla
        WHERE p.stock >= 0
        GROUP BY p.idproducto
    ) AS t3 ON t1.idproducto = t3.idproducto;  -- ✅ AQUÍ falta el punto y coma
END;
$function$
;

SELECT * FROM public.sp_lista_producto();

--DROP FUNCTION PUBLIC.SP_TALLAS_POR_PRODUCTO
create or replace function PUBLIC.SP_TALLAS_POR_PRODUCTO(p_idproducto VARCHAR(8))
returns table (
idproducto character varying,
idtalla character,
out_descripcion_talla character varying(20),
stock int
)
as $$
begin
	RETURN QUERY
	select 
	p.idproducto, 
	p.idtalla , 
	t.descripcion as out_descripcion_talla,
	p.stock
	from productos p 
	inner join tallas t
	on p.idtalla=t.idtalla
	where p.idproducto=p_idproducto 
	order by p.idtalla;
end;
$$ language PLPGSQL;


select*from PUBLIC.SP_TALLAS_POR_PRODUCTO('FX0F4G50')


CREATE OR REPLACE FUNCTION fn_ajustar_stock(
    p_idproducto        VARCHAR(8),
    p_idtalla           CHAR(3),
    p_cantidad          INTEGER,
    p_operacion         CHAR(1),      -- 'A' = aumentar, 'D' = disminuir
    p_fechamodificacion TIMESTAMP,
    p_codusuario        VARCHAR(20)
)
RETURNS INTEGER
AS $$
DECLARE
    v_delta      INTEGER;
    v_nuevostock INTEGER;
BEGIN
    IF p_cantidad IS NULL OR p_cantidad <= 0 THEN
        RETURN -3;  -- cantidad inválida
    END IF;

    IF p_operacion = 'A' THEN
        v_delta := p_cantidad;
    ELSIF p_operacion = 'D' THEN
        v_delta := -p_cantidad;
    ELSE
        RETURN -4;  -- operación inválida
    END IF;

    -- El cambio se hace en el propio UPDATE (sin leer antes), y nunca deja el stock negativo.
    UPDATE productos
       SET stock             = COALESCE(stock, 0) + v_delta,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idproducto = p_idproducto
       AND idtalla    = p_idtalla
       AND COALESCE(stock, 0) + v_delta >= 0
    RETURNING stock INTO v_nuevostock;

    IF FOUND THEN
        RETURN v_nuevostock;  -- ok: nuevo stock de esa talla
    END IF;

    -- No se actualizó: o no existe la fila, o no alcanza el stock.
    IF EXISTS (SELECT 1 FROM productos WHERE idproducto = p_idproducto AND idtalla = p_idtalla) THEN
        RETURN -2;  -- stock insuficiente
    END IF;

    RETURN -1;      -- no existe ese producto/talla
END;
$$ LANGUAGE plpgsql;



select*from productos


CREATE TABLE public.producto_foto (
    idproducto        varchar(8)  NOT NULL,
    foto              bytea       NOT NULL,
    tipocontenido     varchar(50) NOT NULL,   -- 'image/jpeg', 'image/png', 'image/webp'
    fechamodificacion timestamp   NULL,
    codusuario        varchar(20) NULL,
    CONSTRAINT pk_producto_foto PRIMARY KEY (idproducto)
);

--2. Función para guardar o reemplazar la foto
CREATE OR REPLACE FUNCTION fn_guardar_foto_producto(
    p_idproducto        VARCHAR(8),
    p_foto              BYTEA,
    p_tipocontenido     VARCHAR(50),
    p_fechamodificacion TIMESTAMP,
    p_codusuario        VARCHAR(20)
)
RETURNS INTEGER
AS $$
BEGIN
    -- El producto debe existir (la tabla productos tiene una fila por talla; basta con una).
    IF NOT EXISTS (SELECT 1 FROM productos WHERE idproducto = p_idproducto) THEN
        RETURN -1;  -- no existe el producto
    END IF;

    IF p_foto IS NULL OR length(p_foto) = 0 THEN
        RETURN -2;  -- imagen vacía
    END IF;

    INSERT INTO producto_foto (idproducto, foto, tipocontenido, fechamodificacion, codusuario)
    VALUES (p_idproducto, p_foto, p_tipocontenido, p_fechamodificacion, p_codusuario)
    ON CONFLICT (idproducto) DO UPDATE
       SET foto              = EXCLUDED.foto,
           tipocontenido     = EXCLUDED.tipocontenido,
           fechamodificacion = EXCLUDED.fechamodificacion,
           codusuario        = EXCLUDED.codusuario;

    RETURN 1;       -- ok
END;
$$ LANGUAGE plpgsql;


--3. Función para leer la foto
CREATE OR REPLACE FUNCTION fn_obtener_foto_producto(p_idproducto VARCHAR(8))
RETURNS TABLE (
    out_foto          BYTEA,
    out_tipocontenido VARCHAR
)
AS $$
BEGIN
    RETURN QUERY
    SELECT f.foto, f.tipocontenido
      FROM producto_foto f
     WHERE f.idproducto = p_idproducto;
END;
$$ LANGUAGE plpgsql;



SELECT fn_guardar_foto_producto('DD6ONEIJ', '\xDEADBEEF'::bytea, 'image/png', now()::timestamp, 'test')



SELECT * FROM fn_obtener_foto_producto('DD6ONEIJ');




select*from producto_foto
truncate table producto_foto




select m.codmenu, m.nombremenu, m.nivel, m.url, up.codusuario  from menu m
left join usuario_perfil up
on m.codmenu=up.codmenu
where up.codusuario ='12345678' and up.estado='A' order by m.codmenu;


select*from usuario_perfil

CREATE TABLE public.movimiento_stock (
    idmovimiento   bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    idproducto     varchar(8)  NOT NULL,
    idcategoria    bpchar(3)   NOT NULL,
    idtalla        bpchar(3)   NOT NULL,
    tipo           char(1)     NOT NULL CHECK (tipo IN ('E', 'S')),   -- E = entrada, S = salida
    cantidad       integer     NOT NULL CHECK (cantidad > 0),
    origen         varchar(20) NOT NULL,   -- 'STOCK INICIAL', 'AJUSTE', 'COMPRA', 'VENTA'...
    idreferencia   varchar(20) NULL,       -- nº de compra o venta (vacío en ajustes manuales)
    stockanterior  integer     NOT NULL,
    stockposterior integer     NOT NULL,
    fecha          timestamp   NOT NULL DEFAULT CURRENT_TIMESTAMP,
    codusuario     varchar(20) NULL
);

CREATE INDEX ix_movimiento_stock_fecha    ON movimiento_stock (fecha);
CREATE INDEX ix_movimiento_stock_producto ON movimiento_stock (idproducto, fecha);

select*from movimiento_stock

INSERT INTO movimiento_stock
    (idproducto, idcategoria, idtalla, tipo, cantidad, origen, stockanterior, stockposterior, fecha, codusuario)
SELECT idproducto, idcategoria, idtalla, 'E', stock, 'STOCK INICIAL', 0, stock,
       COALESCE(fecharegistro, CURRENT_TIMESTAMP), codusuario
  FROM productos
 WHERE COALESCE(stock, 0) > 0;




select*from productos

DROP FUNCTION IF EXISTS fn_ajustar_stock(VARCHAR, CHAR, INTEGER, CHAR, TIMESTAMP, VARCHAR);

CREATE OR REPLACE FUNCTION fn_ajustar_stock(
    p_idproducto        VARCHAR(8),
    p_idtalla           CHAR(3),
    p_cantidad          INTEGER,
    p_operacion         CHAR(1),          -- 'A' = aumentar, 'D' = disminuir
    p_fechamodificacion TIMESTAMP,
    p_codusuario        VARCHAR(20),
    p_origen            VARCHAR(20) DEFAULT 'AJUSTE',
    p_idreferencia      VARCHAR(20) DEFAULT NULL
)
RETURNS INTEGER
AS $$
DECLARE
    v_delta       INTEGER;
    v_nuevostock  INTEGER;
    v_idcategoria CHAR(3);
BEGIN
    IF p_cantidad IS NULL OR p_cantidad <= 0 THEN
        RETURN -3;  -- cantidad inválida
    END IF;

    IF p_operacion = 'A' THEN
        v_delta := p_cantidad;
    ELSIF p_operacion = 'D' THEN
        v_delta := -p_cantidad;
    ELSE
        RETURN -4;  -- operación inválida
    END IF;

    UPDATE productos
       SET stock             = COALESCE(stock, 0) + v_delta,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idproducto = p_idproducto
       AND idtalla    = p_idtalla
       AND COALESCE(stock, 0) + v_delta >= 0
    RETURNING stock, idcategoria INTO v_nuevostock, v_idcategoria;

    IF FOUND THEN
        -- Mismo bloque = misma transacción: el stock y su movimiento cambian juntos.
        INSERT INTO movimiento_stock
            (idproducto, idcategoria, idtalla, tipo, cantidad, origen, idreferencia,
             stockanterior, stockposterior, fecha, codusuario)
        VALUES
            (p_idproducto, v_idcategoria, p_idtalla,
             CASE WHEN p_operacion = 'A' THEN 'E' ELSE 'S' END,
             p_cantidad, p_origen, p_idreferencia,
             v_nuevostock - v_delta, v_nuevostock, p_fechamodificacion, p_codusuario);

        RETURN v_nuevostock;
    END IF;

    IF EXISTS (SELECT 1 FROM productos WHERE idproducto = p_idproducto AND idtalla = p_idtalla) THEN
        RETURN -2;  -- stock insuficiente
    END IF;

    RETURN -1;      -- no existe ese producto/talla
END;
$$ LANGUAGE plpgsql;

-------------------------------------------------------------------
CREATE OR REPLACE FUNCTION sp_lista_entradas_salidas(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    out_idproducto  VARCHAR,
    out_descripcion VARCHAR,
    out_ingresos    BIGINT,
    out_salidas     BIGINT,
    out_stock       BIGINT
)
AS $$
BEGIN
    RETURN QUERY
    SELECT p.idproducto,
           MAX(p.descripcion)::VARCHAR,
           COALESCE(m.ingresos, 0),
           COALESCE(m.salidas, 0),
           SUM(COALESCE(p.stock, 0))
      FROM productos p
      LEFT JOIN (
            SELECT mv.idproducto,
                   SUM(CASE WHEN mv.tipo = 'E' THEN mv.cantidad ELSE 0 END) AS ingresos,
                   SUM(CASE WHEN mv.tipo = 'S' THEN mv.cantidad ELSE 0 END) AS salidas
              FROM movimiento_stock mv
             WHERE mv.fecha >= p_desde
               AND mv.fecha <  (p_hasta + 1)       -- el día "hasta" entra completo
             GROUP BY mv.idproducto
      ) m ON m.idproducto = p.idproducto
     GROUP BY p.idproducto, m.ingresos, m.salidas
     ORDER BY p.idproducto;
END;
$$ LANGUAGE plpgsql;





SELECT * FROM sp_lista_entradas_salidas(CURRENT_DATE - 30, CURRENT_DATE);
SELECT * FROM movimiento_stock ORDER BY idmovimiento DESC LIMIT 5;

----------------------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION public.fn_insertar_producto(p_idproducto character varying, p_idcategoria character, p_idtalla character, p_descripcion character varying, p_preciocompra numeric, p_precioventa numeric, p_precioventamayor numeric, p_precioventaoferta numeric, p_fecharegistro timestamp without time zone, p_fechamodificacion timestamp without time zone, p_estado boolean, p_codusuario character varying, p_stock integer, p_stockminimo integer)
 RETURNS void
 LANGUAGE plpgsql
AS $function$
BEGIN
    INSERT INTO productos (
        IdProducto, IdCategoria, IdTalla, Descripcion,
        preciocompra, precioventa, precioventamayor, precioventaoferta,
        fechaRegistro, fechamodificacion, estado, codusuario,
        stock, stockMinimo
    ) VALUES (
        p_IdProducto, p_IdCategoria, p_IdTalla, p_Descripcion,
        p_preciocompra, p_precioventa, p_precioventamayor, p_precioventaoferta,
        p_fechaRegistro, p_fechamodificacion, p_estado, p_codusuario,
        p_stock, p_stockMinimo
    );

    -- El stock con el que nace la talla es una entrada de origen STOCK INICIAL.
    IF COALESCE(p_stock, 0) > 0 THEN
        INSERT INTO movimiento_stock
            (idproducto, idcategoria, idtalla, tipo, cantidad, origen,
             stockanterior, stockposterior, fecha, codusuario)
        VALUES
            (p_idproducto, p_idcategoria, p_idtalla, 'E', p_stock, 'STOCK INICIAL',
             0, p_stock, p_fecharegistro, p_codusuario);
    END IF;
END;
$function$;



CREATE OR REPLACE FUNCTION public.fn_actualizar_producto(p_idproducto character varying, p_idcategoria character, p_idtalla character, p_descripcion character varying, p_preciocompra numeric, p_precioventa numeric, p_precioventamayor numeric, p_precioventaoferta numeric, p_stock integer, p_stockminimo integer, p_actualizar_descripcion_todas boolean, p_fechamodificacion timestamp without time zone, p_codusuario character varying)
 RETURNS integer
 LANGUAGE plpgsql
AS $function$
DECLARE
    v_stockanterior INTEGER;
    v_diferencia    INTEGER;
BEGIN
    -- Se lee el stock actual y se bloquea la fila hasta terminar (evita pisarse con otra operación).
    SELECT COALESCE(stock, 0)
      INTO v_stockanterior
      FROM productos
     WHERE idproducto  = p_idproducto
       AND idcategoria = p_idcategoria
       AND idtalla     = p_idtalla
       FOR UPDATE;

    -- Si la fila no existe, no se toca nada.
    IF NOT FOUND THEN
        RETURN 0;
    END IF;

    -- 1) Solo la fila exacta (código + categoría + talla): precios, stock y mínimo.
    UPDATE productos
       SET preciocompra      = p_preciocompra,
           precioventa       = p_precioventa,
           precioventamayor  = p_precioventamayor,
           precioventaoferta = p_precioventaoferta,
           stock             = p_stock,
           stockminimo       = p_stockminimo,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idproducto  = p_idproducto
       AND idcategoria = p_idcategoria
       AND idtalla     = p_idtalla;

    -- 2) Si el stock cambió, la diferencia queda registrada como un ajuste.
    v_diferencia := COALESCE(p_stock, 0) - v_stockanterior;
    IF v_diferencia <> 0 THEN
        INSERT INTO movimiento_stock
            (idproducto, idcategoria, idtalla, tipo, cantidad, origen,
             stockanterior, stockposterior, fecha, codusuario)
        VALUES
            (p_idproducto, p_idcategoria, p_idtalla,
             CASE WHEN v_diferencia > 0 THEN 'E' ELSE 'S' END,
             ABS(v_diferencia), 'AJUSTE',
             v_stockanterior, COALESCE(p_stock, 0), p_fechamodificacion, p_codusuario);
    END IF;

    -- 3) Solo si la descripción cambió: se aplica a todas las tallas del código.
    IF p_actualizar_descripcion_todas THEN
        UPDATE productos
           SET descripcion       = p_descripcion,
               fechamodificacion = p_fechamodificacion,
               codusuario        = p_codusuario
         WHERE idproducto  = p_idproducto
           AND idcategoria = p_idcategoria;
    END IF;

    RETURN 1;
END;
$function$;


SELECT * FROM movimiento_stock ORDER BY idmovimiento DESC LIMIT 3;
SELECT * FROM movimiento_stock ORDER BY idmovimiento DESC LIMIT 3;



select*from productos where idproducto='62RK0BW4'


--detalle de inventario
CREATE OR REPLACE FUNCTION sp_movimientos_por_producto(
    p_idproducto VARCHAR(8),
    p_desde      DATE,
    p_hasta      DATE
)
RETURNS TABLE (
    out_idproducto  VARCHAR,
    out_categoria   VARCHAR,
    out_talla       VARCHAR,
    out_comprobante VARCHAR,
    out_concepto    VARCHAR,
    out_fecha       TIMESTAMP,
    out_ingresos    INTEGER,
    out_salidas     INTEGER
)
AS $$
BEGIN
    RETURN QUERY
    SELECT m.idproducto,
           c.descripcion,
           t.descripcion,
           m.idreferencia,
           m.origen,
           m.fecha,
           CASE WHEN m.tipo = 'E' THEN m.cantidad ELSE 0 END,
           CASE WHEN m.tipo = 'S' THEN m.cantidad ELSE 0 END
      FROM movimiento_stock m
      LEFT JOIN categorias c ON c.idcategoria = m.idcategoria
      LEFT JOIN tallas     t ON t.idtalla     = m.idtalla
     WHERE m.idproducto = p_idproducto
       AND m.fecha >= p_desde
       AND m.fecha <  (p_hasta + 1)
     ORDER BY m.fecha, m.idmovimiento;
END;
$$ LANGUAGE plpgsql;




select*from movimiento_stock




DROP FUNCTION IF EXISTS sp_lista_entradas_salidas(DATE, DATE);


CREATE OR REPLACE FUNCTION sp_lista_entradas_salidas(p_desde DATE, p_hasta DATE)
RETURNS TABLE (
    out_idproducto  VARCHAR,
    out_categoria   VARCHAR,
    out_descripcion VARCHAR,
    out_ingresos    BIGINT,
    out_salidas     BIGINT,
    out_stock       BIGINT
)
LANGUAGE sql
AS $body$
    SELECT p.idproducto,
           MAX(c.descripcion)::VARCHAR,
           MAX(p.descripcion)::VARCHAR,
           COALESCE(m.ingresos, 0),
           COALESCE(m.salidas, 0),
           SUM(COALESCE(p.stock, 0))
      FROM productos p
      LEFT JOIN categorias c ON c.idcategoria = p.idcategoria
      LEFT JOIN (
            SELECT mv.idproducto,
                   SUM(CASE WHEN mv.tipo = 'E' THEN mv.cantidad ELSE 0 END) AS ingresos,
                   SUM(CASE WHEN mv.tipo = 'S' THEN mv.cantidad ELSE 0 END) AS salidas
              FROM movimiento_stock mv
             WHERE mv.fecha >= p_desde
               AND mv.fecha <  (p_hasta + 1)
             GROUP BY mv.idproducto
      ) m ON m.idproducto = p.idproducto
     GROUP BY p.idproducto, m.ingresos, m.salidas
     ORDER BY p.idproducto
$body$;

SELECT * FROM sp_lista_entradas_salidas(CURRENT_DATE - 30, CURRENT_DATE);


create table materiales
(
idmaterial char(3),
descripcion varchar(150),
codusuario varchar(20) NULL,
fecharegistro timestamp DEFAULT CURRENT_TIMESTAMP NULL,
fechamodificacion timestamp DEFAULT CURRENT_TIMESTAMP NULL,
CONSTRAINT materiales_pkey PRIMARY KEY (idmaterial)
);




/*
 public.movimiento_stock
 public.productos
  */

truncate table materiales
INSERT INTO materiales (idmaterial, descripcion,codusuario) VALUES
    ('001', '20 al 1','12345678'),
    ('002', '24 al 1','12345678'),
    ('003', '30 al 1','12345678'),
    ('004', '40 al 1','12345678');

select*from materiales


truncate table productos
truncate table movimiento_stock


ALTER TABLE productos ADD COLUMN idmaterial bpchar(3) NOT NULL;
ALTER TABLE productos DROP CONSTRAINT pk_productos;
ALTER TABLE productos ADD CONSTRAINT pk_productos PRIMARY KEY (idproducto, idcategoria, idmaterial, idtalla);

ALTER TABLE movimiento_stock ADD COLUMN idmaterial bpchar(3) NOT NULL;


CREATE OR REPLACE FUNCTION sp_materiales_lista()
RETURNS TABLE (
    idmaterial  CHAR(3),
    descripcion VARCHAR
)
LANGUAGE sql
AS $body$
    SELECT m.idmaterial, m.descripcion
      FROM materiales m
     ORDER BY m.idmaterial
$body$;

select*from sp_materiales_lista()

DROP FUNCTION IF EXISTS public.fn_insertar_producto(varchar, bpchar, bpchar, varchar, numeric, numeric, numeric, numeric, timestamp, timestamp, bool, varchar, int4, int4);

CREATE OR REPLACE FUNCTION public.fn_insertar_producto(
    p_idproducto character varying, p_idcategoria character, p_idmaterial character, p_idtalla character,
    p_descripcion character varying,
    p_preciocompra numeric, p_precioventa numeric, p_precioventamayor numeric, p_precioventaoferta numeric,
    p_fecharegistro timestamp without time zone, p_fechamodificacion timestamp without time zone,
    p_estado boolean, p_codusuario character varying, p_stock integer, p_stockminimo integer)
 RETURNS void
 LANGUAGE plpgsql
AS $function$
BEGIN
    INSERT INTO productos (
        IdProducto, IdCategoria, IdMaterial, IdTalla, Descripcion,
        preciocompra, precioventa, precioventamayor, precioventaoferta,
        fechaRegistro, fechamodificacion, estado, codusuario,
        stock, stockMinimo
    ) VALUES (
        p_IdProducto, p_IdCategoria, p_IdMaterial, p_IdTalla, p_Descripcion,
        p_preciocompra, p_precioventa, p_precioventamayor, p_precioventaoferta,
        p_fechaRegistro, p_fechamodificacion, p_estado, p_codusuario,
        p_stock, p_stockMinimo
    );

    -- El stock con el que nace la fila es una entrada de origen STOCK INICIAL.
    IF COALESCE(p_stock, 0) > 0 THEN
        INSERT INTO movimiento_stock
            (idproducto, idcategoria, idmaterial, idtalla, tipo, cantidad, origen,
             stockanterior, stockposterior, fecha, codusuario)
        VALUES
            (p_idproducto, p_idcategoria, p_idmaterial, p_idtalla, 'E', p_stock, 'STOCK INICIAL',
             0, p_stock, p_fecharegistro, p_codusuario);
    END IF;
END;
$function$;



select*from productos
select*from movimiento_stock

DROP FUNCTION IF EXISTS public.sp_lista_producto();


CREATE OR REPLACE FUNCTION public.sp_lista_producto()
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
        INNER JOIN categorias c ON p.idcategoria = c.idcategoria
        LEFT JOIN  materiales m ON p.idmaterial  = m.idmaterial
        ORDER BY p.idproducto, p.idmaterial, p.fecharegistro DESC
    ) AS t1
    INNER JOIN (
        SELECT idproducto, idmaterial, SUM(stock) AS stock
        FROM productos
        GROUP BY idproducto, idmaterial
    ) AS t2 ON t1.idproducto = t2.idproducto AND t1.idmaterial = t2.idmaterial
    INNER JOIN (
        SELECT
            p.idproducto,
            p.idmaterial,
            STRING_AGG(t.descripcion, ',' ORDER BY t.descripcion) AS out_descripcion_talla
        FROM productos p
        INNER JOIN tallas t ON p.idtalla = t.idtalla
        WHERE p.stock >= 0
        GROUP BY p.idproducto, p.idmaterial
    ) AS t3 ON t1.idproducto = t3.idproducto AND t1.idmaterial = t3.idmaterial
    ORDER BY t1.idproducto, t1.idmaterial
$body$;


select*from productos

SELECT * FROM sp_lista_producto();
-----------------------------------------------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION public.fn_buscar_producto_duplicado(
    p_idproducto  VARCHAR(8),
    p_idcategoria CHAR(3),
    p_idmaterial  CHAR(3),
    p_idtalla     CHAR(3),
    p_descripcion VARCHAR(150)
)
RETURNS VARCHAR
LANGUAGE sql
AS $body$
    SELECT p.idproducto
      FROM productos p
     WHERE p.idcategoria = p_idcategoria
       AND p.idmaterial  = p_idmaterial
       AND p.idtalla     = p_idtalla
       AND p.idproducto <> p_idproducto
       AND translate(lower(btrim(p.descripcion)), 'áéíóúü', 'aeiouu')
         = translate(lower(btrim(p_descripcion)), 'áéíóúü', 'aeiouu')
     LIMIT 1
$body$;

------------------------------------------------------------------------------------------------------------------

CREATE OR REPLACE FUNCTION public.fn_insertar_producto(
    p_idproducto character varying, p_idcategoria character, p_idmaterial character, p_idtalla character,
    p_descripcion character varying,
    p_preciocompra numeric, p_precioventa numeric, p_precioventamayor numeric, p_precioventaoferta numeric,
    p_fecharegistro timestamp without time zone, p_fechamodificacion timestamp without time zone,
    p_estado boolean, p_codusuario character varying, p_stock integer, p_stockminimo integer)
 RETURNS void
 LANGUAGE plpgsql
AS $function$
DECLARE
    v_duplicado VARCHAR;
BEGIN
    -- Mismo producto (categoría + material + talla + descripción) ya registrado con OTRO código.
    v_duplicado := fn_buscar_producto_duplicado(p_idproducto, p_idcategoria, p_idmaterial, p_idtalla, p_descripcion);
    IF v_duplicado IS NOT NULL THEN
        RAISE EXCEPTION 'Ya existe este producto con el código %', v_duplicado
            USING ERRCODE = 'U0001';
    END IF;

    INSERT INTO productos (
        IdProducto, IdCategoria, IdMaterial, IdTalla, Descripcion,
        preciocompra, precioventa, precioventamayor, precioventaoferta,
        fechaRegistro, fechamodificacion, estado, codusuario,
        stock, stockMinimo
    ) VALUES (
        p_IdProducto, p_IdCategoria, p_IdMaterial, p_IdTalla, p_Descripcion,
        p_preciocompra, p_precioventa, p_precioventamayor, p_precioventaoferta,
        p_fechaRegistro, p_fechamodificacion, p_estado, p_codusuario,
        p_stock, p_stockMinimo
    );

    -- El stock con el que nace la fila es una entrada de origen STOCK INICIAL.
    IF COALESCE(p_stock, 0) > 0 THEN
        INSERT INTO movimiento_stock
            (idproducto, idcategoria, idmaterial, idtalla, tipo, cantidad, origen,
             stockanterior, stockposterior, fecha, codusuario)
        VALUES
            (p_idproducto, p_idcategoria, p_idmaterial, p_idtalla, 'E', p_stock, 'STOCK INICIAL',
             0, p_stock, p_fecharegistro, p_codusuario);
    END IF;
END;
$function$;

------------------------------------
SELECT fn_buscar_producto_duplicado('OTROCODIGO', '001', '001', '002', 'polo negro');   -- debe devolver el código existente
SELECT fn_buscar_producto_duplicado('MISMOCODIGO', '001', '001', '002', 'polo negro');  -- debe devolver NULL

truncate table productos
truncate table movimiento_stock

select*from productos
select*from movimiento_stock

------------------------------------------------------------------------------------------------------------------


-- ---------------------------------------------------------------------
-- 1) Columna estado
--    Las categorias existentes quedan habilitadas ('1').
-- ---------------------------------------------------------------------
ALTER TABLE public.categorias
    ADD COLUMN IF NOT EXISTS estado char(1) NOT NULL DEFAULT '1';

ALTER TABLE public.categorias
    DROP CONSTRAINT IF EXISTS ck_categorias_estado;
ALTER TABLE public.categorias
    ADD CONSTRAINT ck_categorias_estado CHECK (estado IN ('0', '1'));



select*from categorias c 




select*from menu


update menu set nombremenu = 'Materiales', url='/app/materiales' where codmenu='C05'


select*from materiales

-- ---------------------------------------------------------------------
-- 1) Columna estado
--    Los materiales existentes quedan habilitados ('1').
-- ---------------------------------------------------------------------
ALTER TABLE public.materiales
    ADD COLUMN IF NOT EXISTS estado char(1) NOT NULL DEFAULT '1';

ALTER TABLE public.materiales
    DROP CONSTRAINT IF EXISTS ck_materiales_estado;
ALTER TABLE public.materiales
    ADD CONSTRAINT ck_materiales_estado CHECK (estado IN ('0', '1'));



-- ---------------------------------------------------------------------
-- 2) sp_materiales_lista: suma estado; p_solo_habilitados = TRUE para el combo
--    del popup Registrar productos; por defecto trae todos (la pagina de Materiales).
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_materiales_lista();

CREATE OR REPLACE FUNCTION sp_materiales_lista(p_solo_habilitados BOOLEAN DEFAULT FALSE)
RETURNS TABLE (
    idmaterial  character,
    descripcion character varying,
    estado      character
)
LANGUAGE sql
AS $body$
    SELECT m.idmaterial, m.descripcion, m.estado
      FROM materiales m
     WHERE (NOT p_solo_habilitados OR m.estado = '1')
     ORDER BY m.idmaterial;
$body$;


-- ---------------------------------------------------------------------
-- 3) fn_buscar_material_duplicado: id del material con el mismo nombre (sin
--    mayusculas, espacios ni tildes), o NULL. p_excluir permite ignorar el propio al editar.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_buscar_material_duplicado(
    p_descripcion character varying,
    p_excluir     character DEFAULT NULL)
RETURNS character
LANGUAGE sql
AS $body$
    SELECT m.idmaterial
      FROM materiales m
     WHERE translate(lower(btrim(m.descripcion)), 'áéíóúü', 'aeiouu')
         = translate(lower(btrim(p_descripcion)), 'áéíóúü', 'aeiouu')
       AND (p_excluir IS NULL OR m.idmaterial <> p_excluir)
     LIMIT 1;
$body$;


-- ---------------------------------------------------------------------
-- 4) fn_insertar_material: genera el id y registra. Devuelve el id nuevo.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_insertar_material(
    p_descripcion       character varying,
    p_fecharegistro     timestamp without time zone,
    p_codusuario        character varying)
RETURNS character
LANGUAGE plpgsql
AS $function$
DECLARE
    v_siguiente INTEGER;
    v_id        CHAR(3);
BEGIN
    -- Un registro a la vez: evita que dos usuarios obtengan el mismo id.
    PERFORM pg_advisory_xact_lock(hashtext('materiales_insertar'));

    IF fn_buscar_material_duplicado(p_descripcion) IS NOT NULL THEN
        RAISE EXCEPTION 'Ya existe el material "%"', btrim(p_descripcion) USING ERRCODE = 'U0004';
    END IF;

    SELECT COALESCE(MAX(idmaterial::INTEGER), 0) + 1
      INTO v_siguiente
      FROM materiales
     WHERE idmaterial ~ '^[0-9]+$';

    IF v_siguiente > 999 THEN
        RAISE EXCEPTION 'Se alcanzó el límite de 999 materiales' USING ERRCODE = 'U0005';
    END IF;

    v_id := lpad(v_siguiente::TEXT, 3, '0');

    INSERT INTO materiales (idmaterial, descripcion, codusuario, fecharegistro, fechamodificacion, estado)
    VALUES (v_id, btrim(p_descripcion), p_codusuario, p_fecharegistro, p_fecharegistro, '1');

    RETURN v_id;
END;
$function$;


-- ---------------------------------------------------------------------
-- 5) fn_actualizar_material: cambia el nombre. Devuelve 1 (ok) o 0 (no existe).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_actualizar_material(
    p_idmaterial        character,
    p_descripcion       character varying,
    p_fechamodificacion timestamp without time zone,
    p_codusuario        character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM materiales WHERE idmaterial = p_idmaterial) THEN
        RETURN 0;
    END IF;

    IF fn_buscar_material_duplicado(p_descripcion, p_idmaterial) IS NOT NULL THEN
        RAISE EXCEPTION 'Ya existe el material "%"', btrim(p_descripcion) USING ERRCODE = 'U0004';
    END IF;

    UPDATE materiales
       SET descripcion       = btrim(p_descripcion),
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idmaterial = p_idmaterial;

    RETURN 1;
END;
$function$;



-- ---------------------------------------------------------------------
-- 6) fn_cambiar_estado_material: habilita ('1') o deshabilita ('0').
--    Devuelve: 1 = hecho, 0 = no existe, -1 = tiene productos (no se puede deshabilitar),
--    -2 = estado invalido. Si ya estaba en ese estado devuelve 1 (sin cambios).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_cambiar_estado_material(
    p_idmaterial        character,
    p_estado            character,
    p_fechamodificacion timestamp without time zone,
    p_codusuario        character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
BEGIN
    IF p_estado NOT IN ('0', '1') THEN
        RETURN -2;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM materiales WHERE idmaterial = p_idmaterial) THEN
        RETURN 0;
    END IF;

    IF p_estado = '0' AND EXISTS (SELECT 1 FROM productos WHERE idmaterial = p_idmaterial) THEN
        RETURN -1;
    END IF;

    UPDATE materiales
       SET estado            = p_estado,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idmaterial = p_idmaterial
       AND estado <> p_estado;

    RETURN 1;
END;
$function$;



select*from public.producto_foto


truncate table public.producto_foto



CREATE OR REPLACE FUNCTION fn_eliminar_foto_producto(p_idproducto VARCHAR(8))
RETURNS INTEGER
LANGUAGE plpgsql
AS $function$
DECLARE
    v_filas INTEGER;
BEGIN
    DELETE FROM producto_foto WHERE idproducto = p_idproducto;
    GET DIAGNOSTICS v_filas = ROW_COUNT;

    RETURN CASE WHEN v_filas > 0 THEN 1 ELSE 0 END;
END;
$function$;






select*from menu order by codmenu


insert into menu values('D02','Clientes','2','/app/clientes','12345678',null,CURRENT_TIMESTAMP,CURRENT_TIMESTAMP);
insert into menu values('D03','Clientes','2','/app/proveedores','12345678',null,CURRENT_TIMESTAMP,CURRENT_TIMESTAMP);


select*from usuario_perfil


insert into usuario_perfil values('01','D01','A','12345678','01');
insert into usuario_perfil values('01','D02','A','12345678','01');
insert into usuario_perfil values('01','D03','A','12345678','01');

update menu set nombremenu = 'Proveedores' where codmenu = 'D03'


-- ---------------------------------------------------------------------
-- 1) fn_ruc_valido: formato + digito verificador (modulo 11) del RUC
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_ruc_valido(p_ruc varchar)
RETURNS boolean
LANGUAGE plpgsql
IMMUTABLE
AS $function$
DECLARE
    v_pesos   INTEGER[] := ARRAY[5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
    v_suma    INTEGER := 0;
    v_resto   INTEGER;
    v_digito  INTEGER;
    i         INTEGER;
BEGIN
    IF p_ruc IS NULL OR p_ruc !~ '^[0-9]{11}$' THEN
        RETURN FALSE;
    END IF;

    -- Prefijos validos: 10 (persona natural con negocio), 15, 16, 17 y 20 (empresas)
    IF substr(p_ruc, 1, 2) NOT IN ('10', '15', '16', '17', '20') THEN
        RETURN FALSE;
    END IF;

    FOR i IN 1..10 LOOP
        v_suma := v_suma + substr(p_ruc, i, 1)::INTEGER * v_pesos[i];
    END LOOP;

    v_resto  := v_suma % 11;
    v_digito := 11 - v_resto;
    IF v_digito = 10 THEN v_digito := 0; END IF;
    IF v_digito = 11 THEN v_digito := 1; END IF;

    RETURN v_digito = substr(p_ruc, 11, 1)::INTEGER;
END;
$function$;


-- ---------------------------------------------------------------------
-- 2) fn_validar_cliente: reglas comunes de registrar y actualizar.
--    Lanza U0006 con un mensaje claro si algo esta mal.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_validar_cliente(
    p_tipodocumento   character,
    p_numerodocumento character varying,
    p_nombres         character varying,
    p_apellidopaterno character varying,
    p_razonsocial     character varying,
    p_ubigeo          character,
    p_email           character varying)
RETURNS void
LANGUAGE plpgsql
AS $function$
BEGIN
    IF p_tipodocumento = '1' AND p_numerodocumento !~ '^[0-9]{8}$' THEN
        RAISE EXCEPTION 'El DNI debe tener 8 dígitos' USING ERRCODE = 'U0006';
    END IF;

    IF p_tipodocumento = '6' AND NOT fn_ruc_valido(p_numerodocumento) THEN
        RAISE EXCEPTION 'El RUC no es válido' USING ERRCODE = 'U0006';
    END IF;

    IF p_tipodocumento IN ('4', '7', 'A') AND p_numerodocumento !~ '^[A-Za-z0-9]{4,15}$' THEN
        RAISE EXCEPTION 'El número de documento no es válido' USING ERRCODE = 'U0006';
    END IF;

    IF p_tipodocumento = '6' THEN
        IF p_razonsocial IS NULL THEN
            RAISE EXCEPTION 'Ingrese la razón social' USING ERRCODE = 'U0006';
        END IF;
    ELSE
        IF p_nombres IS NULL THEN
            RAISE EXCEPTION 'Ingrese los nombres' USING ERRCODE = 'U0006';
        END IF;
        IF p_apellidopaterno IS NULL THEN
            RAISE EXCEPTION 'Ingrese el apellido paterno' USING ERRCODE = 'U0006';
        END IF;
    END IF;

    IF p_ubigeo IS NOT NULL AND p_ubigeo !~ '^[0-9]{6}$' THEN
        RAISE EXCEPTION 'El ubigeo debe tener 6 dígitos' USING ERRCODE = 'U0006';
    END IF;

    IF p_email IS NOT NULL AND p_email !~ '^[^@\s]+@[^@\s]+\.[^@\s]+$' THEN
        RAISE EXCEPTION 'El correo no es válido' USING ERRCODE = 'U0006';
    END IF;
END;
$function$;

-- ---------------------------------------------------------------------
-- 3) fn_insertar_cliente: registro (rapido o completo). Devuelve el idcliente nuevo.
--    Los textos se limpian (espacios) y los nombres/razon social se guardan en MAYUSCULAS,
--    como van en los comprobantes. Un texto vacio se guarda como NULL.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_insertar_cliente(
    p_tipodocumento   character,
    p_numerodocumento character varying,
    p_nombres         character varying,
    p_apellidopaterno character varying,
    p_apellidomaterno character varying,
    p_razonsocial     character varying,
    p_nombrecomercial character varying,
    p_direccion       character varying,
    p_ubigeo          character,
    p_email           character varying,
    p_telefono        character varying,
    p_fecharegistro   timestamp without time zone,
    p_codusuario      character varying)
RETURNS bigint
LANGUAGE plpgsql
AS $function$
DECLARE
    v_numero  VARCHAR(15) := upper(btrim(p_numerodocumento));
    v_nombres VARCHAR(100) := upper(NULLIF(btrim(p_nombres), ''));
    v_apepat  VARCHAR(60)  := upper(NULLIF(btrim(p_apellidopaterno), ''));
    v_apemat  VARCHAR(60)  := upper(NULLIF(btrim(p_apellidomaterno), ''));
    v_razon   VARCHAR(250) := upper(NULLIF(btrim(p_razonsocial), ''));
    v_comerc  VARCHAR(250) := upper(NULLIF(btrim(p_nombrecomercial), ''));
    v_direc   VARCHAR(250) := NULLIF(btrim(p_direccion), '');
    v_ubigeo  CHAR(6)      := NULLIF(btrim(p_ubigeo), '');
    v_email   VARCHAR(100) := lower(NULLIF(btrim(p_email), ''));
    v_telef   VARCHAR(20)  := NULLIF(btrim(p_telefono), '');
    v_id      BIGINT;
BEGIN
    IF p_tipodocumento IS NULL OR p_tipodocumento NOT IN ('1', '4', '6', '7', 'A') THEN
        -- El tipo '0' (sin documento) es solo el cliente generico, que ya existe.
        RAISE EXCEPTION 'El tipo de documento no es válido' USING ERRCODE = 'U0006';
    END IF;
    IF v_numero IS NULL OR v_numero = '' THEN
        RAISE EXCEPTION 'Ingrese el número de documento' USING ERRCODE = 'U0006';
    END IF;

    PERFORM fn_validar_cliente(p_tipodocumento, v_numero, v_nombres, v_apepat, v_razon, v_ubigeo, v_email);

    IF EXISTS (SELECT 1 FROM clientes WHERE tipodocumento = p_tipodocumento AND numerodocumento = v_numero) THEN
        RAISE EXCEPTION 'Ya existe un cliente con el documento %', v_numero USING ERRCODE = 'U0007';
    END IF;

    INSERT INTO clientes
        (tipodocumento, numerodocumento, nombres, apellidopaterno, apellidomaterno,
         razonsocial, nombrecomercial, direccion, ubigeo, email, telefono,
         estado, codusuario, fecharegistro, fechamodificacion)
    VALUES
        (p_tipodocumento, v_numero, v_nombres, v_apepat, v_apemat,
         v_razon, v_comerc, v_direc, v_ubigeo, v_email, v_telef,
         '1', p_codusuario, p_fecharegistro, p_fecharegistro)
    RETURNING idcliente INTO v_id;

    RETURN v_id;
END;
$function$;



-- ---------------------------------------------------------------------
-- 4) fn_actualizar_cliente: edita nombre y datos de contacto (no el documento).
--    Devuelve: 1 = ok, 0 = no existe, -1 = es el cliente generico (no se edita).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_actualizar_cliente(
    p_idcliente         bigint,
    p_nombres           character varying,
    p_apellidopaterno   character varying,
    p_apellidomaterno   character varying,
    p_razonsocial       character varying,
    p_nombrecomercial   character varying,
    p_direccion         character varying,
    p_ubigeo            character,
    p_email             character varying,
    p_telefono          character varying,
    p_fechamodificacion timestamp without time zone,
    p_codusuario        character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
DECLARE
    v_tipo    CHAR(1);
    v_numero  VARCHAR(15);
    v_nombres VARCHAR(100) := upper(NULLIF(btrim(p_nombres), ''));
    v_apepat  VARCHAR(60)  := upper(NULLIF(btrim(p_apellidopaterno), ''));
    v_apemat  VARCHAR(60)  := upper(NULLIF(btrim(p_apellidomaterno), ''));
    v_razon   VARCHAR(250) := upper(NULLIF(btrim(p_razonsocial), ''));
    v_comerc  VARCHAR(250) := upper(NULLIF(btrim(p_nombrecomercial), ''));
    v_ubigeo  CHAR(6)      := NULLIF(btrim(p_ubigeo), '');
    v_email   VARCHAR(100) := lower(NULLIF(btrim(p_email), ''));
BEGIN
    SELECT tipodocumento, numerodocumento INTO v_tipo, v_numero
      FROM clientes WHERE idcliente = p_idcliente FOR UPDATE;

    IF NOT FOUND THEN
        RETURN 0;
    END IF;
    IF v_tipo = '0' THEN
        RETURN -1;
    END IF;

    PERFORM fn_validar_cliente(v_tipo, v_numero, v_nombres, v_apepat, v_razon, v_ubigeo, v_email);

    UPDATE clientes
       SET nombres           = v_nombres,
           apellidopaterno   = v_apepat,
           apellidomaterno   = v_apemat,
           razonsocial       = v_razon,
           nombrecomercial   = v_comerc,
           direccion         = NULLIF(btrim(p_direccion), ''),
           ubigeo            = v_ubigeo,
           email             = v_email,
           telefono          = NULLIF(btrim(p_telefono), ''),
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idcliente = p_idcliente;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 5) fn_cambiar_estado_cliente: habilita ('1') o deshabilita ('0').
--    Devuelve: 1 = hecho, 0 = no existe, -2 = estado invalido, -3 = cliente generico.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_cambiar_estado_cliente(
    p_idcliente         bigint,
    p_estado            character,
    p_fechamodificacion timestamp without time zone,
    p_codusuario        character varying)
RETURNS integer
LANGUAGE plpgsql
AS $function$
DECLARE
    v_tipo CHAR(1);
BEGIN
    IF p_estado NOT IN ('0', '1') THEN
        RETURN -2;
    END IF;

    SELECT tipodocumento INTO v_tipo FROM clientes WHERE idcliente = p_idcliente;
    IF NOT FOUND THEN
        RETURN 0;
    END IF;
    IF v_tipo = '0' THEN
        RETURN -3;
    END IF;

    UPDATE clientes
       SET estado            = p_estado,
           fechamodificacion = p_fechamodificacion,
           codusuario        = p_codusuario
     WHERE idcliente = p_idcliente
       AND estado <> p_estado;

    RETURN 1;
END;
$function$;


-- ---------------------------------------------------------------------
-- 6) sp_clientes_lista: para la pagina de mantenimiento.
--    Con p_solo_habilitados = TRUE solo trae los habilitados.
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_clientes_lista(BOOLEAN);

CREATE OR REPLACE FUNCTION sp_clientes_lista(p_solo_habilitados BOOLEAN DEFAULT FALSE)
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
           ('CLI-' || lpad(c.idcliente::TEXT, 6, '0'))::VARCHAR,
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
     WHERE (NOT p_solo_habilitados OR c.estado = '1')
     ORDER BY c.idcliente;
$body$;



-- ---------------------------------------------------------------------
-- 7) sp_buscar_cliente_documento: lo que usa el vendedor en caja.
--    Devuelve 0 o 1 fila (misma forma que sp_clientes_lista).
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS sp_buscar_cliente_documento(CHAR, VARCHAR);

CREATE OR REPLACE FUNCTION sp_buscar_cliente_documento(
    p_tipodocumento   CHAR(1),
    p_numerodocumento VARCHAR)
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
    SELECT l.idcliente, l.codigo, l.tipodocumento, l.numerodocumento, l.nombrecompleto,
           l.nombres, l.apellidopaterno, l.apellidomaterno, l.razonsocial, l.nombrecomercial,
           l.direccion, l.ubigeo, l.email, l.telefono, l.estado
      FROM sp_clientes_lista(FALSE) l
     WHERE l.tipodocumento   = p_tipodocumento
       AND l.numerodocumento = upper(btrim(p_numerodocumento));
$body$;




SELECT fn_ruc_valido('20131312955');

SELECT * FROM sp_clientes_lista();

select*from clientes where idcliente=2 
delete from clientes where idcliente=2






insert into menu values('B02','Generar Venta','2','/app/ventas','12345678',null,CURRENT_TIMESTAMP,CURRENT_TIMESTAMP);



select*from menu order by codmenu





select*from usuario_perfil up order by codmenu 




insert into usuario_perfil values ('01','B01','A','12345678','01');
insert into usuario_perfil values ('01','B02','A','12345678','01');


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

SELECT * FROM sp_tipos_pago_lista();

SELECT * FROM sp_tipos_pago_lista(TRUE); 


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
                OR fn_normalizar_texto(p.descripcion) LIKE '%' || fn_escapar_like(fn_normalizar_texto(p_texto)) || '%'
                OR fn_normalizar_texto(m.descripcion) LIKE '%' || fn_escapar_like(fn_normalizar_texto(p_texto)) || '%'
                OR fn_normalizar_texto(c.descripcion) LIKE '%' || fn_escapar_like(fn_normalizar_texto(p_texto)) || '%')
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
-- SELECT * FROM sp_producto_buscar('');               -- vacio: 0 filas



select*from tipo_pago tp 

































