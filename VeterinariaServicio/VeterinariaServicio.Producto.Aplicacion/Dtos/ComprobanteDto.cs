namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class ComprobanteDto
    {
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string? PrefijoSerie { get; set; }
        public bool EsSunat { get; set; }
        public bool RequiereRuc { get; set; }
        public string Estado { get; set; } = "1";
    }
}
