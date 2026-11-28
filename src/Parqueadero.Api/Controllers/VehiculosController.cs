using Microsoft.AspNetCore.Mvc;
using ParqueaderoZonasSuscripciones.Api.Dtos;
using ParqueaderoZonasSuscripciones.Api.Seguridad;
using ParqueaderoZonasSuscripciones.Modelos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Api.Controllers
{
    [ApiController]
    [Route("api/vehiculos")]
    public class VehiculosController : ControllerBase
    {
        private readonly IParqueaderoServicio _servicio;

        public VehiculosController(IParqueaderoServicio servicio)
        {
            _servicio = servicio;
        }

        // GET /api/vehiculos -> 200 | 401 | 403
        [HttpGet]
        [Autorizar(Rol.Operario, Rol.Cajero)]
        public ActionResult<IEnumerable<VehiculoDto>> Listar()
        {
            return Ok(_servicio.ListarVehiculos().Select(v => v.ADto()).ToList());
        }

        // POST /api/vehiculos -> 201 | 400 | 401 | 403 | 404 | 409 | 422
        [HttpPost]
        [Autorizar(Rol.Operario)]
        public ActionResult<VehiculoDto> Crear([FromBody] CrearVehiculoSolicitud solicitud)
        {
            var vehiculo = _servicio.RegistrarVehiculo(solicitud.Placa, solicitud.TipoVehiculo,
                solicitud.DocumentoPropietario);
            return StatusCode(StatusCodes.Status201Created, vehiculo.ADto());
        }
    }
}
