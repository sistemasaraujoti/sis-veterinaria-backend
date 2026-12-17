namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ColorNoEncontradoException : Exception
    {
        public ColorNoEncontradoException() : base("No existe un color con ese código")
        {
        }
    }
}
