namespace VeterinariaServicio.Producto.Aplicacion
{
    public class MaterialNoEncontradoException : Exception
    {
        public MaterialNoEncontradoException() : base("No existe un material con ese código")
        {
        }
    }
}
