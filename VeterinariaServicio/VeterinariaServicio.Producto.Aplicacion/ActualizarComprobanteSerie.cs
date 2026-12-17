using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ActualizarComprobanteSerie
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }

            /// <summary>Lo completan el controlador con los datos de la ruta (la serie actual).</summary>
            public string Codigo { get; set; } = string.Empty;
            public string Serie { get; set; } = string.Empty;

            /// <summary>Nombre nuevo de la serie (puede ser el mismo).</summary>
            public string SerieNueva { get; set; } = string.Empty;

            /// <summary>Último correlativo usado; el "siguiente" es este + 1.</summary>
            public int Correlativo { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IComprobanteSerieRepository _repositorio;
            public Manejador(IComprobanteSerieRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var resultado = await _repositorio.Actualizar(r.Codigo, r.Serie, r.SerieNueva, r.Correlativo, r.CodUsuario);

                // fn_actualizar_serie: 1 = ok; 0 = no existe
                return resultado == 1 ? Unit.Value : throw new ComprobanteSerieNoEncontradaException();
            }
        }
    }
}
