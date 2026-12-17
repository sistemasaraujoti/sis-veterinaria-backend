using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class ClienteRepository : IClienteRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public ClienteRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        // Misma regla de hora que en el resto de Producto (UTC-5, Kind = Unspecified).
        private static DateTime Ahora() =>
            DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

        private static object Valor(string? texto) => (object?)texto ?? DBNull.Value;

        public async Task<List<Cliente>> Listar(bool soloHabilitados = false)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_clientes_lista(@p_solo_habilitados)", conexion);
            comando.Parameters.Add("p_solo_habilitados", NpgsqlDbType.Boolean).Value = soloHabilitados;

            return await Leer(comando);
        }

        public async Task<List<Cliente>> Buscar(string texto, int limite)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_cliente_buscar(@p_texto, @p_limite)", conexion);
            comando.Parameters.Add("p_texto", NpgsqlDbType.Varchar).Value = texto;
            comando.Parameters.Add("p_limite", NpgsqlDbType.Integer).Value = limite;

            return await Leer(comando);
        }

        public async Task<Cliente?> BuscarPorDocumento(string tipoDocumento, string numeroDocumento)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT * FROM sp_buscar_cliente_documento(@p_tipodocumento, @p_numerodocumento)", conexion);
            comando.Parameters.Add("p_tipodocumento", NpgsqlDbType.Char).Value = tipoDocumento;
            comando.Parameters.Add("p_numerodocumento", NpgsqlDbType.Varchar).Value = numeroDocumento;

            return (await Leer(comando)).FirstOrDefault();
        }

        public async Task<long> Registrar(Cliente c, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT fn_insertar_cliente(@p_tipodocumento, @p_numerodocumento, @p_nombres, @p_apellidopaterno,
                         @p_apellidomaterno, @p_razonsocial, @p_nombrecomercial, @p_direccion, @p_ubigeo,
                         @p_email, @p_telefono, @p_fecharegistro, @p_codusuario)", conexion);
            comando.Parameters.Add("p_tipodocumento", NpgsqlDbType.Char).Value = c.TipoDocumento;
            comando.Parameters.Add("p_numerodocumento", NpgsqlDbType.Varchar).Value = c.NumeroDocumento;
            comando.Parameters.Add("p_nombres", NpgsqlDbType.Varchar).Value = Valor(c.Nombres);
            comando.Parameters.Add("p_apellidopaterno", NpgsqlDbType.Varchar).Value = Valor(c.ApellidoPaterno);
            comando.Parameters.Add("p_apellidomaterno", NpgsqlDbType.Varchar).Value = Valor(c.ApellidoMaterno);
            comando.Parameters.Add("p_razonsocial", NpgsqlDbType.Varchar).Value = Valor(c.RazonSocial);
            comando.Parameters.Add("p_nombrecomercial", NpgsqlDbType.Varchar).Value = Valor(c.NombreComercial);
            comando.Parameters.Add("p_direccion", NpgsqlDbType.Varchar).Value = Valor(c.Direccion);
            comando.Parameters.Add("p_ubigeo", NpgsqlDbType.Char).Value = Valor(c.Ubigeo);
            comando.Parameters.Add("p_email", NpgsqlDbType.Varchar).Value = Valor(c.Email);
            comando.Parameters.Add("p_telefono", NpgsqlDbType.Varchar).Value = Valor(c.Telefono);
            comando.Parameters.Add("p_fecharegistro", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            try
            {
                return Convert.ToInt64(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0006")
            {
                throw new ClienteInvalidoException(ex.MessageText);
            }
            catch (PostgresException ex) when (ex.SqlState == "U0007")
            {
                throw new ClienteDuplicadoException(ex.MessageText);
            }
        }

        public async Task<int> Actualizar(Cliente c, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT fn_actualizar_cliente(@p_idcliente, @p_nombres, @p_apellidopaterno, @p_apellidomaterno,
                         @p_razonsocial, @p_nombrecomercial, @p_direccion, @p_ubigeo, @p_email, @p_telefono,
                         @p_fechamodificacion, @p_codusuario)", conexion);
            comando.Parameters.Add("p_idcliente", NpgsqlDbType.Bigint).Value = c.IdCliente;
            comando.Parameters.Add("p_nombres", NpgsqlDbType.Varchar).Value = Valor(c.Nombres);
            comando.Parameters.Add("p_apellidopaterno", NpgsqlDbType.Varchar).Value = Valor(c.ApellidoPaterno);
            comando.Parameters.Add("p_apellidomaterno", NpgsqlDbType.Varchar).Value = Valor(c.ApellidoMaterno);
            comando.Parameters.Add("p_razonsocial", NpgsqlDbType.Varchar).Value = Valor(c.RazonSocial);
            comando.Parameters.Add("p_nombrecomercial", NpgsqlDbType.Varchar).Value = Valor(c.NombreComercial);
            comando.Parameters.Add("p_direccion", NpgsqlDbType.Varchar).Value = Valor(c.Direccion);
            comando.Parameters.Add("p_ubigeo", NpgsqlDbType.Char).Value = Valor(c.Ubigeo);
            comando.Parameters.Add("p_email", NpgsqlDbType.Varchar).Value = Valor(c.Email);
            comando.Parameters.Add("p_telefono", NpgsqlDbType.Varchar).Value = Valor(c.Telefono);
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0006")
            {
                throw new ClienteInvalidoException(ex.MessageText);
            }
        }

        public async Task<int> CambiarEstado(long idCliente, string estado, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_cambiar_estado_cliente(@p_idcliente, @p_estado, @p_fechamodificacion, @p_codusuario)", conexion);
            comando.Parameters.Add("p_idcliente", NpgsqlDbType.Bigint).Value = idCliente;
            comando.Parameters.Add("p_estado", NpgsqlDbType.Char).Value = estado;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            return Convert.ToInt32(await comando.ExecuteScalarAsync());
        }

        private static async Task<List<Cliente>> Leer(NpgsqlCommand comando)
        {
            await using var lector = await comando.ExecuteReaderAsync();

            string? Texto(string columna)
            {
                var ord = lector.GetOrdinal(columna);
                return lector.IsDBNull(ord) ? null : lector.GetString(ord).Trim();
            }

            var clientes = new List<Cliente>();
            while (await lector.ReadAsync())
            {
                clientes.Add(new Cliente
                {
                    IdCliente = lector.GetInt64(lector.GetOrdinal("idcliente")),
                    Codigo = Texto("codigo") ?? string.Empty,
                    TipoDocumento = Texto("tipodocumento") ?? string.Empty,
                    NumeroDocumento = Texto("numerodocumento") ?? string.Empty,
                    NombreCompleto = Texto("nombrecompleto") ?? string.Empty,
                    Nombres = Texto("nombres"),
                    ApellidoPaterno = Texto("apellidopaterno"),
                    ApellidoMaterno = Texto("apellidomaterno"),
                    RazonSocial = Texto("razonsocial"),
                    NombreComercial = Texto("nombrecomercial"),
                    Direccion = Texto("direccion"),
                    Ubigeo = Texto("ubigeo"),
                    Email = Texto("email"),
                    Telefono = Texto("telefono"),
                    Estado = Texto("estado") ?? "1"
                });
            }

            return clientes;
        }
    }
}
