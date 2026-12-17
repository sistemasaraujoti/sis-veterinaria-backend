namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class ColorDto
    {
        public string IdColor { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Hex { get; set; } = string.Empty;
        public string Familia { get; set; } = string.Empty;

        /// <summary>"1" = habilitado, "0" = deshabilitado.</summary>
        public string Estado { get; set; } = "1";

        /// <summary>
        /// Solo al registrar/editar: nombre de OTRO color que ya tiene el mismo código hex.
        /// Es un aviso, no bloquea el guardado.
        /// </summary>
        public string? AvisoHex { get; set; }
    }
}
