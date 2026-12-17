using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Caja: validaciones de los casos de uso (la base calcula los totales y aplica el resto).</summary>
    public class CajaPruebas
    {
        private class RepositorioFalso : ICajaRepository
        {
            public int Llamadas;
            public decimal Monto;
            public string? Tipo;
            public string? Texto;
            public string? Usuario;
            public long Id;
            public DateTime Desde;
            public DateTime Hasta;

            public Task<long> Abrir(decimal montoInicial, string codUsuario)
            {
                Llamadas++;
                Monto = montoInicial;
                Usuario = codUsuario;
                return Task.FromResult(5L);
            }

            public Task<CajaActualDto> ObtenerActual() => Task.FromResult(new CajaActualDto { Abierta = false });

            public string? Medio;

            public Task<long> RegistrarMovimiento(string tipo, decimal monto, string concepto, string codUsuario, string codTipoPago)
            {
                Llamadas++;
                Tipo = tipo;
                Monto = monto;
                Texto = concepto;
                Usuario = codUsuario;
                Medio = codTipoPago;
                return Task.FromResult(9L);
            }

            public Task CambiarMedioMovimiento(long idMovimiento, string codTipoPago, string codUsuario)
            {
                Llamadas++;
                Id = idMovimiento;
                Medio = codTipoPago;
                Usuario = codUsuario;
                return Task.CompletedTask;
            }

            public Task AnularMovimiento(long idMovimiento, string motivo, string codUsuario)
            {
                Llamadas++;
                Id = idMovimiento;
                Texto = motivo;
                Usuario = codUsuario;
                return Task.CompletedTask;
            }

            public Task<CajaCierreDto> Cerrar(long idCaja, decimal efectivoContado, string? observacion, string codUsuario)
            {
                Llamadas++;
                Id = idCaja;
                Monto = efectivoContado;
                Texto = observacion;
                Usuario = codUsuario;
                return Task.FromResult(new CajaCierreDto { EfectivoEsperado = 100m, EfectivoContado = efectivoContado, Diferencia = efectivoContado - 100m });
            }

            public Task<List<CajaHistorialDto>> Listar(DateTime desde, DateTime hasta)
            {
                Llamadas++;
                Desde = desde;
                Hasta = hasta;
                return Task.FromResult(new List<CajaHistorialDto>());
            }

            public Task<List<CajaVentaMedioPagoDto>> ListarVentasPorMedio(long idCaja)
            {
                Llamadas++;
                Id = idCaja;
                return Task.FromResult(new List<CajaVentaMedioPagoDto>());
            }

            public Task<List<CajaMovimientoDto>> ListarMovimientos(long idCaja)
            {
                Llamadas++;
                Id = idCaja;
                return Task.FromResult(new List<CajaMovimientoDto>());
            }

            public Task<CajaDetalleDto> ObtenerDetalle(long idCaja)
            {
                Llamadas++;
                Id = idCaja;
                return Task.FromResult(new CajaDetalleDto());
            }
        }

        // ---- Abrir ----

        [Fact]
        public async Task Abre_la_caja_con_el_monto_redondeado_y_el_usuario_sin_espacios()
        {
            var repo = new RepositorioFalso();

            var r = await new AbrirCaja.Manejador(repo).Handle(
                new AbrirCaja.Ejecuta { MontoInicial = 100.456m, CodUsuario = " 12345678 " }, default);

            Assert.Equal(5, r.IdCaja);
            Assert.Equal(100.46m, repo.Monto);
            Assert.Equal("12345678", repo.Usuario);
        }

        [Fact]
        public async Task Acepta_abrir_con_monto_cero()
        {
            var repo = new RepositorioFalso();

            await new AbrirCaja.Manejador(repo).Handle(
                new AbrirCaja.Ejecuta { MontoInicial = 0m, CodUsuario = "12345678" }, default);

            Assert.Equal(1, repo.Llamadas);
        }

        [Fact]
        public async Task Rechaza_abrir_con_monto_negativo()
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new AbrirCaja.Manejador(repo).Handle(
                new AbrirCaja.Ejecuta { MontoInicial = -1m, CodUsuario = "12345678" }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("  ")]
        public async Task Rechaza_abrir_sin_usuario(string? usuario)
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new AbrirCaja.Manejador(repo).Handle(
                new AbrirCaja.Ejecuta { MontoInicial = 50m, CodUsuario = usuario }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        // ---- Movimientos ----

        [Theory]
        [InlineData("e", "E")]
        [InlineData(" I ", "I")]
        public async Task Registra_el_movimiento_con_el_tipo_en_mayuscula(string entrada, string esperado)
        {
            var repo = new RepositorioFalso();

            var r = await new RegistrarMovimientoCaja.Manejador(repo).Handle(
                new RegistrarMovimientoCaja.Ejecuta
                {
                    Tipo = entrada, Monto = 15.504m, Concepto = "  Almuerzo  ", CodUsuario = " 12345678 "
                }, default);

            Assert.Equal(9, r.IdMovimiento);
            Assert.Equal(esperado, repo.Tipo);
            Assert.Equal(15.50m, repo.Monto);
            Assert.Equal("Almuerzo", repo.Texto);
            Assert.Equal("12345678", repo.Usuario);
        }

        [Theory]
        [InlineData(null, "01")]
        [InlineData("  ", "01")]
        [InlineData(" 02 ", "02")]
        public async Task Registra_el_movimiento_con_el_medio_y_por_defecto_efectivo(string? entrada, string esperado)
        {
            var repo = new RepositorioFalso();

            await new RegistrarMovimientoCaja.Manejador(repo).Handle(
                new RegistrarMovimientoCaja.Ejecuta
                {
                    Tipo = "I", Monto = 10m, Concepto = "Adelanto", CodUsuario = "12345678", CodTipoPago = entrada
                }, default);

            Assert.Equal(esperado, repo.Medio);
        }

        [Theory]
        [InlineData("1")]
        [InlineData("012")]
        public async Task Rechaza_un_medio_con_formato_invalido_al_registrar(string medio)
        {
            var repo = new RepositorioFalso();

            var ex = await Assert.ThrowsAsync<CajaInvalidaException>(() => new RegistrarMovimientoCaja.Manejador(repo).Handle(
                new RegistrarMovimientoCaja.Ejecuta
                {
                    Tipo = "E", Monto = 5m, Concepto = "Flete", CodUsuario = "12345678", CodTipoPago = medio
                }, default));

            Assert.Contains("medio", ex.Message);
            Assert.Equal(0, repo.Llamadas);
        }

        [Fact]
        public async Task Cambia_el_medio_de_un_movimiento()
        {
            var repo = new RepositorioFalso();

            await new CambiarMedioMovimientoCaja.Manejador(repo).Handle(
                new CambiarMedioMovimientoCaja.Ejecuta { IdMovimiento = 7, CodTipoPago = " 02 ", CodUsuario = " 12345678 " }, default);

            Assert.Equal(7, repo.Id);
            Assert.Equal("02", repo.Medio);
            Assert.Equal("12345678", repo.Usuario);
        }

        [Theory]
        [InlineData(0L, "02", "12345678")]
        [InlineData(7L, null, "12345678")]
        [InlineData(7L, "  ", "12345678")]
        [InlineData(7L, "1", "12345678")]
        [InlineData(7L, "02", null)]
        [InlineData(7L, "02", " ")]
        public async Task Rechaza_cambiar_el_medio_con_datos_invalidos(long id, string? medio, string? usuario)
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new CambiarMedioMovimientoCaja.Manejador(repo).Handle(
                new CambiarMedioMovimientoCaja.Ejecuta { IdMovimiento = id, CodTipoPago = medio, CodUsuario = usuario }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("X")]
        public async Task Rechaza_un_tipo_de_movimiento_invalido(string? tipo)
        {
            var repo = new RepositorioFalso();

            var ex = await Assert.ThrowsAsync<CajaInvalidaException>(() => new RegistrarMovimientoCaja.Manejador(repo).Handle(
                new RegistrarMovimientoCaja.Ejecuta { Tipo = tipo, Monto = 5m, Concepto = "Bolsas", CodUsuario = "12345678" }, default));

            Assert.Contains("tipo", ex.Message);
            Assert.Equal(0, repo.Llamadas);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        [InlineData(0.004)]
        public async Task Rechaza_un_monto_que_no_es_mayor_a_cero(double monto)
        {
            var repo = new RepositorioFalso();

            var ex = await Assert.ThrowsAsync<CajaInvalidaException>(() => new RegistrarMovimientoCaja.Manejador(repo).Handle(
                new RegistrarMovimientoCaja.Ejecuta { Tipo = "E", Monto = (decimal)monto, Concepto = "Bolsas", CodUsuario = "12345678" }, default));

            Assert.Contains("monto", ex.Message);
            Assert.Equal(0, repo.Llamadas);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("   ")]
        public async Task Rechaza_un_movimiento_sin_concepto(string? concepto)
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new RegistrarMovimientoCaja.Manejador(repo).Handle(
                new RegistrarMovimientoCaja.Ejecuta { Tipo = "E", Monto = 5m, Concepto = concepto, CodUsuario = "12345678" }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        [Fact]
        public async Task Rechaza_un_concepto_de_mas_de_150_letras()
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new RegistrarMovimientoCaja.Manejador(repo).Handle(
                new RegistrarMovimientoCaja.Ejecuta { Tipo = "E", Monto = 5m, Concepto = new string('x', 151), CodUsuario = "12345678" }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        [Fact]
        public async Task Rechaza_un_movimiento_sin_usuario()
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new RegistrarMovimientoCaja.Manejador(repo).Handle(
                new RegistrarMovimientoCaja.Ejecuta { Tipo = "E", Monto = 5m, Concepto = "Bolsas", CodUsuario = " " }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        // ---- Anular movimiento ----

        [Fact]
        public async Task Anula_el_movimiento_con_el_motivo_y_el_usuario_sin_espacios()
        {
            var repo = new RepositorioFalso();

            await new AnularMovimientoCaja.Manejador(repo).Handle(
                new AnularMovimientoCaja.Ejecuta { IdMovimiento = 3, Motivo = "  Error de digitación  ", CodUsuario = " 12345678 " }, default);

            Assert.Equal(3, repo.Id);
            Assert.Equal("Error de digitación", repo.Texto);
            Assert.Equal("12345678", repo.Usuario);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("  ")]
        public async Task Rechaza_anular_un_movimiento_sin_motivo(string? motivo)
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new AnularMovimientoCaja.Manejador(repo).Handle(
                new AnularMovimientoCaja.Ejecuta { IdMovimiento = 3, Motivo = motivo, CodUsuario = "12345678" }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        [Fact]
        public async Task Rechaza_un_motivo_de_anulacion_de_mas_de_250_letras()
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new AnularMovimientoCaja.Manejador(repo).Handle(
                new AnularMovimientoCaja.Ejecuta { IdMovimiento = 3, Motivo = new string('x', 251), CodUsuario = "12345678" }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        [Theory]
        [InlineData(0, "12345678")]
        [InlineData(-1, "12345678")]
        [InlineData(3, null)]
        public async Task Rechaza_anular_con_id_o_usuario_invalido(long id, string? usuario)
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new AnularMovimientoCaja.Manejador(repo).Handle(
                new AnularMovimientoCaja.Ejecuta { IdMovimiento = id, Motivo = "Error", CodUsuario = usuario }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        // ---- Cerrar ----

        [Fact]
        public async Task Cierra_la_caja_con_el_efectivo_contado_y_devuelve_la_diferencia()
        {
            var repo = new RepositorioFalso();

            var r = await new CerrarCaja.Manejador(repo).Handle(
                new CerrarCaja.Ejecuta { IdCaja = 5, EfectivoContado = 98.5m, Observacion = "  Faltó sencillo  ", CodUsuario = " 12345678 " }, default);

            Assert.Equal(-1.5m, r.Diferencia);
            Assert.Equal(5, repo.Id);
            Assert.Equal(98.5m, repo.Monto);
            Assert.Equal("Faltó sencillo", repo.Texto);
            Assert.Equal("12345678", repo.Usuario);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("   ")]
        public async Task La_observacion_vacia_se_envia_como_nula(string? observacion)
        {
            var repo = new RepositorioFalso();

            await new CerrarCaja.Manejador(repo).Handle(
                new CerrarCaja.Ejecuta { IdCaja = 5, EfectivoContado = 100m, Observacion = observacion, CodUsuario = "12345678" }, default);

            Assert.Null(repo.Texto);
        }

        [Fact]
        public async Task Rechaza_cerrar_con_efectivo_negativo()
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new CerrarCaja.Manejador(repo).Handle(
                new CerrarCaja.Ejecuta { IdCaja = 5, EfectivoContado = -1m, CodUsuario = "12345678" }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        [Fact]
        public async Task Rechaza_una_observacion_de_cierre_de_mas_de_250_letras()
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new CerrarCaja.Manejador(repo).Handle(
                new CerrarCaja.Ejecuta { IdCaja = 5, EfectivoContado = 100m, Observacion = new string('x', 251), CodUsuario = "12345678" }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        [Theory]
        [InlineData(0, "12345678")]
        [InlineData(5, null)]
        [InlineData(5, "  ")]
        public async Task Rechaza_cerrar_con_caja_o_usuario_invalido(long idCaja, string? usuario)
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new CerrarCaja.Manejador(repo).Handle(
                new CerrarCaja.Ejecuta { IdCaja = idCaja, EfectivoContado = 100m, CodUsuario = usuario }, default));

            Assert.Equal(0, repo.Llamadas);
        }

        // ---- Historial ----

        [Fact]
        public async Task El_historial_consulta_por_dias_sin_hora()
        {
            var repo = new RepositorioFalso();

            await new ConsultaHistorialCajas.Manejador(repo).Handle(
                new ConsultaHistorialCajas.Ejecuta { Desde = new DateTime(2026, 10, 1, 15, 30, 0), Hasta = new DateTime(2026, 10, 28, 8, 0, 0) }, default);

            Assert.Equal(new DateTime(2026, 10, 1), repo.Desde);
            Assert.Equal(new DateTime(2026, 10, 28), repo.Hasta);
        }

        [Fact]
        public async Task Las_ventas_por_medio_consultan_la_caja_pedida()
        {
            var repo = new RepositorioFalso();

            await new ConsultaVentasPorMedioCaja.Manejador(repo).Handle(new ConsultaVentasPorMedioCaja.Ejecuta { IdCaja = 7 }, default);

            Assert.Equal(7, repo.Id);
        }

        [Fact]
        public async Task El_historial_rechaza_un_rango_invertido()
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<CajaInvalidaException>(() => new ConsultaHistorialCajas.Manejador(repo).Handle(
                new ConsultaHistorialCajas.Ejecuta { Desde = new DateTime(2026, 10, 28), Hasta = new DateTime(2026, 10, 1) }, default));

            Assert.Equal(0, repo.Llamadas);
        }
    }
}
