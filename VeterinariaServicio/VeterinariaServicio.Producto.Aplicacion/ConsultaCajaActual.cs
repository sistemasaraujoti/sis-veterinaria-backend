using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>La caja abierta con su resumen, ventas por medio de pago y movimientos (o Abierta = false).</summary>
    public class ConsultaCajaActual
    {
        public class Ejecuta : IRequest<CajaActualDto>
        {
        }

        public class Manejador : IRequestHandler<Ejecuta, CajaActualDto>
        {
            private readonly ICajaRepository _repositorio;
            public Manejador(ICajaRepository repositorio) => _repositorio = repositorio;

            public Task<CajaActualDto> Handle(Ejecuta request, CancellationToken cancellationToken) =>
                _repositorio.ObtenerActual();
        }
    }
}
