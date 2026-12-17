using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Ventas de una caja (abierta o cerrada) agrupadas por medio de pago.</summary>
    public class ConsultaVentasPorMedioCaja
    {
        public class Ejecuta : IRequest<List<CajaVentaMedioPagoDto>>
        {
            public long IdCaja { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<CajaVentaMedioPagoDto>>
        {
            private readonly ICajaRepository _repositorio;
            public Manejador(ICajaRepository repositorio) => _repositorio = repositorio;

            public Task<List<CajaVentaMedioPagoDto>> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                return _repositorio.ListarVentasPorMedio(r.IdCaja);
            }
        }
    }
}
