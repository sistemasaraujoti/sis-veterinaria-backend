using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// Cambio de prenda: una línea de la venta se cambia por otra prenda (misma cantidad) de igual o mayor precio.
    /// La base mueve el stock y deja la diferencia, si la hay, en la caja abierta. No toca el comprobante.
    /// </summary>
    public class RegistrarCambio
    {
        public const int MaximoMotivo = 250;

        public class Ejecuta : IRequest<CambioRegistradoDto>
        {
            public long IdVenta { get; set; }
            /// <summary>Número de línea de la venta que se devuelve.</summary>
            public int Item { get; set; }
            public int Cantidad { get; set; }
            public string? IdProducto { get; set; }
            public string? IdMaterial { get; set; }
            public string? IdTalla { get; set; }
            /// <summary>Precio unitario de la prenda nueva (no puede ser menor al cobrado en la venta).</summary>
            public decimal PrecioNuevo { get; set; }
            /// <summary>Medio con el que paga la diferencia; solo se exige si la prenda nueva es más cara.</summary>
            public string? CodTipoPago { get; set; }
            public string? Motivo { get; set; }
            public string? CodUsuario { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, CambioRegistradoDto>
        {
            private readonly ICambioRepository _repositorio;
            public Manejador(ICambioRepository repositorio) => _repositorio = repositorio;

            public Task<CambioRegistradoDto> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                if (r.IdVenta <= 0)
                {
                    throw new CambioInvalidoException("La venta no existe");
                }
                if (r.Item <= 0 || r.Item > short.MaxValue)
                {
                    throw new CambioInvalidoException("Falta indicar la línea de la venta que se devuelve");
                }
                if (r.Cantidad <= 0)
                {
                    throw new CambioInvalidoException("La cantidad debe ser mayor a cero");
                }

                var producto = r.IdProducto?.Trim() ?? string.Empty;
                var material = r.IdMaterial?.Trim() ?? string.Empty;
                var talla = r.IdTalla?.Trim() ?? string.Empty;
                if (producto.Length == 0 || material.Length == 0 || talla.Length == 0)
                {
                    throw new CambioInvalidoException("Falta indicar la prenda nueva (código, material y talla)");
                }

                var precio = decimal.Round(r.PrecioNuevo, 2);
                if (precio <= 0)
                {
                    throw new CambioInvalidoException("El precio de la prenda nueva debe ser mayor a cero");
                }

                var motivo = r.Motivo?.Trim() ?? string.Empty;
                if (motivo.Length == 0)
                {
                    throw new CambioInvalidoException("Falta el motivo del cambio");
                }
                if (motivo.Length > MaximoMotivo)
                {
                    throw new CambioInvalidoException($"El motivo del cambio no puede pasar de {MaximoMotivo} caracteres");
                }

                var usuario = r.CodUsuario?.Trim() ?? string.Empty;
                if (usuario.Length == 0)
                {
                    throw new CambioInvalidoException("Falta el usuario que registra el cambio");
                }

                var pago = r.CodTipoPago?.Trim();
                return _repositorio.Registrar(r.IdVenta, r.Item, r.Cantidad, producto, material, talla, precio,
                    string.IsNullOrEmpty(pago) ? null : pago, motivo, usuario);
            }
        }
    }
}
