using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ActualizarProveedor
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }

            /// <summary>Lo completa el controlador con el código de la ruta.</summary>
            public string CodProveedor { get; set; } = string.Empty;
            public string? RazonSocial { get; set; }
            public string? Direccion { get; set; }
            public string? Telefono { get; set; }
            public string? Correo { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IProveedorRepository _repositorio;
            public Manejador(IProveedorRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var resultado = await _repositorio.Actualizar(new Proveedor
                {
                    CodProveedor = r.CodProveedor,
                    RazonSocial = r.RazonSocial ?? string.Empty,
                    Direccion = r.Direccion,
                    Telefono = r.Telefono,
                    Correo = r.Correo
                }, r.CodUsuario);

                // fn_actualizar_proveedor: 1 = ok; 0 = no existe; -1 = proveedor genérico
                return resultado switch
                {
                    1 => Unit.Value,
                    0 => throw new ProveedorNoEncontradoException(),
                    _ => throw new ProveedorGenericoException()
                };
            }
        }
    }
}
