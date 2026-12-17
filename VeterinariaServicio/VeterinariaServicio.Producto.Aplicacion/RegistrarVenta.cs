using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class RegistrarVenta
    {
        public class Ejecuta : IRequest<VentaRegistradaDto>
        {
            public string? CodUsuario { get; set; }
            public string Codigo { get; set; } = string.Empty;
            public string Serie { get; set; } = string.Empty;
            public DateTime FechaEmision { get; set; }
            public long IdCliente { get; set; }
            public string CodTipoPago { get; set; } = string.Empty;
            public decimal? MontoRecibido { get; set; }
            public string? Observacion { get; set; }
            public List<VentaItemDto> Items { get; set; } = new();
        }

        public class Manejador : IRequestHandler<Ejecuta, VentaRegistradaDto>
        {
            private readonly IVentaRepository _repositorio;
            private readonly ICajaRepository _caja;

            public Manejador(IVentaRepository repositorio, ICajaRepository caja)
            {
                _repositorio = repositorio;
                _caja = caja;
            }

            public async Task<VentaRegistradaDto> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                if (r.Items.Count == 0)
                {
                    throw new VentaInvalidaException("La venta no tiene productos");
                }

                // Regla: no se puede vender sin una caja abierta (así toda venta entra a un cierre de caja).
                var caja = await _caja.ObtenerActual();
                if (!caja.Abierta)
                {
                    throw new VentaInvalidaException("No hay una caja abierta. Abra la caja del día antes de generar una venta.");
                }

                // La función rechaza el mismo producto repetido: se suman las cantidades antes de enviar.
                // Si el mismo producto llega con precios distintos se rechaza (no se puede elegir uno).
                var items = new List<VentaItemDto>();
                foreach (var grupo in r.Items.GroupBy(i => (i.IdProducto.Trim(), i.IdMaterial.Trim(), i.IdTalla.Trim())))
                {
                    var primero = grupo.First();
                    if (grupo.Any(i => i.Precio != primero.Precio))
                    {
                        throw new VentaInvalidaException(
                            $"El producto {primero.IdProducto} tiene precios distintos en la misma venta");
                    }

                    items.Add(new VentaItemDto
                    {
                        IdProducto = grupo.Key.Item1,
                        IdMaterial = grupo.Key.Item2,
                        IdTalla = grupo.Key.Item3,
                        Cantidad = grupo.Sum(i => i.Cantidad),
                        Precio = primero.Precio
                    });
                }

                return await _repositorio.Registrar(r.Codigo, r.Serie, r.FechaEmision, r.IdCliente, r.CodTipoPago,
                    r.MontoRecibido, r.Observacion, r.CodUsuario, items);
            }
        }
    }
}
