using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Habilita o deshabilita una serie (una serie deshabilitada no emite más comprobantes).</summary>
    public class CambiarEstadoComprobanteSerie
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }

            /// <summary>Lo completa el controlador con los datos de la ruta.</summary>
            public string Codigo { get; set; } = string.Empty;
            public string Serie { get; set; } = string.Empty;

            /// <summary>"1" = habilitar, "0" = deshabilitar.</summary>
            public string Estado { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IComprobanteSerieRepository _repositorio;
            public Manejador(IComprobanteSerieRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var resultado = await _repositorio.CambiarEstado(request.Codigo, request.Serie, request.Estado, request.CodUsuario);

                // fn_cambiar_estado_serie: 1 = hecho; 0 = no existe; -2 = estado inválido
                return resultado switch
                {
                    1 => Unit.Value,
                    0 => throw new ComprobanteSerieNoEncontradaException(),
                    _ => throw new ArgumentException("El estado debe ser '1' (habilitar) o '0' (deshabilitar)")
                };
            }
        }
    }
}
