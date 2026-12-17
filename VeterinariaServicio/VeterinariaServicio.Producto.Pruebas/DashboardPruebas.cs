using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Dashboard: el perfil Propio solo ve sus ventas; el administrador ve todo el negocio.</summary>
    public class DashboardPruebas
    {
        private class DashboardFalso : IDashboardRepository
        {
            public int Llamadas;
            public string? CodUsuario;
            public string? Periodo;
            public int Offset;
            public int? Anio;
            public string? Perfil = "01";

            public Task<string?> ObtenerPerfil(string codUsuario) => Task.FromResult(Perfil);

            public Task<DashboardDto> Obtener(int? anio, string? codUsuario, string periodoUsuario, int mesOffset)
            {
                Llamadas++;
                Anio = anio;
                CodUsuario = codUsuario;
                Periodo = periodoUsuario;
                Offset = mesOffset;
                return Task.FromResult(new DashboardDto
                {
                    Tope = new DashboardTopeDto { Aplica = true, Tope = 8000m },
                    PorUsuario = new List<DashboardUsuarioDto> { new() { CodUsuario = "1", Nombre = "Ana", Total = 10m } },
                    TotalPorUsuario = 10m
                });
            }
        }

        private class CajaFalsa : ICajaRepository
        {
            public int Consultas;

            public Task<CajaActualDto> ObtenerActual()
            {
                Consultas++;
                return Task.FromResult(new CajaActualDto
                {
                    Abierta = true,
                    Resumen = new CajaResumenDto { FechaApertura = new DateTime(2026, 11, 21, 8, 5, 0), EfectivoEsperado = 640m }
                });
            }

            public Task<long> Abrir(decimal montoInicial, string codUsuario) => throw new NotSupportedException();
            public Task<long> RegistrarMovimiento(string tipo, decimal monto, string concepto, string codUsuario, string codTipoPago) => throw new NotSupportedException();
            public Task CambiarMedioMovimiento(long idMovimiento, string codTipoPago, string codUsuario) => throw new NotSupportedException();
            public Task AnularMovimiento(long idMovimiento, string motivo, string codUsuario) => throw new NotSupportedException();
            public Task<CajaCierreDto> Cerrar(long idCaja, decimal efectivoContado, string? observacion, string codUsuario) => throw new NotSupportedException();
            public Task<List<CajaHistorialDto>> Listar(DateTime desde, DateTime hasta) => throw new NotSupportedException();
            public Task<List<CajaVentaMedioPagoDto>> ListarVentasPorMedio(long idCaja) => throw new NotSupportedException();
            public Task<List<CajaMovimientoDto>> ListarMovimientos(long idCaja) => throw new NotSupportedException();
            public Task<CajaDetalleDto> ObtenerDetalle(long idCaja) => throw new NotSupportedException();
        }

        private static (DashboardFalso Repo, CajaFalsa Caja, ConsultaDashboard.Manejador Manejador) Armar()
        {
            var repo = new DashboardFalso();
            var caja = new CajaFalsa();
            return (repo, caja, new ConsultaDashboard.Manejador(repo, caja));
        }

        [Fact]
        public async Task Administrador_ve_todo_el_negocio_con_caja_tope_y_ventas_por_usuario()
        {
            var (repo, caja, manejador) = Armar();

            var r = await manejador.Handle(new ConsultaDashboard.Ejecuta { CodUsuario = "12345678" }, default);

            Assert.Null(repo.CodUsuario); // sin filtro de usuario
            Assert.False(r.SoloPropio);
            Assert.NotNull(r.Tope);
            Assert.NotNull(r.PorUsuario);
            Assert.NotNull(r.Caja);
            Assert.True(r.Caja!.Abierta);
            Assert.Equal(640m, r.Caja.EfectivoEsperado);
            Assert.Equal(1, caja.Consultas);
        }

        [Fact]
        public async Task Perfil_distinto_de_administrador_filtra_por_su_usuario_y_no_ve_caja_tope_ni_ventas_por_usuario()
        {
            var (repo, caja, manejador) = Armar();
            repo.Perfil = "02";

            var r = await manejador.Handle(new ConsultaDashboard.Ejecuta { CodUsuario = " 12345678 " }, default);

            Assert.Equal("12345678", repo.CodUsuario);
            Assert.True(r.SoloPropio);
            Assert.Null(r.Tope);
            Assert.Null(r.Caja);
            Assert.Null(r.PorUsuario);
            Assert.Equal(0m, r.TotalPorUsuario);
            Assert.Equal(0, caja.Consultas); // ni siquiera se consulta la caja
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Sin_usuario_es_rechazado(string? usuario)
        {
            var (repo, _, manejador) = Armar();

            await Assert.ThrowsAsync<ArgumentException>(() =>
                manejador.Handle(new ConsultaDashboard.Ejecuta { CodUsuario = usuario }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        [Theory]
        [InlineData(null, "M")]
        [InlineData("h", "H")]
        [InlineData("A", "A")]
        [InlineData("X", "M")]
        public async Task El_periodo_de_ventas_por_usuario_se_normaliza(string? pedido, string esperado)
        {
            var (repo, _, manejador) = Armar();

            await manejador.Handle(new ConsultaDashboard.Ejecuta { CodUsuario = "12345678", PeriodoUsuario = pedido }, default);

            Assert.Equal(esperado, repo.Periodo);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(-1, -1)]
        [InlineData(-5, -1)]
        [InlineData(3, 0)]
        public async Task El_mes_del_grafico_por_dia_solo_admite_este_mes_o_el_anterior(int pedido, int esperado)
        {
            var (repo, _, manejador) = Armar();

            await manejador.Handle(new ConsultaDashboard.Ejecuta { CodUsuario = "12345678", MesOffset = pedido }, default);

            Assert.Equal(esperado, repo.Offset);
        }

        [Fact]
        public async Task Usuario_inexistente_o_deshabilitado_es_rechazado()
        {
            var (repo, _, manejador) = Armar();
            repo.Perfil = null;

            await Assert.ThrowsAsync<ArgumentException>(() =>
                manejador.Handle(new ConsultaDashboard.Ejecuta { CodUsuario = "99999999" }, default));

            Assert.Equal(0, repo.Llamadas);
        }
    }
}
