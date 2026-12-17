using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Detalle de una caja (abierta o cerrada): ventas por medio, movimientos y devoluciones.</summary>
    public class ConsultaDetalleCaja
    {
        public class Ejecuta : IRequest<CajaDetalleDto>
        {
            public long IdCaja { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, CajaDetalleDto>
        {
            private readonly ICajaRepository _repositorio;
            public Manejador(ICajaRepository repositorio) => _repositorio = repositorio;

            public Task<CajaDetalleDto> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                return _repositorio.ObtenerDetalle(r.IdCaja);
            }
        }
    }
}
