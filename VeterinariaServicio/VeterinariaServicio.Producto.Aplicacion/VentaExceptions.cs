namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Venta inválida (stock, cliente, pago, producto, etc.; mensaje armado por la base, U0014).</summary>
    public class VentaInvalidaException : Exception
    {
        public VentaInvalidaException(string mensaje) : base(mensaje)
        {
        }
    }
}
