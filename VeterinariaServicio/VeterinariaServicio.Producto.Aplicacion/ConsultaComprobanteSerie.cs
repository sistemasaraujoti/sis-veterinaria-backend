using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ConsultaComprobanteSerie
    {
        public class Ejecuta : IRequest<List<ComprobanteSerieDto>>
        {
            /// <summary>Tipo de comprobante (01, 03...); null = las series de todos.</summary>
            public string? Codigo { get; set; }

            /// <summary>true = solo las habilitadas (combo de ventas); false = todas.</summary>
            public bool SoloHabilitadas { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<ComprobanteSerieDto>>
        {
            private readonly IComprobanteSerieRepository _repositorio;
            public Manejador(IComprobanteSerieRepository repositorio) => _repositorio = repositorio;

            public async Task<List<ComprobanteSerieDto>> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var series = await _repositorio.Listar(request.Codigo, request.SoloHabilitadas);
                return series.Select(s => new ComprobanteSerieDto
                {
                    Codigo = s.Codigo,
                    Descripcion = s.Descripcion,
                    Serie = s.Serie,
                    Correlativo = s.Correlativo,
                    Siguiente = s.Siguiente,
                    Estado = s.Estado
                }).ToList();
            }
        }
    }
}
