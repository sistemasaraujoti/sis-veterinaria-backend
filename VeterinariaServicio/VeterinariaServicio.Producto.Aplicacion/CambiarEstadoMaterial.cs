using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Habilita o deshabilita un material (la "eliminación" es lógica).</summary>
    public class CambiarEstadoMaterial
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }

            /// <summary>Lo completa el controlador con el id de la ruta.</summary>
            public string IdMaterial { get; set; } = string.Empty;

            /// <summary>"1" = habilitar, "0" = deshabilitar.</summary>
            public string Estado { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IMaterialRepository _repositorio;
            public Manejador(IMaterialRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var resultado = await _repositorio.CambiarEstado(request.IdMaterial, request.Estado, request.CodUsuario);

                // fn_cambiar_estado_material: 1 = hecho; 0 = no existe; -1 = tiene productos; -2 = estado inválido
                return resultado switch
                {
                    1 => Unit.Value,
                    0 => throw new MaterialNoEncontradoException(),
                    -1 => throw new MaterialConProductosException(),
                    _ => throw new ArgumentException("El estado debe ser '1' (habilitar) o '0' (deshabilitar)")
                };
            }
        }
    }
}
