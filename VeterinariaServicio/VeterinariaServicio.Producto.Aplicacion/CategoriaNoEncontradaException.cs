namespace VeterinariaServicio.Producto.Aplicacion
{
    public class CategoriaNoEncontradaException : Exception
    {
        public CategoriaNoEncontradaException() : base("No existe una categoría con ese código")
        {
        }
    }
}
