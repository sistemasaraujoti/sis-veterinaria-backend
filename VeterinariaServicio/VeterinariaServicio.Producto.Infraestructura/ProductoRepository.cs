using System;
using System.Collections.Generic;
using System.Text;

using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class ProductoRepository : IProductoRepository
    {
        private const string Sql = @"SELECT fn_insertar_producto(
            @p_idproducto, @p_idcategoria, @p_idmaterial, @p_idtalla, @p_descripcion,
            @p_preciocompra, @p_precioventa, @p_precioventamayor, @p_precioventaoferta,
            @p_fecharegistro, @p_fechamodificacion, @p_estado, @p_codusuario,
            @p_stock, @p_stockminimo)";

        private readonly ConexionFactory _conexionFactory;

        public ProductoRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        public async Task Registrar(List<ProductoTalla> items)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var transaccion = await conexion.BeginTransactionAsync();

            // El contenedor corre en UTC; Perú es UTC-5 y no tiene horario de verano, así que el desfase fijo es seguro.
            // La columna es "timestamp without time zone": Npgsql exige Kind = Unspecified.
            var ahora = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

            try
            {
                foreach (var p in items)
                {
                    await using var comando = new NpgsqlCommand(Sql, conexion, transaccion);

                    comando.Parameters.Add("p_idproducto", NpgsqlDbType.Varchar).Value = p.IdProducto;
                    comando.Parameters.Add("p_idcategoria", NpgsqlDbType.Char).Value = p.IdCategoria;
                    comando.Parameters.Add("p_idmaterial", NpgsqlDbType.Char).Value = p.IdMaterial;
                    comando.Parameters.Add("p_idtalla", NpgsqlDbType.Char).Value = p.IdTalla;
                    comando.Parameters.Add("p_descripcion", NpgsqlDbType.Varchar).Value = (object?)p.Descripcion ?? DBNull.Value;
                    comando.Parameters.Add("p_preciocompra", NpgsqlDbType.Numeric).Value = p.PrecioCompra;
                    comando.Parameters.Add("p_precioventa", NpgsqlDbType.Numeric).Value = p.PrecioVenta;
                    comando.Parameters.Add("p_precioventamayor", NpgsqlDbType.Numeric).Value = p.PrecioVentaMayor;
                    comando.Parameters.Add("p_precioventaoferta", NpgsqlDbType.Numeric).Value = p.PrecioVentaOferta;
                    comando.Parameters.Add("p_fecharegistro", NpgsqlDbType.Timestamp).Value = ahora;
                    comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = ahora;
                    comando.Parameters.Add("p_estado", NpgsqlDbType.Boolean).Value = true;
                    comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)p.CodUsuario ?? DBNull.Value;
                    comando.Parameters.Add("p_stock", NpgsqlDbType.Integer).Value = p.Stock;
                    comando.Parameters.Add("p_stockminimo", NpgsqlDbType.Integer).Value = p.StockMinimo;

                    await comando.ExecuteNonQueryAsync();
                }

                await transaccion.CommitAsync();
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await transaccion.RollbackAsync();
                throw new ProductoDuplicadoException();
            }
            catch (PostgresException ex) when (ex.SqlState == "U0001")
            {
                // fn_insertar_producto: ya existe el mismo producto (categoría + material + talla + descripción) con otro código.
                await transaccion.RollbackAsync();
                throw new ProductoDuplicadoException(ex.MessageText);
            }
        }

        public async Task<string?> BuscarDuplicado(string idProducto, string idCategoria, string idMaterial, string idTalla, string descripcion)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_buscar_producto_duplicado(@p_idproducto, @p_idcategoria, @p_idmaterial, @p_idtalla, @p_descripcion)", conexion);
            comando.Parameters.Add("p_idproducto", NpgsqlDbType.Varchar).Value = idProducto;
            comando.Parameters.Add("p_idcategoria", NpgsqlDbType.Char).Value = idCategoria;
            comando.Parameters.Add("p_idmaterial", NpgsqlDbType.Char).Value = idMaterial;
            comando.Parameters.Add("p_idtalla", NpgsqlDbType.Char).Value = idTalla;
            comando.Parameters.Add("p_descripcion", NpgsqlDbType.Varchar).Value = descripcion;

            var resultado = await comando.ExecuteScalarAsync();
            return resultado is null or DBNull ? null : (string)resultado;
        }

        public async Task<int> Actualizar(ProductoTalla p, bool descripcionCambio)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            // Misma regla de hora que en Registrar (UTC-5, Kind = Unspecified).
            var ahora = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

            await using var comando = new NpgsqlCommand(@"SELECT fn_actualizar_producto(
                @p_idproducto, @p_idcategoria, @p_idmaterial, @p_idtalla, @p_descripcion,
                @p_preciocompra, @p_precioventa, @p_precioventamayor, @p_precioventaoferta,
                @p_stock, @p_stockminimo, @p_actualizar_descripcion_todas,
                @p_fechamodificacion, @p_codusuario)", conexion);

            comando.Parameters.Add("p_idproducto", NpgsqlDbType.Varchar).Value = p.IdProducto;
            comando.Parameters.Add("p_idcategoria", NpgsqlDbType.Char).Value = p.IdCategoria;
            comando.Parameters.Add("p_idmaterial", NpgsqlDbType.Char).Value = p.IdMaterial;
            comando.Parameters.Add("p_idtalla", NpgsqlDbType.Char).Value = p.IdTalla;
            comando.Parameters.Add("p_descripcion", NpgsqlDbType.Varchar).Value = (object?)p.Descripcion ?? DBNull.Value;
            comando.Parameters.Add("p_preciocompra", NpgsqlDbType.Numeric).Value = p.PrecioCompra;
            comando.Parameters.Add("p_precioventa", NpgsqlDbType.Numeric).Value = p.PrecioVenta;
            comando.Parameters.Add("p_precioventamayor", NpgsqlDbType.Numeric).Value = p.PrecioVentaMayor;
            comando.Parameters.Add("p_precioventaoferta", NpgsqlDbType.Numeric).Value = p.PrecioVentaOferta;
            comando.Parameters.Add("p_stock", NpgsqlDbType.Integer).Value = p.Stock;
            comando.Parameters.Add("p_stockminimo", NpgsqlDbType.Integer).Value = p.StockMinimo;
            comando.Parameters.Add("p_actualizar_descripcion_todas", NpgsqlDbType.Boolean).Value = descripcionCambio;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = ahora;
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)p.CodUsuario ?? DBNull.Value;

            var resultado = await comando.ExecuteScalarAsync();
            return Convert.ToInt32(resultado);
        }

        public async Task<int> AjustarStock(string idProducto, string idMaterial, string idTalla, int cantidad, string operacion, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            // Misma regla de hora que en Registrar (UTC-5, Kind = Unspecified).
            var ahora = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

            await using var comando = new NpgsqlCommand(@"SELECT fn_ajustar_stock(
                @p_idproducto, @p_idmaterial, @p_idtalla, @p_cantidad, @p_operacion,
                @p_fechamodificacion, @p_codusuario)", conexion);

            comando.Parameters.Add("p_idproducto", NpgsqlDbType.Varchar).Value = idProducto;
            comando.Parameters.Add("p_idmaterial", NpgsqlDbType.Char).Value = idMaterial;
            comando.Parameters.Add("p_idtalla", NpgsqlDbType.Char).Value = idTalla;
            comando.Parameters.Add("p_cantidad", NpgsqlDbType.Integer).Value = cantidad;
            comando.Parameters.Add("p_operacion", NpgsqlDbType.Char).Value = operacion;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = ahora;
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)codUsuario ?? DBNull.Value;

            var resultado = await comando.ExecuteScalarAsync();
            return Convert.ToInt32(resultado);
        }

        public async Task<int> GuardarFoto(string idProducto, byte[] foto, string tipoContenido, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            // Misma regla de hora que en Registrar (UTC-5, Kind = Unspecified).
            var ahora = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

            await using var comando = new NpgsqlCommand(@"SELECT fn_guardar_foto_producto(
                @p_idproducto, @p_foto, @p_tipocontenido, @p_fechamodificacion, @p_codusuario)", conexion);

            comando.Parameters.Add("p_idproducto", NpgsqlDbType.Varchar).Value = idProducto;
            comando.Parameters.Add("p_foto", NpgsqlDbType.Bytea).Value = foto;
            comando.Parameters.Add("p_tipocontenido", NpgsqlDbType.Varchar).Value = tipoContenido;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = ahora;
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)codUsuario ?? DBNull.Value;

            var resultado = await comando.ExecuteScalarAsync();
            return Convert.ToInt32(resultado);
        }

        public async Task<int> EliminarFoto(string idProducto)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT fn_eliminar_foto_producto(@p_idproducto)", conexion);
            comando.Parameters.Add("p_idproducto", NpgsqlDbType.Varchar).Value = idProducto;

            return Convert.ToInt32(await comando.ExecuteScalarAsync());
        }

        public async Task<ProductoFoto?> ObtenerFoto(string idProducto)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM fn_obtener_foto_producto(@p_idproducto)", conexion);
            comando.Parameters.Add("p_idproducto", NpgsqlDbType.Varchar).Value = idProducto;
            await using var lector = await comando.ExecuteReaderAsync();

            if (!await lector.ReadAsync())
            {
                return null;
            }

            return new ProductoFoto
            {
                Foto = lector.GetFieldValue<byte[]>(lector.GetOrdinal("out_foto")),
                TipoContenido = lector.GetString(lector.GetOrdinal("out_tipocontenido"))
            };
        }

        public async Task<List<ResumenMovimiento>> ListarMovimientos(DateOnly desde, DateOnly hasta)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_lista_entradas_salidas(@p_desde, @p_hasta)", conexion);
            comando.Parameters.Add("p_desde", NpgsqlDbType.Date).Value = desde;
            comando.Parameters.Add("p_hasta", NpgsqlDbType.Date).Value = hasta;
            await using var lector = await comando.ExecuteReaderAsync();

            var ordId = lector.GetOrdinal("out_idproducto");
            var ordCategoria = lector.GetOrdinal("out_categoria");
            var ordIdMaterial = lector.GetOrdinal("out_idmaterial");
            var ordMaterial = lector.GetOrdinal("out_material");
            var ordDescripcion = lector.GetOrdinal("out_descripcion");
            var ordIngresos = lector.GetOrdinal("out_ingresos");            var ordSalidas = lector.GetOrdinal("out_salidas");
            var ordStock = lector.GetOrdinal("out_stock");

            var resumen = new List<ResumenMovimiento>();
            while (await lector.ReadAsync())
            {
                resumen.Add(new ResumenMovimiento
                {
                    IdProducto = lector.GetString(ordId),
                    Categoria = lector.IsDBNull(ordCategoria) ? null : lector.GetString(ordCategoria),
                    IdMaterial = lector.GetString(ordIdMaterial).Trim(),
                    Material = lector.IsDBNull(ordMaterial) ? null : lector.GetString(ordMaterial),
                    Descripcion = lector.IsDBNull(ordDescripcion) ? null : lector.GetString(ordDescripcion),
                    Ingresos = lector.GetInt64(ordIngresos),                    Salidas = lector.GetInt64(ordSalidas),
                    Stock = lector.GetInt64(ordStock)
                });
            }
            return resumen;
        }

        public async Task<List<MovimientoDetalle>> ListarMovimientosProducto(string idProducto, DateOnly desde, DateOnly hasta, string? idMaterial = null)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT * FROM sp_movimientos_por_producto(@p_idproducto, @p_desde, @p_hasta, @p_idmaterial)", conexion);
            comando.Parameters.Add("p_idproducto", NpgsqlDbType.Varchar).Value = idProducto;
            comando.Parameters.Add("p_desde", NpgsqlDbType.Date).Value = desde;
            comando.Parameters.Add("p_hasta", NpgsqlDbType.Date).Value = hasta;
            comando.Parameters.Add("p_idmaterial", NpgsqlDbType.Char).Value = (object?)idMaterial ?? DBNull.Value;
            await using var lector = await comando.ExecuteReaderAsync();

            var ordId = lector.GetOrdinal("out_idproducto");
            var ordCategoria = lector.GetOrdinal("out_categoria");
            var ordIdMaterial = lector.GetOrdinal("out_idmaterial");
            var ordMaterial = lector.GetOrdinal("out_material");
            var ordTalla = lector.GetOrdinal("out_talla");
            var ordComprobante = lector.GetOrdinal("out_comprobante");
            var ordConcepto = lector.GetOrdinal("out_concepto");
            var ordFecha = lector.GetOrdinal("out_fecha");
            var ordIngresos = lector.GetOrdinal("out_ingresos");
            var ordSalidas = lector.GetOrdinal("out_salidas");

            var movimientos = new List<MovimientoDetalle>();
            while (await lector.ReadAsync())
            {
                movimientos.Add(new MovimientoDetalle
                {
                    IdProducto = lector.GetString(ordId),
                    Categoria = lector.IsDBNull(ordCategoria) ? null : lector.GetString(ordCategoria),
                    IdMaterial = lector.GetString(ordIdMaterial).Trim(),
                    Material = lector.IsDBNull(ordMaterial) ? null : lector.GetString(ordMaterial),
                    Talla = lector.IsDBNull(ordTalla) ? null : lector.GetString(ordTalla),
                    Comprobante = lector.IsDBNull(ordComprobante) ? null : lector.GetString(ordComprobante),
                    Concepto = lector.GetString(ordConcepto),
                    Fecha = lector.GetDateTime(ordFecha),
                    Ingresos = lector.GetInt32(ordIngresos),
                    Salidas = lector.GetInt32(ordSalidas)
                });
            }
            return movimientos;
        }

        public async Task<List<ProductoLista>> Listar()
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_lista_producto()", conexion);
            return await LeerListado(comando);
        }

        public async Task<List<ProductoLista>> Buscar(string texto, int limite)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_producto_buscar(@p_texto, @p_limite)", conexion);
            comando.Parameters.Add("p_texto", NpgsqlDbType.Varchar).Value = texto;
            comando.Parameters.Add("p_limite", NpgsqlDbType.Integer).Value = limite;
            return await LeerListado(comando);
        }

        /// <summary>Lee filas con la forma de sp_lista_producto (la usan el listado y la búsqueda).</summary>
        private static async Task<List<ProductoLista>> LeerListado(NpgsqlCommand comando)
        {
            await using var lector = await comando.ExecuteReaderAsync();

            var ordId = lector.GetOrdinal("out_idproducto");
            var ordCategoria = lector.GetOrdinal("out_descripcion_categoria");
            var ordIdMaterial = lector.GetOrdinal("out_idmaterial");
            var ordMaterial = lector.GetOrdinal("out_descripcion_material");
            var ordDescripcion = lector.GetOrdinal("out_descripcion_producto");
            var ordPCompra = lector.GetOrdinal("out_preciocompra");
            var ordPVenta = lector.GetOrdinal("out_precioventa");
            var ordtallas = lector.GetOrdinal("out_descripcion_talla");
            var ordStock = lector.GetOrdinal("out_stock");
            var ordMinimo = lector.GetOrdinal("out_stockminimo");

            var productos = new List<ProductoLista>();
            while (await lector.ReadAsync())
            {
                productos.Add(new ProductoLista
                {
                    IdProducto = lector.GetString(ordId),
                    Categoria = lector.IsDBNull(ordCategoria) ? null : lector.GetString(ordCategoria),
                    IdMaterial = lector.GetString(ordIdMaterial).Trim(),
                    Material = lector.IsDBNull(ordMaterial) ? null : lector.GetString(ordMaterial),
                    Descripcion = lector.IsDBNull(ordDescripcion) ? null : lector.GetString(ordDescripcion),
                    PrecioCompra = lector.GetDecimal(ordPCompra),
                    PrecioVenta = lector.GetDecimal(ordPVenta),
                    tallas=lector.GetString(ordtallas),
                    Stock = lector.GetInt32(ordStock),
                    StockMinimo = lector.GetInt32(ordMinimo)
                });
            }
            return productos;
        }
        public async Task<List<TallaStock>> ListarTallas(string idProducto, string? idMaterial = null)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_tallas_por_producto(@p_idproducto, @p_idmaterial)", conexion);
            comando.Parameters.Add("p_idproducto", NpgsqlDbType.Varchar).Value = idProducto;
            comando.Parameters.Add("p_idmaterial", NpgsqlDbType.Char).Value = (object?)idMaterial ?? DBNull.Value;
            await using var lector = await comando.ExecuteReaderAsync();

            var ordId = lector.GetOrdinal("idproducto");
            var ordIdTalla = lector.GetOrdinal("idtalla");
            var ordDescripcion = lector.GetOrdinal("out_descripcion_talla");
            var ordStock = lector.GetOrdinal("stock");
            var ordIdMaterial = lector.GetOrdinal("idmaterial");
            var ordMaterial = lector.GetOrdinal("out_descripcion_material");

            var tallas = new List<TallaStock>();
            while (await lector.ReadAsync())
            {
                tallas.Add(new TallaStock
                {
                    IdProducto = lector.GetString(ordId),
                    IdTalla = lector.GetString(ordIdTalla).Trim(),
                    IdMaterial = lector.GetString(ordIdMaterial).Trim(),
                    Material = lector.IsDBNull(ordMaterial) ? null : lector.GetString(ordMaterial),
                    Descripcion = lector.IsDBNull(ordDescripcion) ? null : lector.GetString(ordDescripcion),
                    Stock = lector.IsDBNull(ordStock) ? 0 : lector.GetInt32(ordStock)
                });
            }
            return tallas;
        }

        public async Task<List<ProductoDetalle>> ListarDetalle(string idProducto)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_lista_producto_detalle(@p_idproducto)", conexion);
            comando.Parameters.Add("p_idproducto", NpgsqlDbType.Varchar).Value = idProducto;
            await using var lector = await comando.ExecuteReaderAsync();

            var ordId = lector.GetOrdinal("idproducto");
            var ordDescripcion = lector.GetOrdinal("out_descripcion_producto");
            var ordIdTalla = lector.GetOrdinal("idtalla");
            var ordTalla = lector.GetOrdinal("out_descripcion_talla");
            var ordStock = lector.GetOrdinal("stock");
            var ordIdCategoria = lector.GetOrdinal("idcategoria");
            var ordIdMaterial = lector.GetOrdinal("idmaterial");
            var ordMaterial = lector.GetOrdinal("out_descripcion_material");
            var ordPCompra = lector.GetOrdinal("preciocompra");
            var ordPVenta = lector.GetOrdinal("precioventa");
            var ordPMayor = lector.GetOrdinal("precioventamayor");
            var ordPOferta = lector.GetOrdinal("precioventaoferta");
            var ordMinimo = lector.GetOrdinal("stockminimo");

            var detalle = new List<ProductoDetalle>();
            while (await lector.ReadAsync())
            {
                detalle.Add(new ProductoDetalle
                {
                    IdProducto = lector.GetString(ordId),
                    Descripcion = lector.IsDBNull(ordDescripcion) ? null : lector.GetString(ordDescripcion),
                    IdTalla = lector.GetString(ordIdTalla).Trim(),
                    Talla = lector.IsDBNull(ordTalla) ? null : lector.GetString(ordTalla),
                    Stock = lector.GetInt32(ordStock),
                    IdCategoria = lector.GetString(ordIdCategoria).Trim(),
                    IdMaterial = lector.GetString(ordIdMaterial).Trim(),
                    Material = lector.IsDBNull(ordMaterial) ? null : lector.GetString(ordMaterial),
                    PrecioCompra = lector.GetDecimal(ordPCompra),
                    PrecioVenta = lector.GetDecimal(ordPVenta),
                    PrecioVentaMayor = lector.GetDecimal(ordPMayor),
                    PrecioVentaOferta = lector.GetDecimal(ordPOferta),
                    StockMinimo = lector.GetInt32(ordMinimo)
                });
            }
            return detalle;
        }
    }
}