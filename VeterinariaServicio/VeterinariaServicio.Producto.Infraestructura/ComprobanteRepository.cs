using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class ComprobanteRepository : IComprobanteRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public ComprobanteRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        // Misma regla de hora que en el resto de Producto (UTC-5, Kind = Unspecified).
        private static DateTime Ahora() =>
            DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

        private static object Valor(string? texto) => (object?)texto ?? DBNull.Value;

        public async Task<List<Comprobante>> Listar(bool soloHabilitados = false)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_comprobantes_lista(@p_solo_habilitados)", conexion);
            comando.Parameters.Add("p_solo_habilitados", NpgsqlDbType.Boolean).Value = soloHabilitados;

            await using var lector = await comando.ExecuteReaderAsync();

            string? Texto(string columna)
            {
                var ord = lector.GetOrdinal(columna);
                return lector.IsDBNull(ord) ? null : lector.GetString(ord).Trim();
            }

            var comprobantes = new List<Comprobante>();
            while (await lector.ReadAsync())
            {
                comprobantes.Add(new Comprobante
                {
                    Codigo = Texto("codigo") ?? string.Empty,
                    Descripcion = Texto("descripcion") ?? string.Empty,
                    PrefijoSerie = Texto("prefijoserie"),
                    EsSunat = lector.GetBoolean(lector.GetOrdinal("essunat")),
                    RequiereRuc = lector.GetBoolean(lector.GetOrdinal("requiereruc")),
                    Estado = Texto("estado") ?? "1"
                });
            }

            return comprobantes;
        }

        public async Task<string> Registrar(Comprobante c, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT fn_insertar_comprobante(@p_codigo, @p_descripcion, @p_prefijoserie, @p_essunat,
                         @p_requiereruc, @p_fecharegistro, @p_codusuario)", conexion);
            comando.Parameters.Add("p_codigo", NpgsqlDbType.Varchar).Value = Valor(c.Codigo);
            comando.Parameters.Add("p_descripcion", NpgsqlDbType.Varchar).Value = Valor(c.Descripcion);
            comando.Parameters.Add("p_prefijoserie", NpgsqlDbType.Varchar).Value = Valor(c.PrefijoSerie);
            comando.Parameters.Add("p_essunat", NpgsqlDbType.Boolean).Value = c.EsSunat;
            comando.Parameters.Add("p_requiereruc", NpgsqlDbType.Boolean).Value = c.RequiereRuc;
            comando.Parameters.Add("p_fecharegistro", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            try
            {
                return Convert.ToString(await comando.ExecuteScalarAsync())!.Trim();
            }
            catch (PostgresException ex) when (ex.SqlState == "U0011")
            {
                throw new ComprobanteInvalidoException(ex.MessageText);
            }
            catch (PostgresException ex) when (ex.SqlState == "U0012")
            {
                throw new ComprobanteDuplicadoException(ex.MessageText);
            }
        }

        public async Task<int> Actualizar(Comprobante c, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT fn_actualizar_comprobante(@p_codigo, @p_descripcion, @p_prefijoserie, @p_essunat,
                         @p_requiereruc, @p_fechamodificacion, @p_codusuario)", conexion);
            comando.Parameters.Add("p_codigo", NpgsqlDbType.Varchar).Value = Valor(c.Codigo);
            comando.Parameters.Add("p_descripcion", NpgsqlDbType.Varchar).Value = Valor(c.Descripcion);
            comando.Parameters.Add("p_prefijoserie", NpgsqlDbType.Varchar).Value = Valor(c.PrefijoSerie);
            comando.Parameters.Add("p_essunat", NpgsqlDbType.Boolean).Value = c.EsSunat;
            comando.Parameters.Add("p_requiereruc", NpgsqlDbType.Boolean).Value = c.RequiereRuc;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0011")
            {
                throw new ComprobanteInvalidoException(ex.MessageText);
            }
            catch (PostgresException ex) when (ex.SqlState == "U0012")
            {
                throw new ComprobanteDuplicadoException(ex.MessageText);
            }
        }

        public async Task<int> CambiarEstado(string codigo, string estado, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_cambiar_estado_comprobante(@p_codigo, @p_estado, @p_fechamodificacion, @p_codusuario)", conexion);
            comando.Parameters.Add("p_codigo", NpgsqlDbType.Varchar).Value = codigo;
            comando.Parameters.Add("p_estado", NpgsqlDbType.Char).Value = estado;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            return Convert.ToInt32(await comando.ExecuteScalarAsync());
        }
    }
}
