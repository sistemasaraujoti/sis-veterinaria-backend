using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class RegistrarComprobanteSerie
    {
        public class Ejecuta : IRequest<string>
        {
            public string? CodUsuario { get; set; }
            public string Codigo { get; set; } = string.Empty;
            public string Serie { get; set; } = string.Empty;

            /// <summary>Último número ya usado (0 si la serie es nueva).</summary>
            public int CorrelativoInicial { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, string>
        {
            private readonly IComprobanteSerieRepository _repositorio;
            public Manejador(IComprobanteSerieRepository repositorio) => _repositorio = repositorio;

            public Task<string> Handle(Ejecuta r, CancellationToken cancellationToken) =>
                _repositorio.Registrar(r.Codigo, r.Serie, r.CorrelativoInicial, r.CodUsuario);
        }
    }
}
