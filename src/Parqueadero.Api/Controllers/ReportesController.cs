using Microsoft.AspNetCore.Mvc;
using ParqueaderoZonasSuscripciones.Api.Dtos;
using ParqueaderoZonasSuscripciones.Api.Seguridad;
using ParqueaderoZonasSuscripciones.Modelos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Api.Controllers
{
    // Reportes de la sección 10 del documento de dominio. Solo el administrador.
    [ApiController]
    [Route("api/reportes")]
    public class ReportesController : ControllerBase
    {
        private readonly IParqueaderoServicio _servicio;

        public ReportesController(IParqueaderoServicio servicio)
        {
            _servicio = servicio;
        }

        // GET /api/reportes/ocupacion-promedio?desde=&hasta=  (por defecto, los últimos 7 días)
        [HttpGet("ocupacion-promedio")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<IEnumerable<FilaOcupacion>> OcupacionPromedio([FromQuery] DateTime? desde, [FromQuery] DateTime? hasta)
        {
            DateTime fin = hasta ?? DateTime.Today;
            return Ok(_servicio.ReporteOcupacionPromedio(desde ?? fin.AddDays(-6), fin));
        }

        // GET /api/reportes/ingresos-diarios?dia=
        [HttpGet("ingresos-diarios")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<ResumenIngresosDiarios> IngresosDiarios([FromQuery] DateTime? dia)
        {
            return Ok(_servicio.ReporteIngresosDiarios(dia ?? DateTime.Today));
        }

        // GET /api/reportes/suscripciones-por-vencer?dias=10
        [HttpGet("suscripciones-por-vencer")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<IEnumerable<SuscripcionDto>> SuscripcionesPorVencer([FromQuery] int dias = 10)
        {
            return Ok(_servicio.ReporteSuscripcionesPorVencer(dias).Select(s => s.ADto()).ToList());
        }

        // GET /api/reportes/sin-tiquete?anio=&mes=
        [HttpGet("sin-tiquete")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<ResumenSinTiquete> SinTiquete([FromQuery] int? anio, [FromQuery] int? mes)
        {
            return Ok(_servicio.ReporteSinTiquete(anio ?? DateTime.Today.Year, mes ?? DateTime.Today.Month));
        }

        // GET /api/reportes/permanencia?horas=24
        [HttpGet("permanencia")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<IEnumerable<TiqueteDto>> Permanencia([FromQuery] int horas = 24)
        {
            return Ok(_servicio.ReportePermanencia(horas).Select(t => t.ADto()).ToList());
        }

        // GET /api/reportes/diferencias-caja?desde=&hasta=
        [HttpGet("diferencias-caja")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<IEnumerable<CierreCajaDto>> DiferenciasDeCaja([FromQuery] DateTime? desde, [FromQuery] DateTime? hasta)
        {
            DateTime fin = hasta ?? DateTime.Today;
            return Ok(_servicio.ReporteDiferenciasDeCaja(desde ?? fin.AddDays(-30), fin)
                .Select(c => c.ADto()).ToList());
        }

        // GET /api/reportes/rechazos?desde=&hasta=
        [HttpGet("rechazos")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<ResumenRechazos> Rechazos([FromQuery] DateTime? desde, [FromQuery] DateTime? hasta)
        {
            DateTime fin = hasta ?? DateTime.Today;
            return Ok(_servicio.ReporteRechazos(desde ?? fin.AddDays(-30), fin));
        }
    }
}
