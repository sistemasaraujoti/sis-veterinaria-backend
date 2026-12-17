using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinariaServicio.Producto.Dominio.Models
{
    public class Talla
    {
        public string IdTalla { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? CodUsuario { get; set; }
        public DateTime? FechaRegistro { get; set; }
        public DateTime? FechaModificacion { get; set; }
    }
}
