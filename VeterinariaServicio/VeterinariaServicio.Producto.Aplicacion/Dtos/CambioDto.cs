namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    /// <summary>Línea de una venta con lo que ya se cambió de ella.</summary>
    public class CambioLineaDto
    {
        public int Item { get; set; }
        public string IdProducto { get; set; } = string.Empty;
        public string IdMaterial { get; set; } = string.Empty;
        public string IdTalla { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string? Categoria { get; set; }
        public string? Material { get; set; }
        public string? Talla { get; set; }
        public int Cantidad { get; set; }
        /// <summary>Unidades de esta línea que ya se cambiaron en cambios anteriores.</summary>
        public int CantidadCambiada { get; set; }
        /// <summary>Precio unitario cobrado en la venta.</summary>
        public decimal PrecioUnitario { get; set; }
    }

    /// <summary>La venta que se quiere cambiar, con sus líneas y si todavía admite cambios.</summary>
    public class CambioVentaDto
    {
        public long IdVenta { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Serie { get; set; } = string.Empty;
        public int Numero { get; set; }
        public DateTime FechaRegistro { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public decimal Total { get; set; }
        /// <summary>E vigente, A anulada.</summary>
        public string Estado { get; set; } = string.Empty;
        /// <summary>Días que quedan para cambiar (0 = vence hoy; negativo = ya venció).</summary>
        public int DiasRestantes { get; set; }
        /// <summary>true si la venta está vigente y dentro del plazo.</summary>
        public bool AdmiteCambio { get; set; }
        /// <summary>Por qué no admite cambio (null si lo admite).</summary>
        public string? MotivoNoAdmite { get; set; }
        public List<CambioLineaDto> Lineas { get; set; } = new();
    }

    public class CambioRegistradoDto
    {
        public long IdCambio { get; set; }
        /// <summary>Lo que paga el cliente por ser más cara la prenda nueva (0 si cuestan lo mismo).</summary>
        public decimal Diferencia { get; set; }
        /// <summary>Caja abierta donde entró la diferencia (null si no hubo diferencia).</summary>
        public long? IdCaja { get; set; }
    }

    /// <summary>Fila del listado de comprobantes que se pueden cambiar (fn_ventas_listar_para_cambio).</summary>
    public class CambioComprobanteDto
    {
        public long IdVenta { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Serie { get; set; } = string.Empty;
        public int Numero { get; set; }
        public DateTime FechaRegistro { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public decimal Total { get; set; }
        /// <summary>E vigente, A anulada.</summary>
        public string Estado { get; set; } = string.Empty;
        /// <summary>Cambios ya registrados sobre el comprobante.</summary>
        public long Cambios { get; set; }
        /// <summary>Días que quedan para cambiar (0 = vence hoy; negativo = ya venció).</summary>
        public int DiasRestantes { get; set; }
        public bool AdmiteCambio { get; set; }
        /// <summary>Por qué no admite cambio (null si lo admite).</summary>
        public string? MotivoNoAdmite { get; set; }
    }

    /// <summary>Fila del listado de cambios.</summary>
    public class CambioListadoDto
    {
        public long IdCambio { get; set; }
        public DateTime Fecha { get; set; }
        public string Comprobante { get; set; } = string.Empty;
        public string ClienteNombre { get; set; } = string.Empty;
        public string? DevCategoria { get; set; }
        public string? EntCategoria { get; set; }
        public string DevDescripcion { get; set; } = string.Empty;
        public string? DevMaterial { get; set; }
        public string? DevTalla { get; set; }
        public string EntDescripcion { get; set; } = string.Empty;
        public string? EntMaterial { get; set; }
        public string? EntTalla { get; set; }
        public int Cantidad { get; set; }
        public decimal DevPrecio { get; set; }
        public decimal EntPrecio { get; set; }
        public decimal Diferencia { get; set; }
        public string? CodTipoPago { get; set; }
        public string? MedioPago { get; set; }
        public long? IdCaja { get; set; }
        public string Motivo { get; set; } = string.Empty;
        public string CodUsuario { get; set; } = string.Empty;
    }
}
