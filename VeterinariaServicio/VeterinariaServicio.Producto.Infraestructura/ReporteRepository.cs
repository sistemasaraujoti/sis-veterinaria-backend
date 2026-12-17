using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Infraestructura
{
    /// <summary>Llama a las funciones fn_rep_* (Scripts\reportes-*.sql) y devuelve las filas tal cual, sin mapear a DTO.</summary>
    public class ReporteRepository : IReporteRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public ReporteRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        private static object ValorONulo(string? texto) => texto is null ? DBNull.Value : texto;

        /// <summary>Ejecuta una consulta y devuelve cada fila como arreglo (texto sin espacios sobrantes; NULL = null).</summary>
        private async Task<List<object?[]>> Leer(string sql, Action<NpgsqlParameterCollection> parametros)
        {
            try
            {
                await using var conexion = _conexionFactory.Crear();
                await conexion.OpenAsync();
                await using var comando = new NpgsqlCommand(sql, conexion);
                parametros(comando.Parameters);

                var filas = new List<object?[]>();
                await using var lector = await comando.ExecuteReaderAsync();
                while (await lector.ReadAsync())
                {
                    var fila = new object?[lector.FieldCount];
                    for (var i = 0; i < fila.Length; i++)
                    {
                        if (lector.IsDBNull(i))
                        {
                            fila[i] = null;
                            continue;
                        }

                        var valor = lector.GetValue(i);
                        fila[i] = valor is string s ? s.Trim() : valor;
                    }
                    filas.Add(fila);
                }
                return filas;
            }
            catch (PostgresException ex) when (ex.SqlState == "U0021")
            {
                throw new ReporteInvalidoException(ex.MessageText);
            }
        }

        private static void Rango(NpgsqlParameterCollection p, DateTime desde, DateTime hasta)
        {
            p.Add("p_desde", NpgsqlDbType.Date).Value = desde.Date;
            p.Add("p_hasta", NpgsqlDbType.Date).Value = hasta.Date;
        }

        public Task<List<object?[]>> VentasPorProducto(DateTime desde, DateTime hasta, string? idCategoria, string? codUsuario) =>
            Leer("SELECT * FROM fn_rep_ventas_por_producto(@p_desde, @p_hasta, @p_idcategoria, @p_codusuario)", p =>
            {
                Rango(p, desde, hasta);
                p.Add("p_idcategoria", NpgsqlDbType.Char).Value = ValorONulo(idCategoria);
                p.Add("p_codusuario", NpgsqlDbType.Varchar).Value = ValorONulo(codUsuario);
            });

        public Task<List<object?[]>> VentasPorMedioPago(DateTime desde, DateTime hasta) =>
            Leer("SELECT * FROM fn_rep_ventas_por_medio_pago(@p_desde, @p_hasta)", p => Rango(p, desde, hasta));

        public Task<List<object?[]>> VentasPorPeriodo(DateTime desde, DateTime hasta, char agrupar) =>
            Leer("SELECT * FROM fn_rep_ventas_por_periodo(@p_desde, @p_hasta, @p_agrupar)", p =>
            {
                Rango(p, desde, hasta);
                p.Add("p_agrupar", NpgsqlDbType.Char).Value = agrupar.ToString();
            });

        public Task<List<object?[]>> VentasPorUsuario(DateTime desde, DateTime hasta) =>
            Leer("SELECT * FROM fn_rep_ventas_por_usuario(@p_desde, @p_hasta)", p => Rango(p, desde, hasta));

        public Task<List<object?[]>> VentasPorCliente(DateTime desde, DateTime hasta) =>
            Leer("SELECT * FROM fn_rep_ventas_por_cliente(@p_desde, @p_hasta)", p => Rango(p, desde, hasta));

        public Task<List<object?[]>> VentasPorCategoria(DateTime desde, DateTime hasta) =>
            Leer("SELECT * FROM fn_rep_ventas_por_categoria(@p_desde, @p_hasta)", p => Rango(p, desde, hasta));

        public Task<List<object?[]>> VentasAnuladas(DateTime desde, DateTime hasta) =>
            Leer("SELECT * FROM fn_rep_ventas_anuladas(@p_desde, @p_hasta)", p => Rango(p, desde, hasta));

        public Task<List<object?[]>> MargenUtilidad(DateTime desde, DateTime hasta, char nivel) =>
            Leer("SELECT * FROM fn_rep_margen_utilidad(@p_desde, @p_hasta, @p_nivel)", p =>
            {
                Rango(p, desde, hasta);
                p.Add("p_nivel", NpgsqlDbType.Char).Value = nivel.ToString();
            });

        public Task<List<object?[]>> StockBajo(char filtro, string? idCategoria) =>
            Leer("SELECT * FROM fn_rep_stock_bajo(@p_filtro, @p_idcategoria)", p =>
            {
                p.Add("p_filtro", NpgsqlDbType.Char).Value = filtro.ToString();
                p.Add("p_idcategoria", NpgsqlDbType.Char).Value = ValorONulo(idCategoria);
            });

        public Task<List<object?[]>> StockValorizado(char nivel, string? idCategoria) =>
            Leer("SELECT * FROM fn_rep_stock_valorizado(@p_nivel, @p_idcategoria)", p =>
            {
                p.Add("p_nivel", NpgsqlDbType.Char).Value = nivel.ToString();
                p.Add("p_idcategoria", NpgsqlDbType.Char).Value = ValorONulo(idCategoria);
            });

        public Task<List<object?[]>> SinMovimiento(int dias, DateTime hoy) =>
            Leer("SELECT * FROM fn_rep_sin_movimiento(@p_dias, @p_hoy)", p =>
            {
                p.Add("p_dias", NpgsqlDbType.Integer).Value = dias;
                p.Add("p_hoy", NpgsqlDbType.Date).Value = hoy.Date;
            });

        public Task<List<object?[]>> MovimientosPorOrigen(DateTime desde, DateTime hasta) =>
            Leer("SELECT * FROM fn_rep_movimientos_por_origen(@p_desde, @p_hasta)", p => Rango(p, desde, hasta));

        public Task<List<object?[]>> Kardex(string idProducto, DateTime desde, DateTime hasta, string? idMaterial, string? idTalla) =>
            Leer("SELECT * FROM fn_rep_kardex(@p_idproducto, @p_desde, @p_hasta, @p_idmaterial, @p_idtalla)", p =>
            {
                p.Add("p_idproducto", NpgsqlDbType.Varchar).Value = idProducto;
                Rango(p, desde, hasta);
                p.Add("p_idmaterial", NpgsqlDbType.Char).Value = ValorONulo(idMaterial);
                p.Add("p_idtalla", NpgsqlDbType.Char).Value = ValorONulo(idTalla);
            });

        public Task<List<object?[]>> CajaCierres(DateTime desde, DateTime hasta, string? codUsuario, bool soloDiferencias) =>
            Leer("SELECT * FROM fn_rep_caja_cierres(@p_desde, @p_hasta, @p_codusuario, @p_solo)", p =>
            {
                Rango(p, desde, hasta);
                p.Add("p_codusuario", NpgsqlDbType.Varchar).Value = ValorONulo(codUsuario);
                p.Add("p_solo", NpgsqlDbType.Boolean).Value = soloDiferencias;
            });

        public Task<List<object?[]>> CajaPorMedio(DateTime desde, DateTime hasta) =>
            Leer("SELECT * FROM fn_rep_caja_por_medio(@p_desde, @p_hasta)", p => Rango(p, desde, hasta));

        public Task<List<object?[]>> CajaMovimientos(DateTime desde, DateTime hasta, char? tipo, string? codTipoPago) =>
            Leer("SELECT * FROM fn_rep_caja_movimientos(@p_desde, @p_hasta, @p_tipo, @p_medio)", p =>
            {
                Rango(p, desde, hasta);
                p.Add("p_tipo", NpgsqlDbType.Char).Value = tipo is null ? DBNull.Value : tipo.Value.ToString();
                p.Add("p_medio", NpgsqlDbType.Char).Value = ValorONulo(codTipoPago);
            });

        public Task<List<object?[]>> CajaMensual(DateTime desde, DateTime hasta) =>
            Leer("SELECT * FROM fn_rep_caja_mensual(@p_desde, @p_hasta)", p => Rango(p, desde, hasta));

        public Task<List<object?[]>> CajaDetalle(long idCaja) =>
            Leer("SELECT * FROM fn_rep_caja_detalle(@p_idcaja)", p => p.Add("p_idcaja", NpgsqlDbType.Bigint).Value = idCaja);

        public Task<List<object?[]>> CambiosPrenda(DateTime desde, DateTime hasta) =>
            Leer("SELECT * FROM fn_rep_cambios_prenda(@p_desde, @p_hasta)", p => Rango(p, desde, hasta));

        public async Task<string?> NombreProducto(string idProducto)
        {
            var filas = await Leer("SELECT descripcion FROM productos WHERE idproducto = @p_id LIMIT 1",
                p => p.Add("p_id", NpgsqlDbType.Varchar).Value = idProducto);
            return filas.Count == 0 ? null : filas[0][0] as string;
        }

        public async Task<string?> NombreCategoria(string idCategoria)
        {
            var filas = await Leer("SELECT descripcion FROM categorias WHERE idcategoria = @p_id",
                p => p.Add("p_id", NpgsqlDbType.Char).Value = idCategoria);
            return filas.Count == 0 ? null : filas[0][0] as string;
        }

        public async Task<string> NombreUsuario(string dni)
        {
            var filas = await Leer("SELECT fn_usuario_nombre_corto(@p_dni)",
                p => p.Add("p_dni", NpgsqlDbType.Varchar).Value = dni);
            return filas.Count == 0 ? dni : filas[0][0] as string ?? dni;
        }
    }
}
