namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class FotoProductoDto
    {
        public byte[] Foto { get; set; } = Array.Empty<byte>();
        public string TipoContenido { get; set; } = string.Empty;
    }
}
