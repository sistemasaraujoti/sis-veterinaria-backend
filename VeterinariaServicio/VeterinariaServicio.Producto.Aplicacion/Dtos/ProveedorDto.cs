namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class ProveedorDto
    {
        public string CodProveedor { get; set; } = string.Empty;
        public string Ruc { get; set; } = string.Empty;
        public string RazonSocial { get; set; } = string.Empty;
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Correo { get; set; }
        public string Estado { get; set; } = "1";
    }
}
