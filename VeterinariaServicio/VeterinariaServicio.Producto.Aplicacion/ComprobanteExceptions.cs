namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Datos inválidos (mensaje armado por la base de datos, U0011).</summary>
    public class ComprobanteInvalidoException : Exception
    {
        public ComprobanteInvalidoException(string mensaje) : base(mensaje)
        {
        }
    }

    /// <summary>Ya existe un comprobante con ese código o esa descripción (U0012).</summary>
    public class ComprobanteDuplicadoException : Exception
    {
        public ComprobanteDuplicadoException(string mensaje) : base(mensaje)
        {
        }
    }

    public class ComprobanteNoEncontradoException : Exception
    {
        public ComprobanteNoEncontradoException() : base("No existe un comprobante con ese código")
        {
        }
    }

    /// <summary>Serie inválida, repetida, inexistente o con el correlativo agotado (mensaje de la base, U0013).</summary>
    public class ComprobanteSerieInvalidaException : Exception
    {
        public ComprobanteSerieInvalidaException(string mensaje) : base(mensaje)
        {
        }
    }

    public class ComprobanteSerieNoEncontradaException : Exception
    {
        public ComprobanteSerieNoEncontradaException() : base("No existe esa serie para ese comprobante")
        {
        }
    }
}
