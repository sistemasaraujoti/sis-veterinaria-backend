using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Usuario.Aplicacion;
using VeterinariaServicio.Usuario.Aplicacion.Dtos;

namespace VeterinariaServicio.Api.Usuario.Controllers
{
    /// <summary>Perfiles y menus por perfil (Mantenimiento > Permisos). Gateway: /api/perfiles.</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class PerfilController : ControllerBase
    {
        private readonly IMediator _mediator;

        public PerfilController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<ActionResult<List<PerfilDto>>> Listar()
        {
            return await _mediator.Send(new ConsultaPerfiles.Ejecuta());
        }

        /// <summary>Todos los menus (para el arbol de casillas).</summary>
        [HttpGet("menus")]
        public async Task<ActionResult<List<PermisoMenuDto>>> ListarMenus()
        {
            return await _mediator.Send(new ConsultaMenusPermisos.Ejecuta());
        }

        [HttpPost]
        public async Task<IActionResult> Registrar(RegistrarPerfil.Ejecuta data)
        {
            if (string.IsNullOrWhiteSpace(data.Nombre))
                return BadRequest(new { mensaje = "El nombre del perfil es obligatorio" });

            try
            {
                var cod = await _mediator.Send(data);
                return Ok(new { codPerfil = cod, nombre = data.Nombre.Trim() });
            }
            catch (PerfilInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{codPerfil}")]
        public async Task<IActionResult> Actualizar(string codPerfil, ActualizarPerfil.Ejecuta data)
        {
            data.CodPerfil = codPerfil;

            if (data.Estado != "0" && data.Estado != "1")
                return BadRequest(new { mensaje = "El estado debe ser '1' (habilitado) o '0' (deshabilitado)" });

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = "Perfil actualizado" });
            }
            catch (PerfilNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (PerfilInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpGet("{codPerfil}/menus")]
        public async Task<ActionResult<List<string>>> MenusDePerfil(string codPerfil)
        {
            return await _mediator.Send(new ConsultaMenusDePerfil.Ejecuta { CodPerfil = codPerfil });
        }

        /// <summary>Reemplaza los menus del perfil y actualiza a los usuarios que lo tienen.</summary>
        [HttpPut("{codPerfil}/menus")]
        public async Task<IActionResult> GuardarMenus(string codPerfil, GuardarMenusDePerfil.Ejecuta data)
        {
            data.CodPerfil = codPerfil;

            try
            {
                var usuarios = await _mediator.Send(data);
                return Ok(new { usuariosActualizados = usuarios });
            }
            catch (PerfilInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}
