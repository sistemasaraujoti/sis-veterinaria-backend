using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ActualizarCliente
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }

            /// <summary>Lo completa el controlador con el id de la ruta.</summary>
            public long IdCliente { get; set; }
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

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IClienteRepository _repositorio;
            public Manejador(IClienteRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var resultado = await _repositorio.Actualizar(new Cliente
                {
                    IdCliente = r.IdCliente,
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

                // fn_actualizar_cliente: 1 = ok; 0 = no existe; -1 = cliente genérico
                return resultado switch
                {
                    1 => Unit.Value,
                    0 => throw new ClienteNoEncontradoException(),
                    _ => throw new ClienteGenericoException()
                };
            }
        }
    }
}
