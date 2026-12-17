namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    /// <summary>Datos del emisor (la empresa) que van en los XML de SUNAT.</summary>
    public class EmisorSunatDto
    {
        public string Ruc { get; set; } = string.Empty;
        public string RazonSocial { get; set; } = string.Empty;
        public string? NombreComercial { get; set; }
        public string Direccion { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        /// <summary>Distrito, provincia y departamento ya unidos para imprimir (puede ir vacío).</summary>
        public string Ubicacion { get; set; } = string.Empty;
        /// <summary>R Nuevo RUS, E RER, M MYPE tributario, G régimen general.</summary>
        public string Regimen { get; set; } = "G";
    }

    /// <summary>Boleta tal como se guardó en la venta, más el emisor, para armar su XML.</summary>
    public class ComprobanteSunatDto
    {
        public long IdVenta { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Serie { get; set; } = string.Empty;
        public int Numero { get; set; }
        public DateTime FechaEmision { get; set; }
        public TimeSpan HoraEmision { get; set; }
        public string Moneda { get; set; } = "PEN";
        public decimal IgvPorcentaje { get; set; }
        public decimal TotalGravado { get; set; }
        public decimal TotalInafecto { get; set; }
        public decimal Igv { get; set; }
        public decimal Total { get; set; }
        public string Estado { get; set; } = "E";

        public string ClienteTipoDoc { get; set; } = string.Empty;
        public string ClienteNumDoc { get; set; } = string.Empty;
        public string ClienteNombre { get; set; } = string.Empty;

        public EmisorSunatDto Emisor { get; set; } = new();
        public List<ComprobanteSunatItemDto> Items { get; set; } = new();
    }

    public class ComprobanteSunatItemDto
    {
        public int Item { get; set; }
        public string IdProducto { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;   // solo para la representación impresa; el XML usa Descripcion
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }   // el cobrado (con IGV si lo hay)
        public decimal ValorUnitario { get; set; }    // sin IGV
        public decimal ValorVenta { get; set; }       // base de la línea
        public decimal Igv { get; set; }
        public string AfectacionIgv { get; set; } = string.Empty;   // catálogo 07: 10 gravado, 30 inafecto
    }

    /// <summary>Boletas emitidas un día, para el Resumen Diario.</summary>
    public class ResumenDiarioDto
    {
        public EmisorSunatDto Emisor { get; set; } = new();
        public DateTime FechaEmision { get; set; }       // día de emisión de las boletas
        public DateTime FechaGeneracion { get; set; }    // día en que se arma el resumen
        public int Correlativo { get; set; }
        public string Moneda { get; set; } = "PEN";
        public List<ResumenBoletaDto> Boletas { get; set; } = new();
        /// <summary>true = resumen de baja: las boletas van como anuladas (ConditionCode 3).</summary>
        public bool EsBaja { get; set; }
    }

    /// <summary>Estado de una boleta para decidir si se puede pedir su baja ante SUNAT.</summary>
    public class EstadoBajaDto
    {
        public string Codigo { get; set; } = string.Empty;
        public DateTime FechaEmision { get; set; }
        /// <summary>E vigente, A anulada.</summary>
        public string EstadoVenta { get; set; } = string.Empty;
        /// <summary>documento_sunat.estado; null si la venta no tiene fila (nota de venta).</summary>
        public string? EstadoSunat { get; set; }
        /// <summary>T en proceso, E aceptada, R rechazada; null si nunca se pidió.</summary>
        public string? BajaEstado { get; set; }
        /// <summary>true si la venta tuvo cambios de prenda (entonces no se puede anular ni dar de baja).</summary>
        public bool TieneCambios { get; set; }
    }

    public class ResumenBoletaDto
    {
        public long IdVenta { get; set; }
        public string Serie { get; set; } = string.Empty;
        public int Numero { get; set; }
        public string ClienteTipoDoc { get; set; } = string.Empty;
        public string ClienteNumDoc { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public decimal TotalGravado { get; set; }
        public decimal TotalInafecto { get; set; }
        public decimal Igv { get; set; }
        /// <summary>Tasa del IGV de la venta en fracción (0.18, o 0 bajo el RUS).</summary>
        public decimal IgvPorcentaje { get; set; }
    }
}
