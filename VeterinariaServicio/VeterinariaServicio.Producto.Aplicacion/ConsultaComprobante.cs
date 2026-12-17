using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ConsultaComprobante
    {
        public class Ejecuta : IRequest<List<ComprobanteDto>>
        {
            /// <summary>true = solo los habilitados (combos de ventas); false = todos (página de Comprobantes).</summary>
            public bool SoloHabilitados { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<ComprobanteDto>>
        {
            private readonly IComprobanteRepository _repositorio;
            public Manejador(IComprobanteRepository repositorio) => _repositorio = repositorio;

            public async Task<List<ComprobanteDto>> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var comprobantes = await _repositorio.Listar(request.SoloHabilitados);
                return comprobantes.Select(c => new ComprobanteDto
                {
                    Codigo = c.Codigo,
                    Descripcion = c.Descripcion,
                    PrefijoSerie = c.PrefijoSerie,
                    EsSunat = c.EsSunat,
                    RequiereRuc = c.RequiereRuc,
                    Estado = c.Estado
                }).ToList();
            }
        }
    }
}
