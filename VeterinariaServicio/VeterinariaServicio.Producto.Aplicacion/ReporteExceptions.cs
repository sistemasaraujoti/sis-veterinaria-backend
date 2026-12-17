namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Filtros del reporte inválidos (fechas, rango, agrupación; mensaje armado por la base, U0021). Se devuelve como 400.</summary>
    public class ReporteInvalidoException : Exception
    {
        public ReporteInvalidoException(string mensaje) : base(mensaje)
        {
        }
    }

    /// <summary>El nombre de reporte pedido no existe. Se devuelve como 404.</summary>
    public class ReporteNoEncontradoException : Exception
    {
        public ReporteNoEncontradoException(string nombre) : base($"No existe el reporte '{nombre}'")
        {
        }
    }
}
