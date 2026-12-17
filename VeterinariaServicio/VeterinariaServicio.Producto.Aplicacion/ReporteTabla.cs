using System.Text.Json.Serialization;

namespace VeterinariaServicio.Producto.Aplicacion;

/// <summary>Tipo de dato de una columna de reporte (define el formato en pantalla, Excel y PDF).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TipoColumna
{
    Texto,
    Entero,
    /// <summary>Dinero con 2 decimales y separador de miles.</summary>
    Monto,
    /// <summary>Fecha corta dd/MM/yyyy.</summary>
    Fecha,
    /// <summary>Fecha y hora dd/MM/yyyy HH:mm.</summary>
    FechaHora,
    /// <summary>Numero con 1 decimal seguido de % (el valor 12.5 se muestra 12.5 %).</summary>
    Porcentaje,
}

/// <summary>Una columna del reporte: titulo visible y tipo.</summary>
public sealed record ColumnaReporte(string Titulo, TipoColumna Tipo = TipoColumna.Texto);

/// <summary>Un dato destacado sobre la tabla (por ejemplo "Total vendido" = "S/ 1,284.50").</summary>
public sealed record ResumenReporte(string Etiqueta, string Valor);

/// <summary>
/// Resultado de cualquier reporte: lo MISMO se muestra en pantalla (JSON), se baja a Excel y se
/// imprime en PDF. Asi cada reporte solo define sus columnas y filas una vez.
/// Cada fila tiene una celda por columna; el tipo real del valor lo marca <see cref="ColumnaReporte.Tipo"/>.
/// </summary>
public sealed class ReporteTabla
{
    public string Nombre { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;

    /// <summary>Texto de los filtros aplicados, por ejemplo "Del 01/11/2026 al 13/11/2026 · Categoría: Polos".</summary>
    public string Filtros { get; set; } = string.Empty;

    public List<ColumnaReporte> Columnas { get; set; } = [];
    public List<object?[]> Filas { get; set; } = [];

    /// <summary>Fila de totales (una celda por columna) o null si el reporte no suma.</summary>
    public object?[]? Totales { get; set; }

    public List<ResumenReporte> Resumen { get; set; } = [];

    /// <summary>Aclaracion al pie (criterios, advertencias). Puede ser null.</summary>
    public string? Nota { get; set; }
}

/// <summary>Archivo generado de un reporte, listo para descargar.</summary>
public sealed record ArchivoReporte(byte[] Contenido, string TipoContenido, string NombreArchivo);
