namespace VeterinariaServicio.Producto.Dominio.Models
{
    /// <summary>Foto de un producto (una por código, compartida por todas sus tallas).</summary>
    public class ProductoFoto
    {
        public byte[] Foto { get; set; } = Array.Empty<byte>();
        public string TipoContenido { get; set; } = string.Empty;
    }
}
