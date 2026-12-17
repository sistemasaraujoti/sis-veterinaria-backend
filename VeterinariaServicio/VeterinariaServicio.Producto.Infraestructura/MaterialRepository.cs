using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class MaterialRepository : IMaterialRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public MaterialRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        public async Task<List<Material>> Listar(bool soloHabilitados = false)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_materiales_lista(@p_solo_habilitados)", conexion);
            comando.Parameters.Add("p_solo_habilitados", NpgsqlDbType.Boolean).Value = soloHabilitados;
            await using var lector = await comando.ExecuteReaderAsync();

            var ordIdMaterial = lector.GetOrdinal("idmaterial");
            var ordDescripcion = lector.GetOrdinal("descripcion");
            var ordEstado = lector.GetOrdinal("estado");

            var materiales = new List<Material>();
            while (await lector.ReadAsync())
            {
                materiales.Add(new Material
                {
                    IdMaterial = lector.GetString(ordIdMaterial).Trim(),
                    Descripcion = lector.IsDBNull(ordDescripcion) ? null : lector.GetString(ordDescripcion),
                    Estado = lector.GetString(ordEstado).Trim()
                });
            }

            return materiales;
        }

        // Misma regla de hora que en Producto (UTC-5, Kind = Unspecified).
        private static DateTime Ahora() =>
            DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

        public async Task<string> Registrar(string descripcion, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_insertar_material(@p_descripcion, @p_fecharegistro, @p_codusuario)", conexion);
            comando.Parameters.Add("p_descripcion", NpgsqlDbType.Varchar).Value = descripcion;
            comando.Parameters.Add("p_fecharegistro", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)codUsuario ?? DBNull.Value;

            try
            {
                var id = await comando.ExecuteScalarAsync();
                return Convert.ToString(id)!.Trim();
            }
            catch (PostgresException ex) when (ex.SqlState == "U0004")
            {
                throw new MaterialDuplicadoException(ex.MessageText);
            }
            catch (PostgresException ex) when (ex.SqlState == "U0005")
            {
                throw new MaterialLimiteException(ex.MessageText);
            }
        }

        public async Task<int> Actualizar(string idMaterial, string descripcion, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_actualizar_material(@p_idmaterial, @p_descripcion, @p_fechamodificacion, @p_codusuario)", conexion);
            comando.Parameters.Add("p_idmaterial", NpgsqlDbType.Char).Value = idMaterial;
            comando.Parameters.Add("p_descripcion", NpgsqlDbType.Varchar).Value = descripcion;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)codUsuario ?? DBNull.Value;

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0004")
            {
                throw new MaterialDuplicadoException(ex.MessageText);
            }
        }

        public async Task<int> CambiarEstado(string idMaterial, string estado, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_cambiar_estado_material(@p_idmaterial, @p_estado, @p_fechamodificacion, @p_codusuario)", conexion);
            comando.Parameters.Add("p_idmaterial", NpgsqlDbType.Char).Value = idMaterial;
            comando.Parameters.Add("p_estado", NpgsqlDbType.Char).Value = estado;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)codUsuario ?? DBNull.Value;

            return Convert.ToInt32(await comando.ExecuteScalarAsync());
        }
    }
}
