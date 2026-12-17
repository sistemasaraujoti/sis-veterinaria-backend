using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class CategoriaDto
    {
        public string IdCategoria { get; set; } = string.Empty;
        public string? Descripcion { get; set; }

        /// <summary>"1" = habilitada, "0" = deshabilitada.</summary>
        public string Estado { get; set; } = "1";
    }
}
