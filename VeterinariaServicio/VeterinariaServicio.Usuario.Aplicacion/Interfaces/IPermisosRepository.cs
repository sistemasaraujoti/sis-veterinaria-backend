using VeterinariaServicio.Usuario.Aplicacion.Dtos;

namespace VeterinariaServicio.Usuario.Aplicacion.Interfaces
{
    /// <summary>
    /// Pantalla Permisos (G03): usuarios, perfiles y menus por perfil. Lanza PerfilInvalidoException (U0019)
    /// o UsuarioInvalidoException (U0020) cuando la base rechaza la operacion.
    /// </summary>
    public interface IPermisosRepository
    {
        Task<List<UsuarioListaDto>> ListarUsuarios();
        /// <summary>Devuelve el idusuario nuevo.</summary>
        Task<int> RegistrarUsuario(string dni, string nombre, string paterno, string? materno, string? genero, string clave, string? codPerfil, string? codUsuario);
        /// <summary>clave nula o vacia = no cambia. Devuelve 1 (ok) o 0 (no existe).</summary>
        Task<int> ActualizarUsuario(string dni, string nombre, string paterno, string? materno, string? genero, string? clave, string? codPerfil, string? codUsuario);
        /// <summary>Devuelve 1 (ok) o 0 (no existe).</summary>
        Task<int> CambiarEstadoUsuario(string dni, string estado, string? dniActor);

        Task<List<PerfilDto>> ListarPerfiles();
        /// <summary>Devuelve el codigo nuevo (01, 02, ...).</summary>
        Task<string> RegistrarPerfil(string nombre, string? codUsuario);
        /// <summary>Devuelve 1 (ok) o 0 (no existe).</summary>
        Task<int> ActualizarPerfil(string codPerfil, string nombre, string estado, string? codUsuario);

        Task<List<PermisoMenuDto>> ListarMenus();
        Task<List<string>> ListarMenusDePerfil(string codPerfil);
        /// <summary>Reemplaza los menus del perfil. Devuelve cuantos usuarios se actualizaron.</summary>
        Task<int> GuardarMenusDePerfil(string codPerfil, IEnumerable<string> codMenus, string? codUsuario);
    }
}
