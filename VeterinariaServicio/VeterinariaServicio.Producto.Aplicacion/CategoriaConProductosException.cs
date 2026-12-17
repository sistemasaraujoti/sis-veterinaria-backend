namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>La categoría tiene productos: no se puede deshabilitar.</summary>
    public class CategoriaConProductosException : Exception
    {
        public CategoriaConProductosException()
            : base("No se puede deshabilitar la categoría porque tiene productos registrados")
        {
        }
    }
}
