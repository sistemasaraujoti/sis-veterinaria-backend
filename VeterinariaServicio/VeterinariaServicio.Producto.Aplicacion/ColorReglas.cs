using System.Text.RegularExpressions;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Reglas de validación compartidas de la paleta de colores.</summary>
    public static class ColorReglas
    {
        public static readonly string[] Familias =
            { "Rojos", "Naranjas", "Amarillos", "Verdes", "Azules", "Morados", "Rosados", "Marrones", "Neutros" };

        private static readonly Regex PatronHex = new("^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);

        public static string NormalizarHex(string? hex) => (hex ?? string.Empty).Trim().ToUpperInvariant();

        /// <summary>Devuelve el mensaje de error o null si los datos son válidos.</summary>
        public static string? Validar(string? descripcion, string? hex, string? familia)
        {
            if (string.IsNullOrWhiteSpace(descripcion))
                return "Ingrese el nombre del color";
            if (descripcion.Trim().Length > 150)
                return "El nombre del color no puede pasar de 150 caracteres";
            if (!PatronHex.IsMatch((hex ?? string.Empty).Trim()))
                return "El código del color debe tener el formato #RRGGBB";
            if (!Familias.Contains(familia))
                return "La familia del color no es válida";
            return null;
        }
    }
}
