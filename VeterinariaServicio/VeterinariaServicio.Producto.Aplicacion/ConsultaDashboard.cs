using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// Datos del Dashboard. El Administrador (perfil 01) ve todo el negocio; cualquier otro perfil ve solo sus ventas
    /// (y no ve caja, tope RUS ni ventas por usuario). El alcance lo decide el backend según el perfil del usuario.
    /// </summary>
    public class ConsultaDashboard
    {
        /// <summary>Perfil que ve todo el negocio.</summary>
        public const string PerfilAdministrador = "01";

        public class Ejecuta : IRequest<DashboardDto>
        {
            public int? Anio { get; set; }
            /// <summary>DNI del usuario que abre el Dashboard (obligatorio).</summary>
            public string? CodUsuario { get; set; }
            /// <summary>M este mes, H hoy, A mes anterior (ventas por usuario).</summary>
            public string? PeriodoUsuario { get; set; }
            /// <summary>0 este mes, -1 mes anterior (ventas por día).</summary>
            public int MesOffset { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, DashboardDto>
        {
            private readonly IDashboardRepository _repositorio;
            private readonly ICajaRepository _caja;

            public Manejador(IDashboardRepository repositorio, ICajaRepository caja)
            {
                _repositorio = repositorio;
                _caja = caja;
            }

            public async Task<DashboardDto> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var codUsuario = string.IsNullOrWhiteSpace(r.CodUsuario) ? null : r.CodUsuario.Trim();
                if (codUsuario is null)
                    throw new ArgumentException("Indique el usuario del Dashboard.");

                var perfil = await _repositorio.ObtenerPerfil(codUsuario);
                if (perfil is null)
                    throw new ArgumentException("El usuario no existe o está deshabilitado.");
                var soloPropio = perfil.Trim() != PerfilAdministrador;

                var periodo = (r.PeriodoUsuario ?? "M").Trim().ToUpperInvariant();
                if (periodo is not ("M" or "H" or "A")) periodo = "M";
                var offset = r.MesOffset < 0 ? -1 : 0;

                var dto = await _repositorio.Obtener(r.Anio, soloPropio ? codUsuario : null, periodo, offset);
                dto.SoloPropio = soloPropio;

                if (soloPropio)
                {
                    // El perfil Propio no ve lo que es de todo el negocio.
                    dto.Tope = null;
                    dto.Caja = null;
                    dto.PorUsuario = null;
                    dto.TotalPorUsuario = 0;
                }
                else
                {
                    var actual = await _caja.ObtenerActual();
                    dto.Caja = new DashboardCajaDto
                    {
                        Abierta = actual.Abierta,
                        FechaApertura = actual.Resumen?.FechaApertura,
                        EfectivoEsperado = actual.Resumen?.EfectivoEsperado ?? 0m
                    };
                }
                return dto;
            }
        }
    }
}
