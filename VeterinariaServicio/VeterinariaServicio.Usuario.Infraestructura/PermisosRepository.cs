using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Usuario.Aplicacion;
using VeterinariaServicio.Usuario.Aplicacion.Dtos;
using VeterinariaServicio.Usuario.Aplicacion.Interfaces;

namespace VeterinariaServicio.Usuario.Infraestructura
{
    public class PermisosRepository : IPermisosRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public PermisosRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        private static object Nulo(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? DBNull.Value : valor.Trim();

        private static string? Txt(NpgsqlDataReader l, int ord) =>
            l.IsDBNull(ord) ? null : l.GetString(ord).Trim();

        // ------------------------------------------------------------------ usuarios

        public async Task<List<UsuarioListaDto>> ListarUsuarios()
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_usuarios_lista()", conexion);
            await using var l = await comando.ExecuteReaderAsync();

            var oId = l.GetOrdinal("idusuario");
            var oDni = l.GetOrdinal("dni");
            var oCompleto = l.GetOrdinal("nombrecompleto");
            var oNombre = l.GetOrdinal("nombre");
            var oPaterno = l.GetOrdinal("paterno");
            var oMaterno = l.GetOrdinal("materno");
            var oGenero = l.GetOrdinal("genero");
            var oEstado = l.GetOrdinal("estado");
            var oCodPerfil = l.GetOrdinal("codperfil");
            var oPerfil = l.GetOrdinal("perfil");
            var oFecha = l.GetOrdinal("fechacreacion");

            var lista = new List<UsuarioListaDto>();
            while (await l.ReadAsync())
            {
                lista.Add(new UsuarioListaDto
                {
                    IdUsuario = l.GetInt32(oId),
                    Dni = Txt(l, oDni) ?? string.Empty,
                    NombreCompleto = Txt(l, oCompleto) ?? string.Empty,
                    Nombre = Txt(l, oNombre) ?? string.Empty,
                    Paterno = Txt(l, oPaterno) ?? string.Empty,
                    Materno = Txt(l, oMaterno),
                    Genero = Txt(l, oGenero),
                    Estado = Txt(l, oEstado) ?? "1",
                    CodPerfil = Txt(l, oCodPerfil),
                    Perfil = Txt(l, oPerfil),
                    FechaCreacion = l.IsDBNull(oFecha) ? null : l.GetDateTime(oFecha)
                });
            }
            return lista;
        }

