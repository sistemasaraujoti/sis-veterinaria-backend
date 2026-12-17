using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Habilita o deshabilita un proveedor (la "eliminación" es lógica).</summary>
    public class CambiarEstadoProveedor
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }

            /// <summary>Lo completa el controlador con el código de la ruta.</summary>
            public string CodProveedor { get; set; } = string.Empty;

            /// <summary>"1" = habilitar, "0" = deshabilitar.</summary>
            public string Estado { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IProveedorRepository _repositorio;
            public Manejador(IProveedorRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var resultado = await _repositorio.CambiarEstado(request.CodProveedor, request.Estado, request.CodUsuario);

                // fn_cambiar_estado_proveedor: 1 = hecho; 0 = no existe; -2 = estado inválido; -3 = proveedor genérico
                return resultado switch
                {
                    1 => Unit.Value,
                    0 => throw new ProveedorNoEncontradoException(),
                    -3 => throw new ProveedorGenericoException(),
                    _ => throw new ArgumentException("El estado debe ser '1' (habilitar) o '0' (deshabilitar)")
                };
            }
        }
    }
}
