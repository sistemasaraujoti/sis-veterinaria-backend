using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ActualizarComprobante
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }

            /// <summary>Lo completa el controlador con el código de la ruta.</summary>
            public string Codigo { get; set; } = string.Empty;
            public string? Descripcion { get; set; }
            public string? PrefijoSerie { get; set; }
            public bool EsSunat { get; set; } = true;
            public bool RequiereRuc { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IComprobanteRepository _repositorio;
            public Manejador(IComprobanteRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var resultado = await _repositorio.Actualizar(new Comprobante
                {
                    Codigo = r.Codigo,
                    Descripcion = r.Descripcion ?? string.Empty,
                    PrefijoSerie = r.PrefijoSerie,
                    EsSunat = r.EsSunat,
                    RequiereRuc = r.RequiereRuc
                }, r.CodUsuario);

                // fn_actualizar_comprobante: 1 = ok; 0 = no existe
                return resultado == 1 ? Unit.Value : throw new ComprobanteNoEncontradoException();
            }
        }
    }
}
