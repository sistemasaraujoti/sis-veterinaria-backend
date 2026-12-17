namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Se llegó al máximo de colores que admite el id de 3 dígitos.</summary>
    public class ColorLimiteException : Exception
    {
        public ColorLimiteException(string mensaje) : base(mensaje)
        {
        }
    }
}
