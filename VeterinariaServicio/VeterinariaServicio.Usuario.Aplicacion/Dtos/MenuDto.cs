namespace VeterinariaServicio.Usuario.Aplicacion.Dtos
{
    public class MenuDto
    {
        public string CodMenu { get; set; } = string.Empty;
        public string? NombreMenu { get; set; }
        public string? Nivel { get; set; }
        public string? Url { get; set; }
    }
}
