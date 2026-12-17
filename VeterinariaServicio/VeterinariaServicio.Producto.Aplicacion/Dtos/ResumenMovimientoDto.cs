namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class ResumenMovimientoDto
    {
        public string IdProducto { get; set; } = string.Empty;
        public string? Categoria { get; set; }
        public string IdMaterial { get; set; } = string.Empty;
        public string? Material { get; set; }
        public string? Descripcion { get; set; }
        public long Ingresos { get; set; }        public long Salidas { get; set; }
        public long Stock { get; set; }
    }
}
