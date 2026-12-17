namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    /// <summary>Todo lo que lleva la representación impresa de una boleta (el front solo la dibuja).</summary>
    public class ImpresionBoletaDto
    {
        public string Ruc { get; set; } = string.Empty;
        public string RazonSocial { get; set; } = string.Empty;
        public string? NombreComercial { get; set; }
        public string Direccion { get; set; } = string.Empty;
        public string Ubicacion { get; set; } = string.Empty;
        public string? Telefono { get; set; }

        /// <summary>B001-00000003</summary>
        public string Numero { get; set; } = string.Empty;
        /// <summary>AAAA-MM-DD</summary>
        public string FechaEmision { get; set; } = string.Empty;
        /// <summary>HH:mm:ss</summary>
        public string HoraEmision { get; set; } = string.Empty;

        public string ClienteNombre { get; set; } = string.Empty;
        /// <summary>"DNI 12345678", "RUC ..." o vacío si es CLIENTES VARIOS.</summary>
        public string ClienteDocumento { get; set; } = string.Empty;

        public string Moneda { get; set; } = "S/";
        public List<ImpresionItemDto> Items { get; set; } = new();
        public decimal OpGravadas { get; set; }
        public decimal OpInafectas { get; set; }
        public decimal Igv { get; set; }
        public decimal Total { get; set; }
        /// <summary>SON CIENTO OCHENTA CON 00/100 SOLES</summary>
        public string TotalEnLetras { get; set; } = string.Empty;

        /// <summary>true si el emisor está en el Nuevo RUS (la boleta lleva la nota "Operación sujeta al Nuevo RUS").</summary>
        public bool EsNuevoRus { get; set; }

        /// <summary>Texto que se codifica en el QR (formato de SUNAT: campos separados por |).</summary>
        public string QrTexto { get; set; } = string.Empty;
        /// <summary>DigestValue de la firma del XML de la boleta.</summary>
        public string Hash { get; set; } = string.Empty;
    }

    public class ImpresionItemDto
    {
        public int Cantidad { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public decimal PrecioUnitario { get; set; }
        public decimal Importe { get; set; }
    }
}
