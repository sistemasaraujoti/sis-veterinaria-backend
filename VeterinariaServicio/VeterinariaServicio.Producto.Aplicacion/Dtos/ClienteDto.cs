namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class ClienteDto
    {
        public long IdCliente { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string TipoDocumento { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Nombres { get; set; }
        public string? ApellidoPaterno { get; set; }
        public string? ApellidoMaterno { get; set; }
        public string? RazonSocial { get; set; }
        public string? NombreComercial { get; set; }
        public string? Direccion { get; set; }
        public string? Ubigeo { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string Estado { get; set; } = "1";
    }
}
