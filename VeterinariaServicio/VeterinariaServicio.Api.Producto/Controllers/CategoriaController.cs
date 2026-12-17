using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriaController : ControllerBase
    {
        private readonly IMediator _mediator;

        public CategoriaController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<ActionResult<List<CategoriaDto>>> Listar([FromQuery] bool soloHabilitadas = false)
        {
            return await _mediator.Send(new ConsultaCategoria.Ejecuta { SoloHabilitadas = soloHabilitadas });
        }

        [HttpPost]
        public async Task<IActionResult> Registrar(RegistrarCategoria.Ejecuta data)
        {
            var error = ValidarDescripcion(data.Descripcion);
            if (error is not null)
            {
                return BadRequest(new { mensaje = error });
            }

            try
            {
                var categoria = await _mediator.Send(data);
                return Ok(categoria);
            }
            catch (CategoriaDuplicadaException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
            catch (CategoriaLimiteException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Actualizar(string id, ActualizarCategoria.Ejecuta data)
        {
            data.IdCategoria = id;

            var error = ValidarDescripcion(data.Descripcion);
            if (error is not null)
            {
                return BadRequest(new { mensaje = error });
            }

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = "Categoría actualizada" });
            }
            catch (CategoriaNoEncontradaException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (CategoriaDuplicadaException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{id}/estado")]
        public async Task<IActionResult> CambiarEstado(string id, CambiarEstadoCategoria.Ejecuta data)
        {
            data.IdCategoria = id;

            if (data.Estado != "0" && data.Estado != "1")
            {
                return BadRequest(new { mensaje = "El estado debe ser '1' (habilitar) o '0' (deshabilitar)" });
            }

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = data.Estado == "1" ? "Categoría habilitada" : "Categoría deshabilitada" });
            }
            catch (CategoriaNoEncontradaException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (CategoriaConProductosException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        private static string? ValidarDescripcion(string? descripcion)
        {
            if (string.IsNullOrWhiteSpace(descripcion))
            {
                return "Ingrese el nombre de la categoría";
            }
            if (descripcion.Trim().Length > 150)
            {
                return "El nombre de la categoría no puede pasar de 150 caracteres";
            }
            return null;
        }
    }
}