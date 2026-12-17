using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Listado de boletas con su estado SUNAT para la pantalla "Estado SUNAT".</summary>
    public class ListarBoletasSunat
    {
        private const int MaximoDias = 366;

        public class Ejecuta : IRequest<List<BoletaSunatDto>>
        {
            public DateTime Desde { get; set; }
            public DateTime Hasta { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<BoletaSunatDto>>
        {
            private readonly ISunatRepository _repositorio;
            public Manejador(ISunatRepository repositorio) => _repositorio = repositorio;

            public async Task<List<BoletaSunatDto>> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                if (r.Desde.Date > r.Hasta.Date)
                {
                    throw new SunatInvalidoException("La fecha 'Desde' no puede ser mayor que 'Hasta'");
                }
                if ((r.Hasta.Date - r.Desde.Date).TotalDays > MaximoDias)
                {
                    throw new SunatInvalidoException($"El rango no puede pasar de {MaximoDias} días");
                }

                return await _repositorio.ListarBoletas(r.Desde.Date, r.Hasta.Date);
            }
        }
    }
}
