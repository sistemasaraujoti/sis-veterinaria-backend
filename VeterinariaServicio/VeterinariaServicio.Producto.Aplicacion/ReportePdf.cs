using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace VeterinariaServicio.Producto.Aplicacion;

/// <summary>Datos de la empresa que van en el encabezado del PDF.</summary>
public sealed record EncabezadoReporte(string Empresa, string Ruc, string Direccion, byte[]? Logo);

/// <summary>
/// Genera el PDF de cualquier <see cref="ReporteTabla"/> (hoja A4; apaisada si tiene muchas columnas).
/// Licencia de QuestPDF: Community (gratuita para negocios con ingresos anuales menores a 1 millon de dolares;
/// revisar los terminos vigentes antes de salir a produccion).
/// </summary>
public static class ReportePdf
{
    public const string TipoContenido = "application/pdf";

    private const string Azul = "#365CF5";
    private const string Oscuro = "#081D45";

    static ReportePdf()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Generar(ReporteTabla tabla, EncabezadoReporte encabezado, string emitidoPor)
    {
        var apaisada = tabla.Columnas.Count > 7;
        var emision = DateTime.UtcNow.AddHours(-5).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

        return Document.Create(documento =>
        {
            documento.Page(pagina =>
            {
                pagina.Size(apaisada ? PageSizes.A4.Landscape() : PageSizes.A4);
                pagina.Margin(32);
                pagina.DefaultTextStyle(x => x.FontSize(9).FontColor("#222222"));

                pagina.Header().Column(col =>
                {
                    col.Item().Row(fila =>
                    {
                        fila.RelativeItem().Column(c =>
                        {
                            c.Item().Text(encabezado.Empresa).Bold().FontSize(13).FontColor(Oscuro);
                            if (!string.IsNullOrWhiteSpace(encabezado.Ruc))
                                c.Item().Text($"RUC {encabezado.Ruc}").FontSize(8.5f).FontColor("#555555");
                            if (!string.IsNullOrWhiteSpace(encabezado.Direccion))
                                c.Item().Text(encabezado.Direccion).FontSize(8.5f).FontColor("#555555");
                        });
                        if (encabezado.Logo is { Length: > 0 })
                            fila.ConstantItem(54).Height(54).Image(encabezado.Logo).FitArea();
                    });
                    col.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(Azul);
                });

                pagina.Content().PaddingVertical(10).Column(col =>
                {
                    col.Spacing(6);
                    col.Item().AlignCenter().Text(tabla.Titulo.ToUpperInvariant()).Bold().FontSize(14).FontColor(Oscuro);
                    col.Item().AlignCenter().Text(tabla.Filtros).FontColor("#555555");
                    col.Item().Row(fila =>
                    {
                        fila.RelativeItem().Text($"Emitido por: {emitidoPor}").FontSize(8.5f).FontColor("#555555");
                        fila.RelativeItem().AlignRight().Text($"Fecha de emisión: {emision}").FontSize(8.5f).FontColor("#555555");
                    });

                    if (tabla.Resumen.Count > 0)
                    {
                        col.Item().Row(fila =>
                        {
                            fila.Spacing(8);
                            foreach (var dato in tabla.Resumen)
                            {
                                fila.RelativeItem().Border(0.5f).BorderColor("#D5DAE3").Padding(6).Column(c =>
                                {
                                    c.Item().Text(dato.Valor).Bold().FontSize(12).FontColor(Oscuro);
                                    c.Item().Text(dato.Etiqueta).FontSize(8).FontColor("#666666");
                                });
                            }
                        });
                    }

                    if (tabla.Filas.Count == 0)
                    {
                        col.Item().PaddingVertical(20).AlignCenter().Text("No hay datos para los filtros elegidos.").FontColor("#777777");
                    }
                    else
                    {
                        col.Item().Element(c => DibujarTabla(c, tabla));
                    }

                    if (!string.IsNullOrWhiteSpace(tabla.Nota))
                        col.Item().Text(tabla.Nota).FontSize(8).Italic().FontColor("#666666");
                });

                pagina.Footer().Row(fila =>
                {
                    fila.RelativeItem().Text("Sistema de Gestión Comercial").FontSize(8).FontColor("#777777");
                    fila.RelativeItem().AlignRight().Text(t =>
                    {
                        t.DefaultTextStyle(x => x.FontSize(8).FontColor("#777777"));
                        t.Span("Página ");
                        t.CurrentPageNumber();
                        t.Span(" de ");
                        t.TotalPages();
                    });
                });
            });
        }).GeneratePdf();
    }

