namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>El comprobante o el día pedido no se puede convertir a XML de SUNAT (nota de venta, anulada, sin boletas, etc.).</summary>
    public class SunatInvalidoException : Exception
    {
        public SunatInvalidoException(string mensaje) : base(mensaje)
        {
        }
    }
}
