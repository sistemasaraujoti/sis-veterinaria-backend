using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Búsqueda de clientes habilitados para el buscador de ventas (por documento o nombre, con tope de filas).</summary>
    public class BuscarClientes
    {
        /// <summary>Mínimo de caracteres para buscar: con menos se devolvería media tabla.</summary>
        public const int MinimoCaracteres = 3;
        public const int LimitePorDefecto = 10;
        public const int LimiteMaximo = 20;

        public class Ejecuta : IRequest<List<ClienteDto>>
        {
            public string Texto { get; set; } = string.Empty;
            public int Limite { get; set; } = LimitePorDefecto;
        }

        public class Manejador : IRequestHandler<Ejecuta, List<ClienteDto>>
        {
            private readonly IClienteRepository _repositorio;
            public Manejador(IClienteRepository repositorio) => _repositorio = repositorio;

            public async Task<List<ClienteDto>> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var texto = (request.Texto ?? string.Empty).Trim();
                if (texto.Length < MinimoCaracteres)
                {
                    return new List<ClienteDto>();
                }

                var limite = Math.Clamp(request.Limite, 1, LimiteMaximo);
                var clientes = await _repositorio.Buscar(texto, limite);
                return clientes.Select(ClienteMapeo.ADto).ToList();
            }
        }
    }
}
