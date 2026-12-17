using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Paleta de colores: validaciones y aviso (no bloqueo) de hex repetido.</summary>
    public class ColorPruebas
    {
        private class RepositorioFalso : IColorRepository
        {
            public string? NombreConMismoHex { get; set; }
            public string? HexRecibido { get; private set; }
            public string? ExcluirRecibido { get; private set; }
            public int FilasActualizar { get; set; } = 1;
            public int ResultadoEstado { get; set; } = 1;

            public Task<List<Color>> Listar(bool soloHabilitados = false) =>
                Task.FromResult(new List<Color> { new() { IdColor = "001", Descripcion = "Rojo", Hex = "#FF0000", Familia = "Rojos", Estado = "1" } });

            public Task<string?> BuscarPorHex(string hex, string? excluirId = null)
            {
                ExcluirRecibido = excluirId;
                return Task.FromResult(NombreConMismoHex);
            }

            public Task<string> Registrar(string descripcion, string hex, string familia, string? codUsuario)
            {
                HexRecibido = hex;
                return Task.FromResult("002");
            }

            public Task<int> Actualizar(string idColor, string descripcion, string hex, string familia, string? codUsuario)
            {
                HexRecibido = hex;
                return Task.FromResult(FilasActualizar);
            }

            public Task<int> CambiarEstado(string idColor, string estado, string? codUsuario) => Task.FromResult(ResultadoEstado);
        }

        [Theory]
        [InlineData("", "#FF0000", "Rojos", "Ingrese el nombre del color")]
        [InlineData("Rojo", "FF0000", "Rojos", "El código del color debe tener el formato #RRGGBB")]
        [InlineData("Rojo", "#FF00", "Rojos", "El código del color debe tener el formato #RRGGBB")]
        [InlineData("Rojo", "#GG0000", "Rojos", "El código del color debe tener el formato #RRGGBB")]
        [InlineData("Rojo", "#FF0000", "Fucsias", "La familia del color no es válida")]
        public void Rechaza_datos_invalidos(string nombre, string hex, string familia, string esperado) =>
            Assert.Equal(esperado, ColorReglas.Validar(nombre, hex, familia));

        [Fact]
        public void Acepta_datos_validos_y_hex_en_minusculas()
        {
            Assert.Null(ColorReglas.Validar("Rojo cereza", "#c41e3a", "Rojos"));
            Assert.Equal("#C41E3A", ColorReglas.NormalizarHex(" #c41e3a "));
        }

        [Fact]
        public void Rechaza_nombre_de_mas_de_150_caracteres() =>
            Assert.NotNull(ColorReglas.Validar(new string('a', 151), "#FF0000", "Rojos"));

        [Fact]
        public async Task Registrar_con_hex_repetido_avisa_pero_registra()
        {
            var repo = new RepositorioFalso { NombreConMismoHex = "Rojo cereza" };
            var r = await new RegistrarColor.Manejador(repo).Handle(
                new RegistrarColor.Ejecuta { Descripcion = " Rojo vivo ", Hex = "#c41e3a", Familia = "Rojos" }, CancellationToken.None);

            Assert.Equal("002", r.IdColor);
            Assert.Equal("Rojo vivo", r.Descripcion);
            Assert.Equal("#C41E3A", repo.HexRecibido);
            Assert.Equal("Rojo cereza", r.AvisoHex);
        }

        [Fact]
        public async Task Registrar_sin_hex_repetido_no_trae_aviso()
        {
            var r = await new RegistrarColor.Manejador(new RepositorioFalso()).Handle(
                new RegistrarColor.Ejecuta { Descripcion = "Azul", Hex = "#0000FF", Familia = "Azules" }, CancellationToken.None);
            Assert.Null(r.AvisoHex);
        }

        [Fact]
        public async Task Actualizar_excluye_el_propio_color_al_buscar_hex()
        {
            var repo = new RepositorioFalso();
            await new ActualizarColor.Manejador(repo).Handle(
                new ActualizarColor.Ejecuta { IdColor = "001", Descripcion = "Rojo", Hex = "#ff0000", Familia = "Rojos" }, CancellationToken.None);
            Assert.Equal("001", repo.ExcluirRecibido);
            Assert.Equal("#FF0000", repo.HexRecibido);
        }

        [Fact]
        public async Task Actualizar_color_inexistente_lanza_no_encontrado()
        {
            var repo = new RepositorioFalso { FilasActualizar = 0 };
            await Assert.ThrowsAsync<ColorNoEncontradoException>(() => new ActualizarColor.Manejador(repo).Handle(
                new ActualizarColor.Ejecuta { IdColor = "999", Descripcion = "X", Hex = "#000000", Familia = "Neutros" }, CancellationToken.None));
        }

        [Fact]
        public async Task Cambiar_estado_de_color_inexistente_lanza_no_encontrado()
        {
            var repo = new RepositorioFalso { ResultadoEstado = 0 };
            await Assert.ThrowsAsync<ColorNoEncontradoException>(() => new CambiarEstadoColor.Manejador(repo).Handle(
                new CambiarEstadoColor.Ejecuta { IdColor = "999", Estado = "0" }, CancellationToken.None));
        }

        [Fact]
        public async Task Cambiar_estado_invalido_lanza_argumento()
        {
            var repo = new RepositorioFalso { ResultadoEstado = -2 };
            await Assert.ThrowsAsync<ArgumentException>(() => new CambiarEstadoColor.Manejador(repo).Handle(
                new CambiarEstadoColor.Ejecuta { IdColor = "001", Estado = "9" }, CancellationToken.None));
        }

        [Fact]
        public async Task Listar_devuelve_los_colores_con_su_familia()
        {
            var lista = await new ConsultaColor.Manejador(new RepositorioFalso()).Handle(new ConsultaColor.Ejecuta(), CancellationToken.None);
            Assert.Single(lista);
            Assert.Equal("Rojos", lista[0].Familia);
        }
    }
}
