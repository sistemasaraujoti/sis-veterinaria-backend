using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ConsultaTipoPago
    {
        public class Ejecuta : IRequest<List<TipoPagoDto>>
        {
            /// <summary>true = solo los habilitados (combo de ventas); false = todos.</summary>
            public bool SoloHabilitados { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<TipoPagoDto>>
        {
            private readonly ITipoPagoRepository _repositorio;
            public Manejador(ITipoPagoRepository repositorio) => _repositorio = repositorio;

            public async Task<List<TipoPagoDto>> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var tipos = await _repositorio.Listar(request.SoloHabilitados);
                return tipos.Select(t => new TipoPagoDto
                {
                    Codigo = t.Codigo,
                    Descripcion = t.Descripcion,
                    Estado = t.Estado
                }).ToList();
            }
        }
    }
}
