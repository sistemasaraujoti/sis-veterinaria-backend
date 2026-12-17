using ClosedXML.Excel;
using VeterinariaServicio.Producto.Aplicacion;

namespace VeterinariaServicio.Producto.Pruebas;

public class ReporteExcelPruebas
{
    private static readonly ColumnaReporte[] Columnas =
    [
        new("Producto"),
        new("Unidades", TipoColumna.Entero),
        new("Total S/", TipoColumna.Monto),
        new("Fecha", TipoColumna.Fecha),
    ];

    private static XLWorkbook Abrir(byte[] bytes) => new(new MemoryStream(bytes));

    [Fact]
    public void Genera_un_xlsx_valido_con_cabecera_titulos_y_filas()
    {
        var bytes = ReporteExcel.Generar(
            "Ventas por producto",
            "Del 01/11/2026 al 13/11/2026",
            Columnas,
            [
                new object?[] { "Polo básico", 3, 89.70m, new DateOnly(2026, 11, 5) },
                new object?[] { "Jean slim", 1, 79.90m, new DateOnly(2026, 11, 6) },
            ]);

        using var libro = Abrir(bytes);
        var hoja = libro.Worksheet(1);

        Assert.Equal("Ventas por producto", hoja.Cell(1, 1).GetString());
        Assert.Equal("Del 01/11/2026 al 13/11/2026", hoja.Cell(2, 1).GetString());
        Assert.Equal("Producto", hoja.Cell(5, 1).GetString());
        Assert.Equal("Polo básico", hoja.Cell(6, 1).GetString());
        Assert.Equal(3, hoja.Cell(6, 2).GetValue<int>());
        Assert.Equal(89.70m, hoja.Cell(6, 3).GetValue<decimal>());
        Assert.Equal(new DateTime(2026, 11, 5), hoja.Cell(6, 4).GetValue<DateTime>());
        Assert.Equal("Jean slim", hoja.Cell(7, 1).GetString());
    }

    [Fact]
    public void La_fila_de_totales_va_al_final_y_en_negrita()
    {
        var bytes = ReporteExcel.Generar(
            "Ventas",
            "",
            Columnas,
            [new object?[] { "Polo", 2, 60m, null }],
            totales: ["Total", 2, 60m, null]);

        using var libro = Abrir(bytes);
        var hoja = libro.Worksheet(1);

        Assert.Equal("Total", hoja.Cell(7, 1).GetString());
        Assert.True(hoja.Cell(7, 1).Style.Font.Bold);
        Assert.Equal(60m, hoja.Cell(7, 3).GetValue<decimal>());
    }

    [Fact]
    public void Sin_filas_igual_genera_el_archivo_con_los_titulos()
    {
        var bytes = ReporteExcel.Generar("Vacio", "Sin datos", Columnas, []);

        using var libro = Abrir(bytes);
        Assert.Equal("Unidades", libro.Worksheet(1).Cell(5, 2).GetString());
        Assert.True(libro.Worksheet(1).Cell(6, 1).IsEmpty());
    }

    [Fact]
    public void El_nombre_de_hoja_se_limpia_y_se_recorta_a_31_caracteres()
    {
        var bytes = ReporteExcel.Generar(
            "Ventas / por: producto y talla [detalle completo del mes]",
            "", Columnas, []);

        using var libro = Abrir(bytes);
        var nombre = libro.Worksheet(1).Name;
        Assert.True(nombre.Length <= 31);
        Assert.DoesNotContain("/", nombre);
        Assert.DoesNotContain(":", nombre);
        Assert.DoesNotContain("[", nombre);
    }

    [Fact]
    public void Sin_columnas_falla()
    {
        Assert.Throws<ArgumentException>(() => ReporteExcel.Generar("X", "", [], []));
    }
}
