namespace VeterinariaServicio.Producto.Dominio.Models
{
    /// <summary>Datos de la empresa que usa el sistema (una sola fila). Sirven también para emitir comprobantes.</summary>
    public class Empresa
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

        /// <summary>Símbolo de la moneda, por ejemplo S/.</summary>
        public string Moneda { get; set; } = "S/";

        /// <summary>Código ISO de la moneda, por ejemplo PEN.</summary>
        public string CodMoneda { get; set; } = "PEN";

        /// <summary>Fracción: 0.18 = 18 %.</summary>
        public decimal Igv { get; set; } = 0.18m;

        public bool TieneLogo { get; set; }

        /// <summary>R Nuevo RUS, E RER, M RMT, G Régimen General.</summary>
        public string Regimen { get; set; } = "R";
    }

    public class LogoEmpresa
    {
        public byte[] Logo { get; set; } = Array.Empty<byte>();
        public string TipoContenido { get; set; } = string.Empty;
    }
}
