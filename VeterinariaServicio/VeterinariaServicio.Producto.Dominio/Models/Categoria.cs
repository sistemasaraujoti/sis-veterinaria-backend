using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinariaServicio.Producto.Dominio.Models
{
    public class Categoria
    {
        public string IdCategoria { get; set; } = string.Empty;
        public string? Descripcion { get; set; }

        /// <summary>"1" = habilitada, "0" = deshabilitada.</summary>
        public string Estado { get; set; } = "1";
        public string? CodUsuario { get; set; }
        public DateTime? FechaRegistro { get; set; }
        public DateTime? FechaModificacion { get; set; }
    }
}
