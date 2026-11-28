using Microsoft.AspNetCore.Mvc;
using ParqueaderoZonasSuscripciones.Api.Dtos;
using ParqueaderoZonasSuscripciones.Api.Seguridad;
using ParqueaderoZonasSuscripciones.Modelos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Api.Controllers
{
    // Crear, renovar y cambiar el estado de las suscripciones: solo el administrador.
    [ApiController]
    [Route("api/suscripciones")]
    public class SuscripcionesController : ControllerBase
    {
        private readonly IParqueaderoServicio _servicio;

        public SuscripcionesController(IParqueaderoServicio servicio)
        {
            _servicio = servicio;
        }

        // GET /api/suscripciones
        [HttpGet]
        [Autorizar(Rol.Administrador)]
        public ActionResult<IEnumerable<SuscripcionDto>> Listar()
        {
            return Ok(_servicio.ListarSuscripciones().Select(s => s.ADto()).ToList());
        }

        // POST /api/suscripciones -> 201 | 400 | 401 | 403 | 404
        [HttpPost]
        [Autorizar(Rol.Administrador)]
        public ActionResult<SuscripcionDto> Crear([FromBody] CrearSuscripcionSolicitud solicitud)
        {
            var suscripcion = _servicio.RegistrarSuscripcion(solicitud.DocumentoTitular,
                solicitud.Zona, solicitud.FechaInicio);
            return StatusCode(StatusCodes.Status201Created, suscripcion.ADto());
        }

        // PUT /api/suscripciones/{documento}/suspender -> 200 | 401 | 403 | 404 | 409
        [HttpPut("{documento}/suspender")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<SuscripcionDto> Suspender(string documento)
        {
            return Ok(_servicio.SuspenderSuscripcion(documento).ADto());
        }

        // PUT /api/suscripciones/{documento}/reactivar -> 200 | 401 | 403 | 404
        [HttpPut("{documento}/reactivar")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<SuscripcionDto> Reactivar(string documento)
        {
            return Ok(_servicio.ReactivarSuscripcion(documento).ADto());
        }

        // PUT /api/suscripciones/{documento}/cancelar -> 200 | 401 | 403 | 404
        [HttpPut("{documento}/cancelar")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<SuscripcionDto> Cancelar(string documento)
        {
            return Ok(_servicio.CancelarSuscripcion(documento).ADto());
        }
    }
}
