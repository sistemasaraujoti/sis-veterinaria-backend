using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class RegistrarComprobante
    {
        public class Ejecuta : IRequest<string>
        {
            public string? CodUsuario { get; set; }
            public string Codigo { get; set; } = string.Empty;
            public string? Descripcion { get; set; }
            public string? PrefijoSerie { get; set; }
            public bool EsSunat { get; set; } = true;
            public bool RequiereRuc { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, string>
        {
            private readonly IComprobanteRepository _repositorio;
            public Manejador(IComprobanteRepository repositorio) => _repositorio = repositorio;

            public Task<string> Handle(Ejecuta r, CancellationToken cancellationToken) =>
                _repositorio.Registrar(new Comprobante
                {
                    Codigo = r.Codigo,
                    Descripcion = r.Descripcion ?? string.Empty,
                    PrefijoSerie = r.PrefijoSerie,
                    EsSunat = r.EsSunat,
                    RequiereRuc = r.RequiereRuc
                }, r.CodUsuario);
        }
    }
}
