namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Datos inválidos (mensaje armado por la base de datos, U0008).</summary>
    public class ProveedorInvalidoException : Exception
    {
        public ProveedorInvalidoException(string mensaje) : base(mensaje)
        {
        }
    }

    /// <summary>Ya existe un proveedor con ese RUC (U0009).</summary>
    public class ProveedorDuplicadoException : Exception
    {
        public ProveedorDuplicadoException(string mensaje) : base(mensaje)
        {
        }
    }

    public class ProveedorNoEncontradoException : Exception
    {
        public ProveedorNoEncontradoException() : base("No existe un proveedor con ese código")
        {
        }
    }

    /// <summary>El proveedor genérico "PROVEEDORES VARIOS" no se edita ni se deshabilita.</summary>
    public class ProveedorGenericoException : Exception
    {
        public ProveedorGenericoException() : base("El proveedor genérico no se puede modificar")
        {
        }
    }
}
