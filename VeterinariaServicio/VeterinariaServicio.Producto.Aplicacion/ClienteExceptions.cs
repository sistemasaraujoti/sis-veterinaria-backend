namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Datos inválidos (mensaje armado por la base de datos, U0006).</summary>
    public class ClienteInvalidoException : Exception
    {
        public ClienteInvalidoException(string mensaje) : base(mensaje)
        {
        }
    }

    /// <summary>Ya existe un cliente con ese documento (U0007).</summary>
    public class ClienteDuplicadoException : Exception
    {
        public ClienteDuplicadoException(string mensaje) : base(mensaje)
        {
        }
    }

    public class ClienteNoEncontradoException : Exception
    {
        public ClienteNoEncontradoException() : base("No existe un cliente con ese código")
        {
        }
    }

    /// <summary>El cliente genérico "CLIENTES VARIOS" no se edita ni se deshabilita.</summary>
    public class ClienteGenericoException : Exception
    {
        public ClienteGenericoException() : base("El cliente genérico no se puede modificar")
        {
        }
    }
}
