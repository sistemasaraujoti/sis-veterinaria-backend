namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class EmpresaDto
    {
        public string RazonSocial { get; set; } = string.Empty;
        public string? NombreComercial { get; set; }
        public string Ruc { get; set; } = string.Empty;
        public string Direccion { get; set; } = string.Empty;
        public string? Ubigeo { get; set; }
        public string? Departamento { get; set; }
        public string? Provincia { get; set; }
        public string? Distrito { get; set; }
        public string? Telefono { get; set; }
        public string Correo { get; set; } = string.Empty;
        public string Moneda { get; set; } = "S/";
        public string CodMoneda { get; set; } = "PEN";
        public decimal Igv { get; set; } = 0.18m;
        public bool TieneLogo { get; set; }
        /// <summary>R Nuevo RUS, E RER, M RMT, G Régimen General.</summary>
        public string Regimen { get; set; } = "R";
    }
}
