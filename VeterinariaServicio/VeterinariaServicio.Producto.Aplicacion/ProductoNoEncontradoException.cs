namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ProductoNoEncontradoException : Exception
    {
        public ProductoNoEncontradoException()
            : base("No existe un producto con ese código, categoría y talla")
        {
        }

        public ProductoNoEncontradoException(string mensaje) : base(mensaje)
        {
        }
    }
}
