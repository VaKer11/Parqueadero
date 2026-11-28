using ParqueaderoZonasSuscripciones.Api.Dtos;
using ParqueaderoZonasSuscripciones.Excepciones;

namespace ParqueaderoZonasSuscripciones.Api.Middleware
{
    // Traduce las excepciones del negocio a respuestas HTTP claras.
    // Así los controladores no necesitan try-catch y el front siempre recibe { codigo, mensaje }.
    //   NoEncontrado            -> 404
    //   RegistroDuplicado, SinCupo, VehiculoYaDentro -> 409 (conflicto con el estado actual)
    //   NoAutenticado           -> 401 (falta iniciar sesión)
    //   AccesoDenegado, PlacaRestringida, SuscripcionSuspendida -> 403 (no tiene permitido)
    //   ZonaNoPermitida, LimiteVehiculos -> 422 (la regla del dominio no lo permite)
    //   ArgumentException       -> 400 (datos inválidos)
    //   InvalidOperation        -> 409 (la operación no aplica al estado actual)
    //   Persistencia / otras    -> 500
    public class ManejadorExcepcionesMiddleware
    {
        private readonly RequestDelegate _siguiente;
        private readonly ILogger<ManejadorExcepcionesMiddleware> _registro;

        public ManejadorExcepcionesMiddleware(RequestDelegate siguiente,
            ILogger<ManejadorExcepcionesMiddleware> registro)
        {
            _siguiente = siguiente;
            _registro = registro;
        }

        public async Task InvokeAsync(HttpContext contexto)
        {
            try
            {
                await _siguiente(contexto);
            }
            catch (Exception ex)
            {
                await Responder(contexto, ex);
            }
        }

        private async Task Responder(HttpContext contexto, Exception ex)
        {
            (int estado, string codigo, string mensaje) = ex switch
            {
                NoEncontradoException => (StatusCodes.Status404NotFound, "NoEncontrado", ex.Message),
                RegistroDuplicadoException => (StatusCodes.Status409Conflict, "RegistroDuplicado", ex.Message),
                SinCupoException => (StatusCodes.Status409Conflict, "SinCupo", ex.Message),
                VehiculoYaDentroException => (StatusCodes.Status409Conflict, "VehiculoYaDentro", ex.Message),
                NoAutenticadoException => (StatusCodes.Status401Unauthorized, "NoAutenticado", ex.Message),
                AccesoDenegadoException => (StatusCodes.Status403Forbidden, "AccesoDenegado", ex.Message),
                PlacaRestringidaException => (StatusCodes.Status403Forbidden, "PlacaRestringida", ex.Message),
                SuscripcionSuspendidaException => (StatusCodes.Status403Forbidden, "SuscripcionSuspendida", ex.Message),
                ZonaNoPermitidaException => (StatusCodes.Status422UnprocessableEntity, "ZonaNoPermitida", ex.Message),
                LimiteVehiculosException => (StatusCodes.Status422UnprocessableEntity, "LimiteVehiculos", ex.Message),
                ArgumentException => (StatusCodes.Status400BadRequest, "DatosInvalidos", ex.Message),
                InvalidOperationException => (StatusCodes.Status409Conflict, "OperacionNoPermitida", ex.Message),
                PersistenciaException => (StatusCodes.Status500InternalServerError, "ErrorDeDatos",
                    "No se pudo completar la operación por un problema con la base de datos."),
                _ => (StatusCodes.Status500InternalServerError, "ErrorInterno",
                    "Ocurrió un error inesperado en el servidor.")
            };

            if (estado >= 500)
                _registro.LogError(ex, "Error al procesar {Metodo} {Ruta}", contexto.Request.Method, contexto.Request.Path);

            if (contexto.Response.HasStarted)
                throw ex;

            contexto.Response.Clear();
            contexto.Response.StatusCode = estado;
            await contexto.Response.WriteAsJsonAsync(new ErrorDto(codigo, mensaje));
        }
    }
}
