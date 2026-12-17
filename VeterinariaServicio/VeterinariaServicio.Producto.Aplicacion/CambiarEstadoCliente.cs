using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Habilita o deshabilita un cliente (la "eliminación" es lógica).</summary>
    public class CambiarEstadoCliente
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }

            /// <summary>Lo completa el controlador con el id de la ruta.</summary>
            public long IdCliente { get; set; }

            /// <summary>"1" = habilitar, "0" = deshabilitar.</summary>
            public string Estado { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IClienteRepository _repositorio;
            public Manejador(IClienteRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var resultado = await _repositorio.CambiarEstado(request.IdCliente, request.Estado, request.CodUsuario);

                // fn_cambiar_estado_cliente: 1 = hecho; 0 = no existe; -2 = estado inválido; -3 = cliente genérico
                return resultado switch
                {
                    1 => Unit.Value,
                    0 => throw new ClienteNoEncontradoException(),
                    -3 => throw new ClienteGenericoException(),
                    _ => throw new ArgumentException("El estado debe ser '1' (habilitar) o '0' (deshabilitar)")
                };
            }
        }
    }
}
