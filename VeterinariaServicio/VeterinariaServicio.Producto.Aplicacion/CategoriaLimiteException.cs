namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Se llegó al máximo de categorías que admite el id de 3 dígitos.</summary>
    public class CategoriaLimiteException : Exception
    {
        public CategoriaLimiteException(string mensaje) : base(mensaje)
        {
        }
    }
}
