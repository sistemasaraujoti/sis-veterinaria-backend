namespace VeterinariaServicio.Usuario.Dominio.Models
{
    public class Menu
    {
        public string CodMenu { get; set; } = string.Empty;
        public string? NombreMenu { get; set; }
        public string? Nivel { get; set; }
        public string? Url { get; set; }
        public string? CodUsuario { get; set; }
        public string? CodLocal { get; set; }
        public DateTime? FecReg { get; set; }
        public DateTime? FecMod { get; set; }
    }
}
