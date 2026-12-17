using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class EmpresaRepository : IEmpresaRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public EmpresaRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        // Misma regla de hora que en el resto de Producto (UTC-5, Kind = Unspecified).
        private static DateTime Ahora() =>
            DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

        private static object Valor(string? texto) => (object?)texto ?? DBNull.Value;

        public async Task<Empresa?> Obtener()
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_empresa_obtener()", conexion);
            await using var lector = await comando.ExecuteReaderAsync();

            if (!await lector.ReadAsync())
            {
                return null;
            }

            string? Texto(string columna)
            {
                var ord = lector.GetOrdinal(columna);
                return lector.IsDBNull(ord) ? null : lector.GetString(ord).Trim();
            }

            return new Empresa
            {
                RazonSocial = Texto("razonsocial") ?? string.Empty,
                NombreComercial = Texto("nombrecomercial"),
                Ruc = Texto("ruc") ?? string.Empty,
                Direccion = Texto("direccion") ?? string.Empty,
                Ubigeo = Texto("ubigeo"),
                Departamento = Texto("departamento"),
                Provincia = Texto("provincia"),
                Distrito = Texto("distrito"),
                Telefono = Texto("telefono"),
                Correo = Texto("correo") ?? string.Empty,
                Moneda = Texto("moneda") ?? string.Empty,
                CodMoneda = Texto("codmoneda") ?? string.Empty,
                Igv = lector.GetDecimal(lector.GetOrdinal("igv")),
                TieneLogo = lector.GetBoolean(lector.GetOrdinal("tienelogo")),
                Regimen = Texto("regimen") ?? "R"
            };
        }

        public async Task Guardar(Empresa e, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT fn_guardar_empresa(@p_razonsocial, @p_nombrecomercial, @p_ruc, @p_direccion, @p_ubigeo,
                         @p_departamento, @p_provincia, @p_distrito, @p_telefono, @p_correo, @p_moneda,
                         @p_codmoneda, @p_igv, @p_regimen, @p_fecha, @p_codusuario)", conexion);
            comando.Parameters.Add("p_razonsocial", NpgsqlDbType.Varchar).Value = Valor(e.RazonSocial);
            comando.Parameters.Add("p_nombrecomercial", NpgsqlDbType.Varchar).Value = Valor(e.NombreComercial);
            comando.Parameters.Add("p_ruc", NpgsqlDbType.Varchar).Value = Valor(e.Ruc);
            comando.Parameters.Add("p_direccion", NpgsqlDbType.Varchar).Value = Valor(e.Direccion);
            comando.Parameters.Add("p_ubigeo", NpgsqlDbType.Varchar).Value = Valor(e.Ubigeo);
            comando.Parameters.Add("p_departamento", NpgsqlDbType.Varchar).Value = Valor(e.Departamento);
            comando.Parameters.Add("p_provincia", NpgsqlDbType.Varchar).Value = Valor(e.Provincia);
            comando.Parameters.Add("p_distrito", NpgsqlDbType.Varchar).Value = Valor(e.Distrito);
            comando.Parameters.Add("p_telefono", NpgsqlDbType.Varchar).Value = Valor(e.Telefono);
            comando.Parameters.Add("p_correo", NpgsqlDbType.Varchar).Value = Valor(e.Correo);
            comando.Parameters.Add("p_moneda", NpgsqlDbType.Varchar).Value = Valor(e.Moneda);
            comando.Parameters.Add("p_codmoneda", NpgsqlDbType.Varchar).Value = Valor(e.CodMoneda);
            comando.Parameters.Add("p_igv", NpgsqlDbType.Numeric).Value = e.Igv;
            comando.Parameters.Add("p_regimen", NpgsqlDbType.Varchar).Value = Valor(e.Regimen);
            comando.Parameters.Add("p_fecha", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            try
            {
                await comando.ExecuteNonQueryAsync();
            }
            catch (PostgresException ex) when (ex.SqlState == "U0010")
            {
                throw new EmpresaInvalidaException(ex.MessageText);
            }
        }

        public async Task<int> GuardarLogo(byte[] logo, string tipoContenido, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_guardar_logo_empresa(@p_logo, @p_logotipo, @p_fecha, @p_codusuario)", conexion);
            comando.Parameters.Add("p_logo", NpgsqlDbType.Bytea).Value = logo;
            comando.Parameters.Add("p_logotipo", NpgsqlDbType.Varchar).Value = tipoContenido;
            comando.Parameters.Add("p_fecha", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0010")
            {
                throw new EmpresaInvalidaException(ex.MessageText);
            }
        }

        public async Task<int> EliminarLogo(string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT fn_eliminar_logo_empresa(@p_fecha, @p_codusuario)", conexion);
            comando.Parameters.Add("p_fecha", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);

            return Convert.ToInt32(await comando.ExecuteScalarAsync());
        }

        public async Task<LogoEmpresa?> ObtenerLogo()
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_empresa_logo()", conexion);
            await using var lector = await comando.ExecuteReaderAsync();

            if (!await lector.ReadAsync())
            {
                return null;
            }

            return new LogoEmpresa
            {
                Logo = lector.GetFieldValue<byte[]>(lector.GetOrdinal("logo")),
                TipoContenido = lector.GetString(lector.GetOrdinal("logotipo"))
            };
        }
    }
}
