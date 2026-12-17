using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// Anulación interna de una venta: devuelve el stock y la marca como anulada. No se comunica con SUNAT,
    /// por eso la base solo la permite si SUNAT nunca aceptó el comprobante.
    /// </summary>
    public class AnularVenta
    {
        public const int MaximoMotivo = 250;

        public class Ejecuta : IRequest<VentaAnuladaDto>
        {
            public long IdVenta { get; set; }
            public string? Motivo { get; set; }
            public string? CodUsuario { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, VentaAnuladaDto>
        {
            private readonly IVentaRepository _repositorio;
            public Manejador(IVentaRepository repositorio) => _repositorio = repositorio;

            public Task<VentaAnuladaDto> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var motivo = r.Motivo?.Trim() ?? string.Empty;
                if (motivo.Length == 0)
                {
                    throw new VentaInvalidaException("Falta el motivo de la anulación");
                }
                if (motivo.Length > MaximoMotivo)
                {
                    throw new VentaInvalidaException($"El motivo de la anulación no puede pasar de {MaximoMotivo} caracteres");
                }

                var usuario = r.CodUsuario?.Trim() ?? string.Empty;
                if (usuario.Length == 0)
                {
                    throw new VentaInvalidaException("Falta el usuario que anula la venta");
                }
                if (r.IdVenta <= 0)
                {
                    throw new VentaInvalidaException("La venta no existe");
                }

                return _repositorio.Anular(r.IdVenta, motivo, usuario);
            }
        }
    }
}
