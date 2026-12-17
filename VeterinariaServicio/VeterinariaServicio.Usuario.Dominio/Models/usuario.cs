using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinariaServicio.Usuario.Dominio.Models
{
    public class Usuario
    {
        public int IdUsuario { get; set; }
        public string Dni { get; set; }
        public string NombreCompleto { get; set; }
        public string Paterno { get; set; }
        public string Materno { get; set; }
        public string Nombre { get; set; }
        public DateTime FechaCreacion { get; set; }
        public string Genero { get; set; }
        public string Estado { get; set; }
        public string Clave { get; set; }
    }
}
