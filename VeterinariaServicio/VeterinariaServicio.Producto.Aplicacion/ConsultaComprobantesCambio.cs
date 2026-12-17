using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Comprobantes emitidos por rango de fechas para elegir cuál cambiar (siempre filtrado en la base).</summary>
    public class ConsultaComprobantesCambio
    {
        /// <summary>Días máximos por consulta (los dos extremos cuentan); la base aplica el mismo tope.</summary>
        public const int MaxDias = 31;

        public class Ejecuta : IRequest<List<CambioComprobanteDto>>
        {
            public DateTime Desde { get; set; }
            public DateTime Hasta { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<CambioComprobanteDto>>
        {
            private readonly ICambioRepository _repositorio;
            public Manejador(ICambioRepository repositorio) => _repositorio = repositorio;

            public Task<List<CambioComprobanteDto>> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var desde = r.Desde.Date;
                var hasta = r.Hasta.Date;
                if (desde > hasta)
                {
                    throw new CambioInvalidoException("La fecha 'Desde' no puede ser mayor que 'Hasta'");
                }
                if ((hasta - desde).Days + 1 > MaxDias)
                {
                    throw new CambioInvalidoException($"El rango no puede pasar de {MaxDias} días");
                }

                return _repositorio.ListarComprobantes(desde, hasta);
            }
        }
    }
}
