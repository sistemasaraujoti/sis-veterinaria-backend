using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class ColorRepository : IColorRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public ColorRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        // Misma regla de hora que en Producto (UTC-5, Kind = Unspecified).
        private static DateTime Ahora() =>
            DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

        public async Task<List<Color>> Listar(bool soloHabilitados = false)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_colores_lista(@p_solo_habilitados)", conexion);
            comando.Parameters.Add("p_solo_habilitados", NpgsqlDbType.Boolean).Value = soloHabilitados;
            await using var lector = await comando.ExecuteReaderAsync();

            var ordId = lector.GetOrdinal("idcolor");
            var ordDescripcion = lector.GetOrdinal("descripcion");
            var ordHex = lector.GetOrdinal("hex");
            var ordFamilia = lector.GetOrdinal("familia");
            var ordEstado = lector.GetOrdinal("estado");

            var colores = new List<Color>();
            while (await lector.ReadAsync())
            {
                colores.Add(new Color
                {
                    IdColor = lector.GetString(ordId).Trim(),
                    Descripcion = lector.GetString(ordDescripcion),
                    Hex = lector.GetString(ordHex).Trim(),
                    Familia = lector.GetString(ordFamilia),
                    Estado = lector.GetString(ordEstado).Trim()
                });
            }

            return colores;
        }

        public async Task<string?> BuscarPorHex(string hex, string? excluirId = null)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT fn_buscar_color_por_hex(@p_hex, @p_excluir)", conexion);
            comando.Parameters.Add("p_hex", NpgsqlDbType.Varchar).Value = hex;
            comando.Parameters.Add("p_excluir", NpgsqlDbType.Char).Value = (object?)excluirId ?? DBNull.Value;

            var nombre = await comando.ExecuteScalarAsync();
            return nombre is null or DBNull ? null : Convert.ToString(nombre);
        }

        public async Task<string> Registrar(string descripcion, string hex, string familia, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_insertar_color(@p_descripcion, @p_hex, @p_familia, @p_fecharegistro, @p_codusuario)", conexion);
            comando.Parameters.Add("p_descripcion", NpgsqlDbType.Varchar).Value = descripcion;
            comando.Parameters.Add("p_hex", NpgsqlDbType.Varchar).Value = hex;
            comando.Parameters.Add("p_familia", NpgsqlDbType.Varchar).Value = familia;
            comando.Parameters.Add("p_fecharegistro", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)codUsuario ?? DBNull.Value;

            try
            {
                var id = await comando.ExecuteScalarAsync();
                return Convert.ToString(id)!.Trim();
            }
            catch (PostgresException ex) when (ex.SqlState == "U0017")
            {
                throw new ColorDuplicadoException(ex.MessageText);
            }
            catch (PostgresException ex) when (ex.SqlState == "U0018")
            {
                throw new ColorLimiteException(ex.MessageText);
            }
        }

        public async Task<int> Actualizar(string idColor, string descripcion, string hex, string familia, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_actualizar_color(@p_idcolor, @p_descripcion, @p_hex, @p_familia, @p_fechamodificacion, @p_codusuario)", conexion);
            comando.Parameters.Add("p_idcolor", NpgsqlDbType.Char).Value = idColor;
            comando.Parameters.Add("p_descripcion", NpgsqlDbType.Varchar).Value = descripcion;
            comando.Parameters.Add("p_hex", NpgsqlDbType.Varchar).Value = hex;
            comando.Parameters.Add("p_familia", NpgsqlDbType.Varchar).Value = familia;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)codUsuario ?? DBNull.Value;

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0017")
            {
                throw new ColorDuplicadoException(ex.MessageText);
            }
        }

        public async Task<int> CambiarEstado(string idColor, string estado, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_cambiar_estado_color(@p_idcolor, @p_estado, @p_fechamodificacion, @p_codusuario)", conexion);
            comando.Parameters.Add("p_idcolor", NpgsqlDbType.Char).Value = idColor;
            comando.Parameters.Add("p_estado", NpgsqlDbType.Char).Value = estado;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)codUsuario ?? DBNull.Value;

            return Convert.ToInt32(await comando.ExecuteScalarAsync());
        }
    }
}
