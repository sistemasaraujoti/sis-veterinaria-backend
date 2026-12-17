using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Busca si el producto ya existe en la base con otro código (aviso temprano al agregar en el popup de registro).</summary>
    public class ConsultaProductoDuplicado
    {
        public class Ejecuta : IRequest<string?>
        {
            public string IdProducto { get; set; } = string.Empty;
            public string IdCategoria { get; set; } = string.Empty;
            public string IdMaterial { get; set; } = string.Empty;
            public string IdTalla { get; set; } = string.Empty;
            public string Descripcion { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, string?>
        {
            private readonly IProductoRepository _repositorio;
            public Manejador(IProductoRepository repositorio) => _repositorio = repositorio;

            public Task<string?> Handle(Ejecuta request, CancellationToken ct) =>
                _repositorio.BuscarDuplicado(
                    request.IdProducto, request.IdCategoria, request.IdMaterial, request.IdTalla, request.Descripcion);
        }
    }
}
