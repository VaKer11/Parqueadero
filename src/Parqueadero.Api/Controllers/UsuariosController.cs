using Microsoft.AspNetCore.Mvc;
using ParqueaderoZonasSuscripciones.Api.Dtos;
using ParqueaderoZonasSuscripciones.Api.Seguridad;
using ParqueaderoZonasSuscripciones.Modelos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Api.Controllers
{
    [ApiController]
    [Route("api/usuarios")]
    public class UsuariosController : ControllerBase
    {
        private readonly IParqueaderoServicio _servicio;

        public UsuariosController(IParqueaderoServicio servicio)
        {
            _servicio = servicio;
        }

        // GET /api/usuarios -> 200 | 401 | 403
        [HttpGet]
        [Autorizar(Rol.Operario, Rol.Cajero)]
        public ActionResult<IEnumerable<UsuarioDto>> Listar()
        {
            return Ok(_servicio.ListarUsuarios().Select(u => u.ADto()).ToList());
        }

        // POST /api/usuarios -> 201 | 400 | 401 | 403 | 409
        [HttpPost]
        [Autorizar(Rol.Operario)]
        public ActionResult<UsuarioDto> Crear([FromBody] CrearUsuarioSolicitud solicitud)
        {
            var usuario = _servicio.RegistrarUsuario(solicitud.Documento, solicitud.Nombre,
                solicitud.Telefono ?? "", solicitud.TipoUsuario);
            return StatusCode(StatusCodes.Status201Created, usuario.ADto());
        }
    }
}
