namespace VeterinariaServicio.Usuario.Aplicacion
{
    /// <summary>Perfil invalido, repetido o regla de perfiles (mensaje armado por la base, U0019).</summary>
    public class PerfilInvalidoException : Exception
    {
        public PerfilInvalidoException(string mensaje) : base(mensaje) { }
    }

    /// <summary>Usuario invalido, DNI repetido o regla de administrador (mensaje armado por la base, U0020).</summary>
    public class UsuarioInvalidoException : Exception
    {
        public UsuarioInvalidoException(string mensaje) : base(mensaje) { }
    }

    public class PerfilNoEncontradoException : Exception
    {
        public PerfilNoEncontradoException() : base("El perfil no existe") { }
    }

    public class UsuarioNoEncontradoException : Exception
    {
        public UsuarioNoEncontradoException() : base("El usuario no existe") { }
    }
}
