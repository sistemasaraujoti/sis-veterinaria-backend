namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    /// <summary>Todo lo que muestra el Dashboard en una sola respuesta.</summary>
    public class DashboardDto
    {
        /// <summary>true = solo ventas del usuario (perfil Propio); false = todo el negocio.</summary>
        public bool SoloPropio { get; set; }
        /// <summary>Fecha de hoy (hora de Perú), AAAA-MM-DD.</summary>
        public string Fecha { get; set; } = string.Empty;
        public int Anio { get; set; }

        // Tarjetas
        public decimal VentasHoy { get; set; }
        public long BoletasHoy { get; set; }
        public decimal VentasAyer { get; set; }
        public decimal VentasMes { get; set; }
        public long BoletasMes { get; set; }
        public long UnidadesHoy { get; set; }
        public long UnidadesAyer { get; set; }
        /// <summary>Ticket promedio de hoy (ventas de hoy entre boletas de hoy); 0 si no hay boletas.</summary>
        public decimal TicketPromedioHoy { get; set; }

        /// <summary>Tope mensual del Nuevo RUS (solo administrador; Aplica = false si no es RUS).</summary>
        public DashboardTopeDto? Tope { get; set; }
        /// <summary>Caja abierta (solo administrador).</summary>
        public DashboardCajaDto? Caja { get; set; }

        // Gráficos
        /// <summary>Ventas por mes del año pedido (12 valores, enero a diciembre; los meses sin ventas van en 0).</summary>
        public List<decimal> VentasPorMes { get; set; } = new();
        /// <summary>Lo mismo del año anterior.</summary>
        public List<decimal> VentasPorMesAnterior { get; set; } = new();
        /// <summary>Ventas por día del mes pedido (del día 1 hasta hoy, o hasta fin de mes si es un mes pasado).</summary>
        public List<decimal> VentasPorDia { get; set; } = new();
        /// <summary>Mes de VentasPorDia, AAAA-MM.</summary>
        public string MesDias { get; set; } = string.Empty;
        public List<DashboardPrendaDto> Prendas { get; set; } = new();
        /// <summary>Ventas por usuario (solo administrador).</summary>
        public List<DashboardUsuarioDto>? PorUsuario { get; set; }
        /// <summary>Periodo de PorUsuario: M = este mes, H = hoy, A = mes anterior.</summary>
        public string PeriodoUsuario { get; set; } = "M";
        public decimal TotalPorUsuario { get; set; }
    }

    public class DashboardTopeDto
    {
        public bool Aplica { get; set; }
        public int Categoria { get; set; }
        public decimal Tope { get; set; }
        /// <summary>Ventas vigentes del mes en comprobantes (la misma cifra del aviso de Generar Venta).</summary>
        public decimal Acumulado { get; set; }
    }

    public class DashboardCajaDto
    {
        public bool Abierta { get; set; }
        public DateTime? FechaApertura { get; set; }
        public decimal EfectivoEsperado { get; set; }
    }

    public class DashboardPrendaDto
    {
        public string Nombre { get; set; } = string.Empty;
        public long Unidades { get; set; }
    }

    public class DashboardUsuarioDto
    {
        public string CodUsuario { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public decimal Total { get; set; }
    }
}
