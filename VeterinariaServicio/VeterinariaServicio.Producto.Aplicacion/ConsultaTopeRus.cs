using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// Ventas del mes frente al tope mensual del Nuevo RUS (categoría 1: S/ 5,000; categoría 2: S/ 8,000).
    /// Solo informa para que la pantalla avise; no bloquea ninguna venta.
    /// </summary>
    public class ConsultaTopeRus
    {
        public const decimal TopeCategoria1 = 5000m;
        public const decimal TopeCategoria2 = 8000m;

        public class Ejecuta : IRequest<TopeRusDto>
        {
            /// <summary>Cualquier día del mes a consultar (la fecha de emisión de la venta).</summary>
            public DateTime Fecha { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, TopeRusDto>
        {
            private readonly IVentaRepository _repositorio;
            public Manejador(IVentaRepository repositorio) => _repositorio = repositorio;

            public async Task<TopeRusDto> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var fecha = r.Fecha == default ? DateTime.UtcNow.AddHours(-5) : r.Fecha;
                var tope = await _repositorio.ObtenerVentasDelMes(fecha);
                tope.Tope = tope.Categoria == 2 ? TopeCategoria2 : TopeCategoria1;
                return tope;
            }
        }
    }
}
