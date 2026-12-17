using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class ProveedorRepository : IProveedorRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public ProveedorRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        // Misma regla de hora que en el resto de Producto (UTC-5, Kind = Unspecified).
        private static DateTime Ahora() =>
            DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

        private static object Valor(string? texto) => (object?)texto ?? DBNull.Value;

        public async Task<List<Proveedor>> Listar(bool soloHabilitados = false)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_proveedores_lista(@p_solo_habilitados)", conexion);
            comando.Parameters.Add("p_solo_habilitados", NpgsqlDbType.Boolean).Value = soloHabilitados;

            return await Leer(comando);
        }

        public async Task<Proveedor?> BuscarPorRuc(string ruc)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_buscar_proveedor_ruc(@p_ruc)", conexion);
            comando.Parameters.Add("p_ruc", NpgsqlDbType.Varchar).Value = ruc;

            return (await Leer(comando)).FirstOrDefault();
        }

        public async Task<string> Registrar(Proveedor p, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT fn_insertar_proveedor(@p_ruc, @p_razonsocial, @p_direccion, @p_telefono, @p_correo,
                         @p_fecreg, @p_codusuario)", conexion);
            comando.Parameters.Add("p_ruc", NpgsqlDbType.Varchar).Value = p.Ruc;
            comando.Parameters.Add("p_razonsocial", NpgsqlDbType.Varchar).Value = Valor(p.RazonSocial);
            comando.Parameters.Add("p_direccion", NpgsqlDbType.Varchar).Value = Valor(p.Direccion);
            comando.Parameters.Add("p_telefono", NpgsqlDbType.Varchar).Value = Valor(p.Telefono);
            comando.Parameters.Add("p_correo", NpgsqlDbType.Varchar).Value = Valor(p.Correo);
            comando.Parameters.Add("p_fecreg", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            try
            {
                return Convert.ToString(await comando.ExecuteScalarAsync())!.Trim();
            }
            catch (PostgresException ex) when (ex.SqlState == "U0008")
            {
                throw new ProveedorInvalidoException(ex.MessageText);
            }
            catch (PostgresException ex) when (ex.SqlState == "U0009")
            {
                throw new ProveedorDuplicadoException(ex.MessageText);
            }
        }

        public async Task<int> Actualizar(Proveedor p, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT fn_actualizar_proveedor(@p_codproveedor, @p_razonsocial, @p_direccion, @p_telefono,
                         @p_correo, @p_fecmod, @p_codusuario)", conexion);
            comando.Parameters.Add("p_codproveedor", NpgsqlDbType.Varchar).Value = p.CodProveedor;
            comando.Parameters.Add("p_razonsocial", NpgsqlDbType.Varchar).Value = Valor(p.RazonSocial);
            comando.Parameters.Add("p_direccion", NpgsqlDbType.Varchar).Value = Valor(p.Direccion);
            comando.Parameters.Add("p_telefono", NpgsqlDbType.Varchar).Value = Valor(p.Telefono);
            comando.Parameters.Add("p_correo", NpgsqlDbType.Varchar).Value = Valor(p.Correo);
            comando.Parameters.Add("p_fecmod", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0008")
            {
                throw new ProveedorInvalidoException(ex.MessageText);
            }
        }

        public async Task<int> CambiarEstado(string codProveedor, string estado, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_cambiar_estado_proveedor(@p_codproveedor, @p_estado, @p_fecmod, @p_codusuario)", conexion);
            comando.Parameters.Add("p_codproveedor", NpgsqlDbType.Varchar).Value = codProveedor;
            comando.Parameters.Add("p_estado", NpgsqlDbType.Char).Value = estado;
            comando.Parameters.Add("p_fecmod", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            return Convert.ToInt32(await comando.ExecuteScalarAsync());
        }

        private static async Task<List<Proveedor>> Leer(NpgsqlCommand comando)
        {
            await using var lector = await comando.ExecuteReaderAsync();

            string? Texto(string columna)
            {
                var ord = lector.GetOrdinal(columna);
                return lector.IsDBNull(ord) ? null : lector.GetString(ord).Trim();
            }

            var proveedores = new List<Proveedor>();
            while (await lector.ReadAsync())
            {
                proveedores.Add(new Proveedor
                {
                    CodProveedor = Texto("codproveedor") ?? string.Empty,
                    Ruc = Texto("ruc") ?? string.Empty,
                    RazonSocial = Texto("razonsocial") ?? string.Empty,
                    Direccion = Texto("direccion"),
                    Telefono = Texto("telefono"),
                    Correo = Texto("correo"),
                    Estado = Texto("estado") ?? "1"
                });
            }

            return proveedores;
        }
    }
}