        public async Task<int> RegistrarUsuario(string dni, string nombre, string paterno, string? materno, string? genero,
            string clave, string? codPerfil, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_insertar_usuario(@p_dni, @p_nombre, @p_paterno, @p_materno, @p_genero, @p_clave, @p_codperfil, @p_codusuario)",
                conexion);
            comando.Parameters.Add("p_dni", NpgsqlDbType.Varchar).Value = dni;
            comando.Parameters.Add("p_nombre", NpgsqlDbType.Varchar).Value = nombre;
            comando.Parameters.Add("p_paterno", NpgsqlDbType.Varchar).Value = paterno;
            comando.Parameters.Add("p_materno", NpgsqlDbType.Varchar).Value = Nulo(materno);
            comando.Parameters.Add("p_genero", NpgsqlDbType.Char).Value = Nulo(genero);
            comando.Parameters.Add("p_clave", NpgsqlDbType.Varchar).Value = clave;
            comando.Parameters.Add("p_codperfil", NpgsqlDbType.Char).Value = Nulo(codPerfil);
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Nulo(codUsuario);

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0020")
            {
                throw new UsuarioInvalidoException(ex.MessageText);
            }
        }

        public async Task<int> ActualizarUsuario(string dni, string nombre, string paterno, string? materno, string? genero,
            string? clave, string? codPerfil, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_actualizar_usuario(@p_dni, @p_nombre, @p_paterno, @p_materno, @p_genero, @p_clave, @p_codperfil, @p_codusuario)",
                conexion);
            comando.Parameters.Add("p_dni", NpgsqlDbType.Varchar).Value = dni;
            comando.Parameters.Add("p_nombre", NpgsqlDbType.Varchar).Value = nombre;
            comando.Parameters.Add("p_paterno", NpgsqlDbType.Varchar).Value = paterno;
            comando.Parameters.Add("p_materno", NpgsqlDbType.Varchar).Value = Nulo(materno);
            comando.Parameters.Add("p_genero", NpgsqlDbType.Char).Value = Nulo(genero);
            // La clave NO se recorta: se guarda tal cual la escribio el usuario.
            comando.Parameters.Add("p_clave", NpgsqlDbType.Varchar).Value = string.IsNullOrEmpty(clave) ? DBNull.Value : clave;
            comando.Parameters.Add("p_codperfil", NpgsqlDbType.Char).Value = Nulo(codPerfil);
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Nulo(codUsuario);

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0020")
            {
                throw new UsuarioInvalidoException(ex.MessageText);
            }
        }

        public async Task<int> CambiarEstadoUsuario(string dni, string estado, string? dniActor)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_cambiar_estado_usuario(@p_dni, @p_estado, @p_dni_actor)", conexion);
            comando.Parameters.Add("p_dni", NpgsqlDbType.Varchar).Value = dni;
            comando.Parameters.Add("p_estado", NpgsqlDbType.Char).Value = estado;
            comando.Parameters.Add("p_dni_actor", NpgsqlDbType.Varchar).Value = Nulo(dniActor);

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0020")
            {
                throw new UsuarioInvalidoException(ex.MessageText);
            }
        }

        // ------------------------------------------------------------------ perfiles

        public async Task<List<PerfilDto>> ListarPerfiles()
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_perfiles_lista()", conexion);
            await using var l = await comando.ExecuteReaderAsync();

            var oCod = l.GetOrdinal("codperfil");
            var oNombre = l.GetOrdinal("nombre");
            var oEstado = l.GetOrdinal("estado");
            var oMenus = l.GetOrdinal("menus");
            var oUsuarios = l.GetOrdinal("usuarios");

            var lista = new List<PerfilDto>();
            while (await l.ReadAsync())
            {
                lista.Add(new PerfilDto
                {
                    CodPerfil = Txt(l, oCod) ?? string.Empty,
                    Nombre = Txt(l, oNombre) ?? string.Empty,
                    Estado = Txt(l, oEstado) ?? "1",
                    Menus = l.GetInt64(oMenus),
                    Usuarios = l.GetInt64(oUsuarios)
                });
            }
            return lista;
        }

        public async Task<string> RegistrarPerfil(string nombre, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT fn_insertar_perfil(@p_nombre, @p_codusuario)", conexion);
            comando.Parameters.Add("p_nombre", NpgsqlDbType.Varchar).Value = nombre;
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Nulo(codUsuario);

            try
            {
                return Convert.ToString(await comando.ExecuteScalarAsync())!.Trim();
            }
            catch (PostgresException ex) when (ex.SqlState == "U0019")
            {
                throw new PerfilInvalidoException(ex.MessageText);
            }
        }

        public async Task<int> ActualizarPerfil(string codPerfil, string nombre, string estado, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_actualizar_perfil(@p_codperfil, @p_nombre, @p_estado, @p_codusuario)", conexion);
            comando.Parameters.Add("p_codperfil", NpgsqlDbType.Char).Value = codPerfil;
            comando.Parameters.Add("p_nombre", NpgsqlDbType.Varchar).Value = nombre;
            comando.Parameters.Add("p_estado", NpgsqlDbType.Char).Value = estado;
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Nulo(codUsuario);

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0019")
            {
                throw new PerfilInvalidoException(ex.MessageText);
            }
        }

        // ------------------------------------------------------------------ menus por perfil

        public async Task<List<PermisoMenuDto>> ListarMenus()
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_permisos_menus_lista()", conexion);
            await using var l = await comando.ExecuteReaderAsync();

            var oCod = l.GetOrdinal("codmenu");
            var oNombre = l.GetOrdinal("nombremenu");
            var oNivel = l.GetOrdinal("nivel");
            var oUrl = l.GetOrdinal("url");

            var lista = new List<PermisoMenuDto>();
            while (await l.ReadAsync())
            {
                lista.Add(new PermisoMenuDto
                {
                    CodMenu = Txt(l, oCod) ?? string.Empty,
                    NombreMenu = Txt(l, oNombre),
                    Nivel = Txt(l, oNivel),
                    Url = Txt(l, oUrl)
                });
            }
            return lista;
        }

        public async Task<List<string>> ListarMenusDePerfil(string codPerfil)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_perfil_menus(@p_codperfil)", conexion);
            comando.Parameters.Add("p_codperfil", NpgsqlDbType.Char).Value = codPerfil;
            await using var l = await comando.ExecuteReaderAsync();

            var lista = new List<string>();
            while (await l.ReadAsync())
            {
                lista.Add(l.GetString(0).Trim());
            }
            return lista;
        }

        public async Task<int> GuardarMenusDePerfil(string codPerfil, IEnumerable<string> codMenus, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_guardar_perfil_menus(@p_codperfil, @p_codmenus, @p_codusuario)", conexion);
            comando.Parameters.Add("p_codperfil", NpgsqlDbType.Char).Value = codPerfil;
            comando.Parameters.Add("p_codmenus", NpgsqlDbType.Array | NpgsqlDbType.Text).Value =
                codMenus.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct().ToArray();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Nulo(codUsuario);

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0019")
            {
                throw new PerfilInvalidoException(ex.MessageText);
            }
        }
    }
}
