namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Ya existe un color con ese nombre (mensaje armado por la base de datos).</summary>
    public class ColorDuplicadoException : Exception
    {
        public ColorDuplicadoException(string mensaje) : base(mensaje)
        {
        }
    }
}
