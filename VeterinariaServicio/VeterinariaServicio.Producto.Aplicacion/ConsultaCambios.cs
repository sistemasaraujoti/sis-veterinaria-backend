using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Cambios de prenda por rango de fechas (siempre filtrado en la base).</summary>
    public class ConsultaCambios
    {
        public class Ejecuta : IRequest<List<CambioListadoDto>>
        {
            public DateTime Desde { get; set; }
            public DateTime Hasta { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<CambioListadoDto>>
        {
            private readonly ICambioRepository _repositorio;
            public Manejador(ICambioRepository repositorio) => _repositorio = repositorio;

            public Task<List<CambioListadoDto>> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                if (r.Desde.Date > r.Hasta.Date)
                {
                    throw new CambioInvalidoException("La fecha 'Desde' no puede ser mayor que 'Hasta'");
                }

                return _repositorio.Listar(r.Desde.Date, r.Hasta.Date);
            }
        }
    }
}
