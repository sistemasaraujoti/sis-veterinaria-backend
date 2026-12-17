using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class RegistrarCliente
    {
        public class Ejecuta : IRequest<long>
        {
            public string? CodUsuario { get; set; }
            public string TipoDocumento { get; set; } = string.Empty;
            public string NumeroDocumento { get; set; } = string.Empty;
            public string? Nombres { get; set; }
            public string? ApellidoPaterno { get; set; }
            public string? ApellidoMaterno { get; set; }
            public string? RazonSocial { get; set; }
            public string? NombreComercial { get; set; }
            public string? Direccion { get; set; }
            public string? Ubigeo { get; set; }
            public string? Email { get; set; }
            public string? Telefono { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, long>
        {
            private readonly IClienteRepository _repositorio;
            public Manejador(IClienteRepository repositorio) => _repositorio = repositorio;

            public Task<long> Handle(Ejecuta r, CancellationToken cancellationToken) =>
                _repositorio.Registrar(new Cliente
                {
                    TipoDocumento = r.TipoDocumento,
                    NumeroDocumento = r.NumeroDocumento,
                    Nombres = r.Nombres,
                    ApellidoPaterno = r.ApellidoPaterno,
                    ApellidoMaterno = r.ApellidoMaterno,
                    RazonSocial = r.RazonSocial,
                    NombreComercial = r.NombreComercial,
                    Direccion = r.Direccion,
                    Ubigeo = r.Ubigeo,
                    Email = r.Email,
                    Telefono = r.Telefono
                }, r.CodUsuario);
        }
    }
}
