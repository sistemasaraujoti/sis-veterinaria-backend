namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Se llegó al máximo de materiales que admite el id de 3 dígitos.</summary>
    public class MaterialLimiteException : Exception
    {
        public MaterialLimiteException(string mensaje) : base(mensaje)
        {
        }
    }
}
