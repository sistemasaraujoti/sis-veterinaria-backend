using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Cambio de prenda: validaciones de los casos de uso (la base aplica plazo, precio, stock y caja).</summary>
    public class CambioPruebas
    {
        private class RepositorioFalso : ICambioRepository
        {
            public int Llamadas;
            public long IdVenta;
            public int Item;
            public int Cantidad;
            public string? IdProducto;
            public decimal Precio;
            public string? Pago;
            public string? Motivo;
            public string? Usuario;
            public string? Serie;
            public int Numero;
            public DateTime Desde;
            public DateTime Hasta;

            public Task<CambioVentaDto?> BuscarVenta(string serie, int numero)
            {
                Llamadas++;
                Serie = serie;
                Numero = numero;
                return Task.FromResult<CambioVentaDto?>(null);
            }

            public Task<CambioRegistradoDto> Registrar(long idVenta, int item, int cantidad, string idProducto,
                string idMaterial, string idTalla, decimal precioNuevo, string? codTipoPago, string motivo, string codUsuario)
            {
                Llamadas++;
                IdVenta = idVenta;
                Item = item;
                Cantidad = cantidad;
                IdProducto = idProducto;
                Precio = precioNuevo;
                Pago = codTipoPago;
                Motivo = motivo;
                Usuario = codUsuario;
                return Task.FromResult(new CambioRegistradoDto { IdCambio = 3, Diferencia = 10m, IdCaja = 2 });
            }

            public Task<List<CambioListadoDto>> Listar(DateTime desde, DateTime hasta)
            {
                Llamadas++;
                Desde = desde;
                Hasta = hasta;
                return Task.FromResult(new List<CambioListadoDto>());
            }

            public Task<List<CambioComprobanteDto>> ListarComprobantes(DateTime desde, DateTime hasta)
            {
                Llamadas++;
                Desde = desde;
                Hasta = hasta;
                return Task.FromResult(new List<CambioComprobanteDto>());
            }
        }

        private static RegistrarCambio.Ejecuta Valido() => new()
        {
            IdVenta = 7,
            Item = 1,
            Cantidad = 2,
            IdProducto = " P0000002 ",
            IdMaterial = "001",
            IdTalla = "003",
            PrecioNuevo = 45.004m,
            CodTipoPago = " 03 ",
            Motivo = " Quiso otro modelo ",
            CodUsuario = "12345678"
        };

        private static Task<CambioRegistradoDto> Registrar(RepositorioFalso repo, RegistrarCambio.Ejecuta datos) =>
            new RegistrarCambio.Manejador(repo).Handle(datos, CancellationToken.None);

        [Fact]
        public async Task Registrar_limpia_los_datos_y_llama_al_repositorio()
        {
            var repo = new RepositorioFalso();
            var r = await Registrar(repo, Valido());

            Assert.Equal(3, r.IdCambio);
            Assert.Equal(1, repo.Llamadas);
            Assert.Equal(7, repo.IdVenta);
            Assert.Equal(2, repo.Cantidad);
            Assert.Equal("P0000002", repo.IdProducto);
            Assert.Equal(45.00m, repo.Precio);
            Assert.Equal("03", repo.Pago);
            Assert.Equal("Quiso otro modelo", repo.Motivo);
        }

        [Fact]
        public async Task Registrar_sin_medio_de_pago_manda_null()
        {
            var repo = new RepositorioFalso();
            var datos = Valido();
            datos.CodTipoPago = "  ";
            await Registrar(repo, datos);

            Assert.Null(repo.Pago);
        }

        [Theory]
        [InlineData("venta")]
        [InlineData("item")]
        [InlineData("cantidad")]
        [InlineData("producto")]
        [InlineData("talla")]
        [InlineData("precio")]
        [InlineData("motivo")]
        [InlineData("motivolargo")]
        [InlineData("usuario")]
        public async Task Registrar_rechaza_datos_invalidos_sin_llamar_al_repositorio(string caso)
        {
            var repo = new RepositorioFalso();
            var datos = Valido();
            switch (caso)
            {
                case "venta": datos.IdVenta = 0; break;
                case "item": datos.Item = 0; break;
                case "cantidad": datos.Cantidad = 0; break;
                case "producto": datos.IdProducto = " "; break;
                case "talla": datos.IdTalla = null; break;
                case "precio": datos.PrecioNuevo = 0m; break;
                case "motivo": datos.Motivo = "  "; break;
                case "motivolargo": datos.Motivo = new string('x', RegistrarCambio.MaximoMotivo + 1); break;
                case "usuario": datos.CodUsuario = null; break;
            }

            await Assert.ThrowsAsync<CambioInvalidoException>(() => Registrar(repo, datos));
            Assert.Equal(0, repo.Llamadas);
        }

        [Fact]
        public async Task Buscar_venta_pone_la_serie_en_mayusculas()
        {
            var repo = new RepositorioFalso();
            var r = await new ConsultaVentaParaCambio.Manejador(repo)
                .Handle(new ConsultaVentaParaCambio.Ejecuta { Serie = " b001 ", Numero = 12 }, CancellationToken.None);

            Assert.Null(r);
            Assert.Equal("B001", repo.Serie);
            Assert.Equal(12, repo.Numero);
        }

        [Theory]
        [InlineData("", 1)]
        [InlineData("B0011", 1)]
        [InlineData("B001", 0)]
        public async Task Buscar_venta_rechaza_serie_o_numero_invalidos(string serie, int numero)
        {
            var repo = new RepositorioFalso();
            await Assert.ThrowsAsync<CambioInvalidoException>(() =>
                new ConsultaVentaParaCambio.Manejador(repo)
                    .Handle(new ConsultaVentaParaCambio.Ejecuta { Serie = serie, Numero = numero }, CancellationToken.None));
            Assert.Equal(0, repo.Llamadas);
        }

        [Fact]
        public async Task Listar_rechaza_desde_mayor_que_hasta()
        {
            var repo = new RepositorioFalso();
            await Assert.ThrowsAsync<CambioInvalidoException>(() =>
                new ConsultaCambios.Manejador(repo).Handle(
                    new ConsultaCambios.Ejecuta { Desde = new DateTime(2026, 10, 30), Hasta = new DateTime(2026, 10, 1) },
                    CancellationToken.None));
            Assert.Equal(0, repo.Llamadas);
        }

        [Fact]
        public async Task Comprobantes_rechaza_desde_mayor_que_hasta()
        {
            var repo = new RepositorioFalso();
            await Assert.ThrowsAsync<CambioInvalidoException>(() =>
                new ConsultaComprobantesCambio.Manejador(repo).Handle(
                    new ConsultaComprobantesCambio.Ejecuta { Desde = new DateTime(2026, 10, 30), Hasta = new DateTime(2026, 10, 1) },
                    CancellationToken.None));
            Assert.Equal(0, repo.Llamadas);
        }

        [Fact]
        public async Task Comprobantes_rechaza_rango_de_mas_de_31_dias()
        {
            var repo = new RepositorioFalso();
            await Assert.ThrowsAsync<CambioInvalidoException>(() =>
                new ConsultaComprobantesCambio.Manejador(repo).Handle(
                    new ConsultaComprobantesCambio.Ejecuta { Desde = new DateTime(2026, 9, 30), Hasta = new DateTime(2026, 10, 31) },
                    CancellationToken.None));
            Assert.Equal(0, repo.Llamadas);
        }

        [Fact]
        public async Task Comprobantes_acepta_31_dias_y_usa_solo_la_fecha()
        {
            var repo = new RepositorioFalso();
            await new ConsultaComprobantesCambio.Manejador(repo).Handle(
                new ConsultaComprobantesCambio.Ejecuta { Desde = new DateTime(2026, 10, 1, 8, 0, 0), Hasta = new DateTime(2026, 10, 31, 23, 0, 0) },
                CancellationToken.None);

            Assert.Equal(1, repo.Llamadas);
            Assert.Equal(new DateTime(2026, 10, 1), repo.Desde);
            Assert.Equal(new DateTime(2026, 10, 31), repo.Hasta);
        }

        [Fact]
        public async Task Listar_usa_solo_la_fecha()
        {
            var repo = new RepositorioFalso();
            await new ConsultaCambios.Manejador(repo).Handle(
                new ConsultaCambios.Ejecuta { Desde = new DateTime(2026, 10, 1, 8, 0, 0), Hasta = new DateTime(2026, 10, 30, 23, 0, 0) },
                CancellationToken.None);

            Assert.Equal(new DateTime(2026, 10, 1), repo.Desde);
            Assert.Equal(new DateTime(2026, 10, 30), repo.Hasta);
        }
    }
}
