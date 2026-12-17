using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Busca una venta por serie y número para cambiarle una prenda (null si no existe).</summary>
    public class ConsultaVentaParaCambio
    {
        public class Ejecuta : IRequest<CambioVentaDto?>
        {
            public string? Serie { get; set; }
            public int Numero { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, CambioVentaDto?>
        {
            private readonly ICambioRepository _repositorio;
            public Manejador(ICambioRepository repositorio) => _repositorio = repositorio;

            public Task<CambioVentaDto?> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var serie = r.Serie?.Trim().ToUpperInvariant() ?? string.Empty;
                if (serie.Length == 0 || serie.Length > 4)
                {
                    throw new CambioInvalidoException("Indique la serie del comprobante (por ejemplo B001)");
                }
                if (r.Numero <= 0)
                {
                    throw new CambioInvalidoException("Indique el número del comprobante");
                }

                return _repositorio.BuscarVenta(serie, r.Numero);
            }
        }
    }
}
