using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Ingresos y egresos de una caja (abierta o cerrada), incluidos los anulados.</summary>
    public class ConsultaMovimientosCaja
    {
        public class Ejecuta : IRequest<List<CajaMovimientoDto>>
        {
            public long IdCaja { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<CajaMovimientoDto>>
        {
            private readonly ICajaRepository _repositorio;
            public Manejador(ICajaRepository repositorio) => _repositorio = repositorio;

            public Task<List<CajaMovimientoDto>> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                return _repositorio.ListarMovimientos(r.IdCaja);
            }
        }
    }
}
