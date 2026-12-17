namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class ComprobanteSerieDto
    {
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Serie { get; set; } = string.Empty;
        public int Correlativo { get; set; }
        public int Siguiente { get; set; }
        public string Estado { get; set; } = "1";
    }
}
