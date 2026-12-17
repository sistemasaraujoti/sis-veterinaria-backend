namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Datos inválidos (mensaje armado por la base de datos, U0010).</summary>
    public class EmpresaInvalidaException : Exception
    {
        public EmpresaInvalidaException(string mensaje) : base(mensaje)
        {
        }
    }

    /// <summary>Todavía no se guardaron los datos de la empresa.</summary>
    public class EmpresaNoConfiguradaException : Exception
    {
        public EmpresaNoConfiguradaException() : base("Todavía no se configuraron los datos de la empresa")
        {
        }
    }
}
