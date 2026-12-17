using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public static class ProveedorMapeo
    {
        public static ProveedorDto ADto(Proveedor p) => new()
        {
            CodProveedor = p.CodProveedor,
            Ruc = p.Ruc,
            RazonSocial = p.RazonSocial,
            Direccion = p.Direccion,
            Telefono = p.Telefono,
            Correo = p.Correo,
            Estado = p.Estado
        };
    }

    public class ConsultaProveedor
    {
        public class Ejecuta : IRequest<List<ProveedorDto>>
        {
            /// <summary>true = solo los habilitados; false = todos (página de Proveedores).</summary>
            public bool SoloHabilitados { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<ProveedorDto>>
        {
            private readonly IProveedorRepository _repositorio;
            public Manejador(IProveedorRepository repositorio) => _repositorio = repositorio;

            public async Task<List<ProveedorDto>> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var proveedores = await _repositorio.Listar(request.SoloHabilitados);
                return proveedores.Select(ProveedorMapeo.ADto).ToList();
            }
        }
    }

    public class BuscarProveedorRuc
    {
        public class Ejecuta : IRequest<ProveedorDto?>
        {
            public string Ruc { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, ProveedorDto?>
        {
            private readonly IProveedorRepository _repositorio;
            public Manejador(IProveedorRepository repositorio) => _repositorio = repositorio;

            public async Task<ProveedorDto?> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var proveedor = await _repositorio.BuscarPorRuc(request.Ruc);
                return proveedor is null ? null : ProveedorMapeo.ADto(proveedor);
            }
        }
    }
}
