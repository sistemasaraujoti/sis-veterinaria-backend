namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Ya existe una categoría con ese nombre (mensaje armado por la base de datos).</summary>
    public class CategoriaDuplicadaException : Exception
    {
        public CategoriaDuplicadaException(string mensaje) : base(mensaje)
        {
        }
    }
}
