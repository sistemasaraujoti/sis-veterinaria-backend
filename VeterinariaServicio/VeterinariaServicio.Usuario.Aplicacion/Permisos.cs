using MediatR;
using VeterinariaServicio.Usuario.Aplicacion.Dtos;
using VeterinariaServicio.Usuario.Aplicacion.Interfaces;

namespace VeterinariaServicio.Usuario.Aplicacion
{
    // Casos de uso de la pantalla Permisos. Las reglas de negocio (DNI repetido, ultimo administrador,
    // padre del menu, etc.) las aplica la base (Scripts\permisos.sql); aqui solo se orquesta.

    public class ConsultaUsuarios
    {
        public class Ejecuta : IRequest<List<UsuarioListaDto>> { }
        public class Manejador(IPermisosRepository repo) : IRequestHandler<Ejecuta, List<UsuarioListaDto>>
        {
            public Task<List<UsuarioListaDto>> Handle(Ejecuta r, CancellationToken ct) => repo.ListarUsuarios();
        }
    }

    public class RegistrarUsuario
    {
        public class Ejecuta : IRequest<int>
        {
            public string? CodUsuario { get; set; }
            public string Dni { get; set; } = string.Empty;
            public string Nombre { get; set; } = string.Empty;
            public string Paterno { get; set; } = string.Empty;
            public string? Materno { get; set; }
            public string? Genero { get; set; }
            public string Clave { get; set; } = string.Empty;
            public string? CodPerfil { get; set; }
        }
        public class Manejador(IPermisosRepository repo) : IRequestHandler<Ejecuta, int>
        {
            public Task<int> Handle(Ejecuta r, CancellationToken ct) =>
                repo.RegistrarUsuario(r.Dni.Trim(), r.Nombre, r.Paterno, r.Materno, r.Genero, r.Clave, r.CodPerfil, r.CodUsuario);
        }
    }

    public class ActualizarUsuario
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }
            public string Dni { get; set; } = string.Empty;
            public string Nombre { get; set; } = string.Empty;
            public string Paterno { get; set; } = string.Empty;
            public string? Materno { get; set; }
            public string? Genero { get; set; }
            /// <summary>Vacia = no cambia la clave.</summary>
            public string? Clave { get; set; }
            public string? CodPerfil { get; set; }
        }
        public class Manejador(IPermisosRepository repo) : IRequestHandler<Ejecuta, Unit>
        {
            public async Task<Unit> Handle(Ejecuta r, CancellationToken ct)
            {
                var n = await repo.ActualizarUsuario(r.Dni, r.Nombre, r.Paterno, r.Materno, r.Genero, r.Clave, r.CodPerfil, r.CodUsuario);
                if (n == 0) throw new UsuarioNoEncontradoException();
                return Unit.Value;
            }
        }
    }

    public class CambiarEstadoUsuario
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string Dni { get; set; } = string.Empty;
            public string Estado { get; set; } = string.Empty;
            /// <summary>DNI de quien lo pide (no puede deshabilitarse a si mismo).</summary>
            public string? CodUsuario { get; set; }
        }
        public class Manejador(IPermisosRepository repo) : IRequestHandler<Ejecuta, Unit>
        {
            public async Task<Unit> Handle(Ejecuta r, CancellationToken ct)
            {
                var n = await repo.CambiarEstadoUsuario(r.Dni, r.Estado, r.CodUsuario);
                if (n == 0) throw new UsuarioNoEncontradoException();
                return Unit.Value;
            }
        }
    }

    public class ConsultaPerfiles
    {
        public class Ejecuta : IRequest<List<PerfilDto>> { }
        public class Manejador(IPermisosRepository repo) : IRequestHandler<Ejecuta, List<PerfilDto>>
        {
            public Task<List<PerfilDto>> Handle(Ejecuta r, CancellationToken ct) => repo.ListarPerfiles();
        }
    }

    public class RegistrarPerfil
    {
        public class Ejecuta : IRequest<string>
        {
            public string? CodUsuario { get; set; }
            public string Nombre { get; set; } = string.Empty;
        }
        public class Manejador(IPermisosRepository repo) : IRequestHandler<Ejecuta, string>
        {
            public Task<string> Handle(Ejecuta r, CancellationToken ct) => repo.RegistrarPerfil(r.Nombre, r.CodUsuario);
        }
    }

    public class ActualizarPerfil
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }
            public string CodPerfil { get; set; } = string.Empty;
            public string Nombre { get; set; } = string.Empty;
            public string Estado { get; set; } = "1";
        }
        public class Manejador(IPermisosRepository repo) : IRequestHandler<Ejecuta, Unit>
        {
            public async Task<Unit> Handle(Ejecuta r, CancellationToken ct)
            {
                var n = await repo.ActualizarPerfil(r.CodPerfil, r.Nombre, r.Estado, r.CodUsuario);
                if (n == 0) throw new PerfilNoEncontradoException();
                return Unit.Value;
            }
        }
    }

    public class ConsultaMenusPermisos
    {
        public class Ejecuta : IRequest<List<PermisoMenuDto>> { }
        public class Manejador(IPermisosRepository repo) : IRequestHandler<Ejecuta, List<PermisoMenuDto>>
        {
            public Task<List<PermisoMenuDto>> Handle(Ejecuta r, CancellationToken ct) => repo.ListarMenus();
        }
    }

    public class ConsultaMenusDePerfil
    {
        public class Ejecuta : IRequest<List<string>> { public string CodPerfil { get; set; } = string.Empty; }
        public class Manejador(IPermisosRepository repo) : IRequestHandler<Ejecuta, List<string>>
        {
            public Task<List<string>> Handle(Ejecuta r, CancellationToken ct) => repo.ListarMenusDePerfil(r.CodPerfil);
        }
    }

    public class GuardarMenusDePerfil
    {
        public class Ejecuta : IRequest<int>
        {
            public string? CodUsuario { get; set; }
            public string CodPerfil { get; set; } = string.Empty;
            public List<string> CodMenus { get; set; } = new();
        }
        /// <summary>Devuelve cuantos usuarios se actualizaron.</summary>
        public class Manejador(IPermisosRepository repo) : IRequestHandler<Ejecuta, int>
        {
            public Task<int> Handle(Ejecuta r, CancellationToken ct) =>
                repo.GuardarMenusDePerfil(r.CodPerfil, r.CodMenus, r.CodUsuario);
        }
    }
}
