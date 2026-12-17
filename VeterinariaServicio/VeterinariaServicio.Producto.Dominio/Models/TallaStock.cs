namespace VeterinariaServicio.Producto.Dominio.Models
{
    /// <summary>Una talla de un producto con su stock (resultado de sp_tallas_por_producto).</summary>
    public class TallaStock
    {
        public string IdProducto { get; set; } = string.Empty;
        public string IdTalla { get; set; } = string.Empty;
        public string IdMaterial { get; set; } = string.Empty;
        public string? Material { get; set; }
        public string? Descripcion { get; set; }
        public int Stock { get; set; }
    }
}
