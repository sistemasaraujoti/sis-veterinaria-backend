namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>El material tiene productos: no se puede deshabilitar.</summary>
    public class MaterialConProductosException : Exception
    {
        public MaterialConProductosException()
            : base("No se puede deshabilitar el material porque tiene productos registrados")
        {
        }
    }
}
