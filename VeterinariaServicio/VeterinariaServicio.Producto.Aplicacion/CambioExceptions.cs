namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Cambio de prenda inválido (plazo, precio, stock, caja cerrada, etc.; mensaje armado por la base, U0016).</summary>
    public class CambioInvalidoException : Exception
    {
        public CambioInvalidoException(string mensaje) : base(mensaje)
        {
        }
    }
}
