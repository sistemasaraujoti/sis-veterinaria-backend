using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class ComprobanteSerieRepository : IComprobanteSerieRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public ComprobanteSerieRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        // Misma regla de hora que en el resto de Producto (UTC-5, Kind = Unspecified).
        private static DateTime Ahora() =>
            DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

        private static object Valor(string? texto) => (object?)texto ?? DBNull.Value;

        public async Task<List<ComprobanteSerie>> Listar(string? codigo = null, bool soloHabilitadas = false)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT * FROM sp_comprobante_serie_lista(@p_codigo, @p_solo_habilitadas)", conexion);
            comando.Parameters.Add("p_codigo", NpgsqlDbType.Varchar).Value = Valor(codigo);
            comando.Parameters.Add("p_solo_habilitadas", NpgsqlDbType.Boolean).Value = soloHabilitadas;

            await using var lector = await comando.ExecuteReaderAsync();

            string Texto(string columna) => lector.GetString(lector.GetOrdinal(columna)).Trim();

            var series = new List<ComprobanteSerie>();
            while (await lector.ReadAsync())
            {
                series.Add(new ComprobanteSerie
                {
                    Codigo = Texto("codigo"),
                    Descripcion = Texto("descripcion"),
                    Serie = Texto("serie"),
                    Correlativo = lector.GetInt32(lector.GetOrdinal("correlativo")),
                    Siguiente = lector.GetInt32(lector.GetOrdinal("siguiente")),
                    Estado = Texto("estado")
                });
            }

            return series;
        }

        public async Task<string> Registrar(string codigo, string serie, int correlativoInicial, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT fn_insertar_serie(@p_codigo, @p_serie, @p_correlativo_inicial, @p_fecharegistro, @p_codusuario)",
                conexion);
            comando.Parameters.Add("p_codigo", NpgsqlDbType.Varchar).Value = codigo;
            comando.Parameters.Add("p_serie", NpgsqlDbType.Varchar).Value = serie;
            comando.Parameters.Add("p_correlativo_inicial", NpgsqlDbType.Integer).Value = correlativoInicial;
            comando.Parameters.Add("p_fecharegistro", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            try
            {
                return Convert.ToString(await comando.ExecuteScalarAsync())!.Trim();
            }
            catch (PostgresException ex) when (ex.SqlState == "U0013")
            {
                throw new ComprobanteSerieInvalidaException(ex.MessageText);
            }
        }

        public async Task<int> Actualizar(string codigo, string serieActual, string serieNueva, int correlativo, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT fn_actualizar_serie(@p_codigo, @p_serie_actual, @p_serie_nueva, @p_correlativo,
                         @p_fechamodificacion, @p_codusuario)", conexion);
            comando.Parameters.Add("p_codigo", NpgsqlDbType.Varchar).Value = codigo;
            comando.Parameters.Add("p_serie_actual", NpgsqlDbType.Varchar).Value = serieActual;
            comando.Parameters.Add("p_serie_nueva", NpgsqlDbType.Varchar).Value = serieNueva;
            comando.Parameters.Add("p_correlativo", NpgsqlDbType.Integer).Value = correlativo;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0013")
            {
                throw new ComprobanteSerieInvalidaException(ex.MessageText);
            }
        }

        public async Task<int> CambiarEstado(string codigo, string serie, string estado, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_cambiar_estado_serie(@p_codigo, @p_serie, @p_estado, @p_fechamodificacion, @p_codusuario)",
                conexion);
            comando.Parameters.Add("p_codigo", NpgsqlDbType.Varchar).Value = codigo;
            comando.Parameters.Add("p_serie", NpgsqlDbType.Varchar).Value = serie;
            comando.Parameters.Add("p_estado", NpgsqlDbType.Char).Value = estado;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            return Convert.ToInt32(await comando.ExecuteScalarAsync());
        }
    }
}
