using Microsoft.AspNetCore.Mvc;
using ParqueaderoZonasSuscripciones.Api.Dtos;
using ParqueaderoZonasSuscripciones.Api.Seguridad;
using ParqueaderoZonasSuscripciones.Modelos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Api.Controllers
{
    // Lista de restricción: placas con antecedente que no pueden ingresar sin autorización.
    [ApiController]
    [Route("api/restricciones")]
    public class RestriccionesController : ControllerBase
    {
        private readonly IParqueaderoServicio _servicio;

        public RestriccionesController(IParqueaderoServicio servicio)
        {
            _servicio = servicio;
        }

        // GET /api/restricciones -> 200 | 401 | 403
        [HttpGet]
        [Autorizar(Rol.Operario)]
        public ActionResult<IEnumerable<RestriccionDto>> Listar()
        {
            return Ok(_servicio.ListarRestricciones().Select(r => r.ADto()).ToList());
        }

        // POST /api/restricciones -> 201 | 400 | 401 | 403 | 409
        [HttpPost]
        [Autorizar(Rol.Administrador)]
        public ActionResult<RestriccionDto> Crear([FromBody] RestriccionSolicitud solicitud)
        {
            string actor = HttpContext.SesionActual().NombreUsuario;
            var restriccion = _servicio.RegistrarRestriccion(solicitud.Placa, solicitud.Motivo, actor);
            return StatusCode(StatusCodes.Status201Created, restriccion.ADto());
        }

        // PUT /api/restricciones/{placa}/resolver -> 200 | 401 | 403 | 404
        [HttpPut("{placa}/resolver")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<IEnumerable<RestriccionDto>> Resolver(string placa)
        {
            string actor = HttpContext.SesionActual().NombreUsuario;
            return Ok(_servicio.ResolverRestricciones(placa, actor).Select(r => r.ADto()).ToList());
        }
    }
}
