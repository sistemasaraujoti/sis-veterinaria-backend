using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class RegistrarProveedor
    {
        public class Ejecuta : IRequest<string>
        {
            public string? CodUsuario { get; set; }
            public string Ruc { get; set; } = string.Empty;
            public string? RazonSocial { get; set; }
            public string? Direccion { get; set; }
            public string? Telefono { get; set; }
            public string? Correo { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, string>
        {
            private readonly IProveedorRepository _repositorio;
            public Manejador(IProveedorRepository repositorio) => _repositorio = repositorio;

            public Task<string> Handle(Ejecuta r, CancellationToken cancellationToken) =>
                _repositorio.Registrar(new Proveedor
                {
                    Ruc = r.Ruc,
                    RazonSocial = r.RazonSocial ?? string.Empty,
                    Direccion = r.Direccion,
                    Telefono = r.Telefono,
                    Correo = r.Correo
                }, r.CodUsuario);
        }
    }
}
