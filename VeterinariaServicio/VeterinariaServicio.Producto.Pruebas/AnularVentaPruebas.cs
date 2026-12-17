using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Anulación interna de una venta: validaciones del caso de uso (la base hace el resto).</summary>
    public class AnularVentaPruebas
    {
        private class RepositorioFalso : IVentaRepository
        {
            public int VecesAnulada;
            public long IdVenta;
            public string? Motivo;
            public string? Usuario;

            public Task<VentaRegistradaDto> Registrar(string codigo, string serie, DateTime fechaEmision, long idCliente,
                string codTipoPago, decimal? montoRecibido, string? observacion, string? codUsuario, List<VentaItemDto> items) =>
                throw new NotSupportedException();

            public Task<TopeRusDto> ObtenerVentasDelMes(DateTime fecha) => throw new NotSupportedException();

            public Task<VentaAnuladaDto> Anular(long idVenta, string motivo, string codUsuario)
            {
                VecesAnulada++;
                IdVenta = idVenta;
                Motivo = motivo;
                Usuario = codUsuario;
                return Task.FromResult(new VentaAnuladaDto { IdVenta = idVenta, Codigo = "03", Serie = "B001", Numero = 1, Total = 36m });
            }
        }

        private static (RepositorioFalso Repo, AnularVenta.Manejador Manejador) Armar()
        {
            var repo = new RepositorioFalso();
            return (repo, new AnularVenta.Manejador(repo));
        }

        [Fact]
        public async Task Anula_con_el_motivo_y_el_usuario_sin_espacios_sobrantes()
        {
            var (repo, manejador) = Armar();

            var r = await manejador.Handle(
                new AnularVenta.Ejecuta { IdVenta = 7, Motivo = "  Venta de prueba  ", CodUsuario = " 12345678 " }, default);

            Assert.Equal(7, r.IdVenta);
            Assert.Equal(1, repo.VecesAnulada);
            Assert.Equal("Venta de prueba", repo.Motivo);
            Assert.Equal("12345678", repo.Usuario);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("    ")]
        public async Task Rechaza_el_motivo_vacio(string? motivo)
        {
            var (repo, manejador) = Armar();

            var ex = await Assert.ThrowsAsync<VentaInvalidaException>(() =>
                manejador.Handle(new AnularVenta.Ejecuta { IdVenta = 7, Motivo = motivo, CodUsuario = "12345678" }, default));

            Assert.Contains("motivo", ex.Message);
            Assert.Equal(0, repo.VecesAnulada);
        }

        [Fact]
        public async Task Rechaza_un_motivo_de_mas_de_250_letras()
        {
            var (repo, manejador) = Armar();

            await Assert.ThrowsAsync<VentaInvalidaException>(() =>
                manejador.Handle(
                    new AnularVenta.Ejecuta { IdVenta = 7, Motivo = new string('x', 251), CodUsuario = "12345678" }, default));

            Assert.Equal(0, repo.VecesAnulada);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("  ")]
        public async Task Rechaza_si_falta_el_usuario(string? usuario)
        {
            var (repo, manejador) = Armar();

            await Assert.ThrowsAsync<VentaInvalidaException>(() =>
                manejador.Handle(new AnularVenta.Ejecuta { IdVenta = 7, Motivo = "Error", CodUsuario = usuario }, default));

            Assert.Equal(0, repo.VecesAnulada);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public async Task Rechaza_un_id_de_venta_invalido(long id)
        {
            var (repo, manejador) = Armar();

            await Assert.ThrowsAsync<VentaInvalidaException>(() =>
                manejador.Handle(new AnularVenta.Ejecuta { IdVenta = id, Motivo = "Error", CodUsuario = "12345678" }, default));

            Assert.Equal(0, repo.VecesAnulada);
        }
    }
}
