using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public static class ClienteMapeo
    {
        public static ClienteDto ADto(Cliente c) => new()
        {
            IdCliente = c.IdCliente,
            Codigo = c.Codigo,
            TipoDocumento = c.TipoDocumento,
            NumeroDocumento = c.NumeroDocumento,
            NombreCompleto = c.NombreCompleto,
            Nombres = c.Nombres,
            ApellidoPaterno = c.ApellidoPaterno,
            ApellidoMaterno = c.ApellidoMaterno,
            RazonSocial = c.RazonSocial,
            NombreComercial = c.NombreComercial,
            Direccion = c.Direccion,
            Ubigeo = c.Ubigeo,
            Email = c.Email,
            Telefono = c.Telefono,
            Estado = c.Estado
        };
    }

    public class ConsultaCliente
    {
        public class Ejecuta : IRequest<List<ClienteDto>>
        {
            /// <summary>true = solo los habilitados; false = todos (página de Clientes).</summary>
            public bool SoloHabilitados { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<ClienteDto>>
        {
            private readonly IClienteRepository _repositorio;
            public Manejador(IClienteRepository repositorio) => _repositorio = repositorio;

            public async Task<List<ClienteDto>> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var clientes = await _repositorio.Listar(request.SoloHabilitados);
                return clientes.Select(ClienteMapeo.ADto).ToList();
            }
        }
    }

    public class BuscarClienteDocumento
    {
        public class Ejecuta : IRequest<ClienteDto?>
        {
            public string TipoDocumento { get; set; } = string.Empty;
            public string NumeroDocumento { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, ClienteDto?>
        {
            private readonly IClienteRepository _repositorio;
            public Manejador(IClienteRepository repositorio) => _repositorio = repositorio;

            public async Task<ClienteDto?> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var cliente = await _repositorio.BuscarPorDocumento(request.TipoDocumento, request.NumeroDocumento);
                return cliente is null ? null : ClienteMapeo.ADto(cliente);
            }
        }
    }
}
