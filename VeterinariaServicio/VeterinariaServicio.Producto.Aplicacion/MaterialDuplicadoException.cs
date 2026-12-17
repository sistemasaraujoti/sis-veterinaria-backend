namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Ya existe un material con ese nombre (mensaje armado por la base de datos).</summary>
    public class MaterialDuplicadoException : Exception
    {
        public MaterialDuplicadoException(string mensaje) : base(mensaje)
        {
        }
    }
}
