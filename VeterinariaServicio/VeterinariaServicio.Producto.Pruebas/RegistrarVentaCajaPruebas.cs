using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Regla: no se puede generar una venta si no hay una caja abierta.</summary>
    public class RegistrarVentaCajaPruebas
    {
        private class VentaFalsa : IVentaRepository
        {
            public int Registradas;

            public Task<VentaRegistradaDto> Registrar(string codigo, string serie, DateTime fechaEmision, long idCliente,
                string codTipoPago, decimal? montoRecibido, string? observacion, string? codUsuario, List<VentaItemDto> items)
            {
                Registradas++;
                return Task.FromResult(new VentaRegistradaDto());
            }

            public Task<TopeRusDto> ObtenerVentasDelMes(DateTime fecha) => throw new NotSupportedException();
            public Task<VentaAnuladaDto> Anular(long idVenta, string motivo, string codUsuario) => throw new NotSupportedException();
        }

        private class CajaFalsa : ICajaRepository
        {
            public bool Abierta;

            public Task<CajaActualDto> ObtenerActual() => Task.FromResult(new CajaActualDto { Abierta = Abierta });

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

        private static RegistrarVenta.Ejecuta Peticion() => new()
        {
            Codigo = "03",
            Serie = "B001",
            FechaEmision = new DateTime(2026, 11, 21),
            IdCliente = 1,
            CodTipoPago = "01",
            CodUsuario = "12345678",
            Items = new List<VentaItemDto>
            {
                new() { IdProducto = "P1", IdMaterial = "M1", IdTalla = "T1", Cantidad = 1, Precio = 28m }
            }
        };

        [Fact]
        public async Task Sin_caja_abierta_no_se_registra_la_venta()
        {
            var ventas = new VentaFalsa();
            var manejador = new RegistrarVenta.Manejador(ventas, new CajaFalsa { Abierta = false });

            var ex = await Assert.ThrowsAsync<VentaInvalidaException>(() => manejador.Handle(Peticion(), default));

            Assert.Contains("caja abierta", ex.Message);
            Assert.Equal(0, ventas.Registradas);
        }

        [Fact]
        public async Task Con_caja_abierta_la_venta_se_registra()
        {
            var ventas = new VentaFalsa();
            var manejador = new RegistrarVenta.Manejador(ventas, new CajaFalsa { Abierta = true });

            await manejador.Handle(Peticion(), default);

            Assert.Equal(1, ventas.Registradas);
        }
    }
}
