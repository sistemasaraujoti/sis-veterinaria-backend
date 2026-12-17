using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Usuario.Aplicacion;
using static VeterinariaServicio.Usuario.Aplicacion.Login;

namespace VeterinariaServicio.Api.Usuario.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuarioController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ILogger<UsuarioController> _logger;

        public UsuarioController(IMediator mediator, ILogger<UsuarioController> logger)
        {
            _mediator = mediator;
            _logger = logger;
        }

        public class LogoutRequest
        {
            public string? Dni { get; set; }
        }

        /// <summary>
        /// Cierre de sesión. Hoy no hay token (JWT diferido), así que no hay nada que invalidar en el
        /// servidor: solo se deja constancia en el log. Cuando se aplique JWT, aquí se revocará el token.
        /// </summary>
        [HttpPost("logout")]
        public IActionResult Logout([FromBody] LogoutRequest? data)
        {
            if (string.IsNullOrWhiteSpace(data?.Dni))
                return BadRequest(new { mensaje = "Falta el DNI del usuario" });

            _logger.LogInformation("Cierre de sesión del usuario {Dni} a las {Fecha:O}", data.Dni, DateTimeOffset.Now);
            return NoContent();
        }

        // ------------------------------------------------------------------ Permisos (G03)
        // Gateway: /api/usuarios. La lista nunca devuelve la clave.

        [HttpGet]
        public async Task<ActionResult<List<VeterinariaServicio.Usuario.Aplicacion.Dtos.UsuarioListaDto>>> Listar()
        {
            return await _mediator.Send(new ConsultaUsuarios.Ejecuta());
        }

        [HttpPost]
        public async Task<IActionResult> Registrar(RegistrarUsuario.Ejecuta data)
        {
            try
            {
                var id = await _mediator.Send(data);
                return Ok(new { idUsuario = id, dni = data.Dni.Trim() });
            }
            catch (UsuarioInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{dni}")]
        public async Task<IActionResult> Actualizar(string dni, ActualizarUsuario.Ejecuta data)
        {
            data.Dni = dni;
            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = "Usuario actualizado" });
            }
            catch (UsuarioNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (UsuarioInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Habilita ('1') o deshabilita ('0'). CodUsuario = DNI de quien lo pide.</summary>
        [HttpPut("{dni}/estado")]
        public async Task<IActionResult> CambiarEstado(string dni, CambiarEstadoUsuario.Ejecuta data)
        {
            data.Dni = dni;

            if (data.Estado != "0" && data.Estado != "1")
                return BadRequest(new { mensaje = "El estado debe ser '1' (habilitar) o '0' (deshabilitar)" });

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = data.Estado == "1" ? "Usuario habilitado" : "Usuario deshabilitado" });
            }
            catch (UsuarioNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (UsuarioInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpPost("login")]
        public async Task<ActionResult<Login.Resultado>> Login(Login.Ejecuta data)
        {
            try
           {
                var resultado = await _mediator.Send(data);
                return Ok(resultado);
           }
                catch (CredencialesInvalidasException)
            {
                 return Unauthorized(new { mensaje = "Credenciales inválidas" });
            }
        }
    }
}