    private static void DibujarTabla(IContainer contenedor, ReporteTabla tabla)
    {
        contenedor.Table(t =>
        {
            t.ColumnsDefinition(c =>
            {
                foreach (var columna in tabla.Columnas) c.RelativeColumn(Peso(columna.Tipo));
            });

            t.Header(h =>
            {
                foreach (var columna in tabla.Columnas)
                {
                    Alinear(h.Cell().Background(Azul).PaddingVertical(4).PaddingHorizontal(5), columna.Tipo)
                        .Text(columna.Titulo).Bold().FontSize(8.5f).FontColor(Colors.White);
                }
            });

            for (var i = 0; i < tabla.Filas.Count; i++)
            {
                var fondo = i % 2 == 1 ? "#F5F7FB" : "#FFFFFF";
                var fila = tabla.Filas[i];
                for (var c = 0; c < tabla.Columnas.Count; c++)
                {
                    var valor = c < fila.Length ? fila[c] : null;
                    Alinear(t.Cell().Background(fondo).BorderBottom(0.5f).BorderColor("#E3E6EC").PaddingVertical(3).PaddingHorizontal(5), tabla.Columnas[c].Tipo)
                        .Text(Formatear(tabla.Columnas[c].Tipo, valor)).FontSize(8.5f);
                }
            }

            if (tabla.Totales is { } totales)
            {
                for (var c = 0; c < tabla.Columnas.Count; c++)
                {
                    var valor = c < totales.Length ? totales[c] : null;
                    Alinear(t.Cell().BorderTop(1.2f).BorderColor(Oscuro).PaddingVertical(4).PaddingHorizontal(5), tabla.Columnas[c].Tipo)
                        .Text(Formatear(tabla.Columnas[c].Tipo, valor)).Bold().FontSize(8.5f);
                }
            }
        });
    }

    private static IContainer Alinear(IContainer c, TipoColumna tipo) =>
        tipo is TipoColumna.Entero or TipoColumna.Monto or TipoColumna.Porcentaje ? c.AlignRight() : c.AlignLeft();

    private static float Peso(TipoColumna tipo) => tipo switch
    {
        TipoColumna.Texto => 3f,
        TipoColumna.FechaHora => 2f,
        TipoColumna.Fecha => 1.6f,
        _ => 1.3f,
    };

    /// <summary>Texto con el mismo formato que usa el Excel (separador de miles con coma, punto decimal).</summary>
    public static string Formatear(TipoColumna tipo, object? valor)
    {
        if (valor is null || valor is DBNull) return "";
        var cultura = CultureInfo.InvariantCulture;
        return tipo switch
        {
            TipoColumna.Entero => Convert.ToInt64(valor, cultura).ToString("#,##0", cultura),
            TipoColumna.Monto => Convert.ToDecimal(valor, cultura).ToString("#,##0.00", cultura),
            TipoColumna.Porcentaje => Convert.ToDecimal(valor, cultura).ToString("0.0", cultura) + " %",
            TipoColumna.Fecha => (valor is DateOnly d ? d.ToDateTime(TimeOnly.MinValue) : Convert.ToDateTime(valor, cultura)).ToString("dd/MM/yyyy", cultura),
            TipoColumna.FechaHora => Convert.ToDateTime(valor, cultura).ToString("dd/MM/yyyy HH:mm", cultura),
            _ => Convert.ToString(valor, cultura) ?? "",
        };
    }
}
