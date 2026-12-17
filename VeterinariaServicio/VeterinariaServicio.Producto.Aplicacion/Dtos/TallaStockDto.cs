namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class TallaStockDto
    {
        public string IdProducto { get; set; } = string.Empty;
        public string IdTalla { get; set; } = string.Empty;
        public string IdMaterial { get; set; } = string.Empty;
        public string? Material { get; set; }
        public string? Descripcion { get; set; }
        public int Stock { get; set; }
    }
}
