using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Tallas que ya tiene registradas un producto (para el combo del popup Aumentar Stock).</summary>
    public class ConsultaTallasProducto
    {
        public class Ejecuta : IRequest<List<TallaStockDto>>
        {
            public string IdProducto { get; set; } = string.Empty;

            /// <summary>Si viene, solo las tallas de ese material; si no, las de todos.</summary>
            public string? IdMaterial { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<TallaStockDto>>
        {
            private readonly IProductoRepository _repositorio;
            public Manejador(IProductoRepository repositorio) => _repositorio = repositorio;

            public async Task<List<TallaStockDto>> Handle(Ejecuta request, CancellationToken ct)
            {
                var tallas = await _repositorio.ListarTallas(request.IdProducto, request.IdMaterial);
                return tallas.Select(t => new TallaStockDto
                {
                    IdProducto = t.IdProducto,
                    IdTalla = t.IdTalla,
                    IdMaterial = t.IdMaterial,
                    Material = t.Material,
                    Descripcion = t.Descripcion,
                    Stock = t.Stock
                }).ToList();
            }
        }
    }
}
