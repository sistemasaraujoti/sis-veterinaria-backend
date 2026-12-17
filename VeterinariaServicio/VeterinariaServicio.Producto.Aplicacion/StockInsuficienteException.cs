namespace VeterinariaServicio.Producto.Aplicacion
{
    public class StockInsuficienteException : Exception
    {
        public StockInsuficienteException()
            : base("La cantidad a quitar es mayor que el stock disponible de esa talla")
        {
        }
    }
}
