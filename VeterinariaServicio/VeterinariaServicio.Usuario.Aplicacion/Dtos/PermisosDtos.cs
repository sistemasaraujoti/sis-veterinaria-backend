namespace VeterinariaServicio.Usuario.Aplicacion.Dtos
{
    /// <summary>Usuario para la pantalla Permisos. Nunca incluye la clave.</summary>
    public class UsuarioListaDto
    {
        public int IdUsuario { get; set; }
        public string Dni { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Paterno { get; set; } = string.Empty;
        public string? Materno { get; set; }
        public string? Genero { get; set; }
        public string Estado { get; set; } = "1";
        public string? CodPerfil { get; set; }
        public string? Perfil { get; set; }
        public DateTime? FechaCreacion { get; set; }
    }

    public class PerfilDto
    {
        public string CodPerfil { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Estado { get; set; } = "1";
        public long Menus { get; set; }
        public long Usuarios { get; set; }
    }

    /// <summary>Un menu del arbol de casillas (nivel 1 = padre, 2 = hijo).</summary>
    public class PermisoMenuDto
    {
        public string CodMenu { get; set; } = string.Empty;
        public string? NombreMenu { get; set; }
        public string? Nivel { get; set; }
        public string? Url { get; set; }
    }
}
