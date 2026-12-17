using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Tope mensual del Nuevo RUS: el caso de uso pone el tope según la categoría.</summary>
    public class TopeRusPruebas
    {
        private class RepositorioFalso : IVentaRepository
        {
            public TopeRusDto Respuesta { get; set; } = new();
            public DateTime? FechaPedida { get; private set; }

            public Task<TopeRusDto> ObtenerVentasDelMes(DateTime fecha)
            {
                FechaPedida = fecha;
                return Task.FromResult(Respuesta);
            }

            public Task<VentaRegistradaDto> Registrar(string codigo, string serie, DateTime fechaEmision, long idCliente,
                string codTipoPago, decimal? montoRecibido, string? observacion, string? codUsuario, List<VentaItemDto> items) =>
                throw new NotSupportedException();

            public Task<VentaAnuladaDto> Anular(long idVenta, string motivo, string codUsuario) => throw new NotSupportedException();
        }

        private static async Task<TopeRusDto> Consultar(RepositorioFalso repo, DateTime? fecha = null) =>
            await new ConsultaTopeRus.Manejador(repo).Handle(
                new ConsultaTopeRus.Ejecuta { Fecha = fecha ?? new DateTime(2026, 10, 27) }, CancellationToken.None);

        [Fact]
        public async Task Categoria_1_tiene_tope_de_5000()
        {
            var repo = new RepositorioFalso { Respuesta = new TopeRusDto { Aplica = true, Categoria = 1, Acumulado = 4200m, Mes = "2026-10" } };
            var r = await Consultar(repo);
            Assert.Equal(5000m, r.Tope);
            Assert.Equal(4200m, r.Acumulado);
            Assert.True(r.Aplica);
        }

        [Fact]
        public async Task Categoria_2_tiene_tope_de_8000()
        {
            var repo = new RepositorioFalso { Respuesta = new TopeRusDto { Aplica = true, Categoria = 2 } };
            Assert.Equal(8000m, (await Consultar(repo)).Tope);
        }

        [Fact]
        public async Task Pide_el_mes_de_la_fecha_indicada()
        {
            var repo = new RepositorioFalso();
            await Consultar(repo, new DateTime(2026, 9, 15));
            Assert.Equal(new DateTime(2026, 9, 15), repo.FechaPedida);
        }
    }
}
