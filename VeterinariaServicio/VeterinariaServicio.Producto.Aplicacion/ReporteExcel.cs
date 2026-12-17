using System.Globalization;
using ClosedXML.Excel;

namespace VeterinariaServicio.Producto.Aplicacion;

/// <summary>
/// Exportador generico a Excel para los reportes (J02 a J05). Cada reporte solo entrega titulo,
/// filtros aplicados (texto), columnas y filas; aqui se resuelve el formato comun.
/// </summary>
public static class ReporteExcel
{
    public const string TipoContenido = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>Genera el .xlsx de un <see cref="ReporteTabla"/>.</summary>
    public static byte[] Generar(ReporteTabla tabla) =>
        Generar(tabla.Titulo, tabla.Filtros, tabla.Columnas, tabla.Filas, tabla.Totales, tabla.Nota);

    /// <summary>Genera un .xlsx en memoria. <paramref name="totales"/> es opcional y debe tener una celda por columna.</summary>
    public static byte[] Generar(
        string titulo,
        string filtros,
        IReadOnlyList<ColumnaReporte> columnas,
        IEnumerable<object?[]> filas,
        object?[]? totales = null,
        string? nota = null)
    {
        if (columnas.Count == 0)
            throw new ArgumentException("El reporte necesita al menos una columna.", nameof(columnas));

        using var libro = new XLWorkbook();
        var hoja = libro.AddWorksheet(NombreHoja(titulo));

        // Cabecera del reporte: titulo, filtros aplicados y fecha de emision (hora de Peru)
        hoja.Cell(1, 1).Value = titulo;
        hoja.Cell(1, 1).Style.Font.Bold = true;
        hoja.Cell(1, 1).Style.Font.FontSize = 14;
        hoja.Cell(2, 1).Value = filtros;
        hoja.Cell(2, 1).Style.Font.FontColor = XLColor.Gray;
        hoja.Cell(3, 1).Value = "Emitido: " + DateTime.UtcNow.AddHours(-5).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        hoja.Cell(3, 1).Style.Font.FontColor = XLColor.Gray;

        const int filaTitulos = 5;
        for (var c = 0; c < columnas.Count; c++)
        {
            var celda = hoja.Cell(filaTitulos, c + 1);
            celda.Value = columnas[c].Titulo;
            celda.Style.Font.Bold = true;
            celda.Style.Font.FontColor = XLColor.White;
            celda.Style.Fill.BackgroundColor = XLColor.FromHtml("#365CF5");
            celda.Style.Alignment.Horizontal = EsNumerica(columnas[c].Tipo)
                ? XLAlignmentHorizontalValues.Right
                : XLAlignmentHorizontalValues.Left;
        }

        var fila = filaTitulos + 1;
        foreach (var datos in filas)
        {
            EscribirFila(hoja, fila, columnas, datos, negrita: false);
            fila++;
        }

        if (totales is not null)
        {
            EscribirFila(hoja, fila, columnas, totales, negrita: true);
            hoja.Range(fila, 1, fila, columnas.Count).Style.Border.TopBorder = XLBorderStyleValues.Thin;
            fila++;
        }

        if (!string.IsNullOrWhiteSpace(nota))
        {
            hoja.Cell(fila + 1, 1).Value = nota;
            hoja.Cell(fila + 1, 1).Style.Font.Italic = true;
            hoja.Cell(fila + 1, 1).Style.Font.FontColor = XLColor.Gray;
        }

        // Filtro automatico sobre la tabla (sin la fila de totales) y fila de titulos fija
        var ultimaDatos = totales is not null ? fila - 2 : fila - 1;
        if (ultimaDatos > filaTitulos)
            hoja.Range(filaTitulos, 1, ultimaDatos, columnas.Count).SetAutoFilter();
        hoja.SheetView.FreezeRows(filaTitulos);
        hoja.Columns(1, columnas.Count).AdjustToContents(filaTitulos, Math.Max(filaTitulos, fila - 1));

        using var memoria = new MemoryStream();
        libro.SaveAs(memoria);
        return memoria.ToArray();
    }

    private static bool EsNumerica(TipoColumna tipo) => tipo is TipoColumna.Entero or TipoColumna.Monto or TipoColumna.Porcentaje;

    private static void EscribirFila(IXLWorksheet hoja, int fila, IReadOnlyList<ColumnaReporte> columnas, object?[] datos, bool negrita)
    {
        for (var c = 0; c < columnas.Count; c++)
        {
            var celda = hoja.Cell(fila, c + 1);
            var valor = c < datos.Length ? datos[c] : null;
            PonerValor(celda, columnas[c].Tipo, valor);
            if (negrita) celda.Style.Font.Bold = true;
        }
    }

    private static void PonerValor(IXLCell celda, TipoColumna tipo, object? valor)
    {
        if (valor is null || valor is DBNull) return;

        switch (tipo)
        {
            case TipoColumna.Entero:
                celda.Value = Convert.ToInt64(valor, CultureInfo.InvariantCulture);
                celda.Style.NumberFormat.Format = "#,##0";
                break;
            case TipoColumna.Monto:
                celda.Value = Convert.ToDecimal(valor, CultureInfo.InvariantCulture);
                celda.Style.NumberFormat.Format = "#,##0.00";
                break;
            case TipoColumna.Porcentaje:
                celda.Value = Convert.ToDecimal(valor, CultureInfo.InvariantCulture);
                celda.Style.NumberFormat.Format = "0.0\" %\"";
                break;
            case TipoColumna.Fecha:
                celda.Value = valor is DateOnly d ? d.ToDateTime(TimeOnly.MinValue) : Convert.ToDateTime(valor, CultureInfo.InvariantCulture);
                celda.Style.NumberFormat.Format = "dd/MM/yyyy";
                celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                break;
            case TipoColumna.FechaHora:
                celda.Value = Convert.ToDateTime(valor, CultureInfo.InvariantCulture);
                celda.Style.NumberFormat.Format = "dd/MM/yyyy HH:mm";
                celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                break;
            default:
                celda.Value = Convert.ToString(valor, CultureInfo.InvariantCulture) ?? "";
                break;
        }
    }

    /// <summary>Excel limita el nombre de hoja a 31 caracteres y prohibe \ / ? * [ ] :</summary>
    private static string NombreHoja(string titulo)
    {
        var limpio = new string(titulo.Where(c => !"\\/?*[]:".Contains(c)).ToArray()).Trim();
        if (limpio.Length == 0) limpio = "Reporte";
        return limpio.Length > 31 ? limpio[..31] : limpio;
    }
}
