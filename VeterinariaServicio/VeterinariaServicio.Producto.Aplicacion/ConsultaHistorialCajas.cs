using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Historial de cajas por rango de fechas de apertura (siempre filtrado en la base).</summary>
    public class ConsultaHistorialCajas
    {
        public class Ejecuta : IRequest<List<CajaHistorialDto>>
        {
            public DateTime Desde { get; set; }
            public DateTime Hasta { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<CajaHistorialDto>>
        {
            private readonly ICajaRepository _repositorio;
            public Manejador(ICajaRepository repositorio) => _repositorio = repositorio;

            public Task<List<CajaHistorialDto>> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                if (r.Desde.Date > r.Hasta.Date)
                {
                    throw new CajaInvalidaException("La fecha 'Desde' no puede ser mayor que 'Hasta'");
                }

                return _repositorio.Listar(r.Desde.Date, r.Hasta.Date);
            }
        }
    }
}
