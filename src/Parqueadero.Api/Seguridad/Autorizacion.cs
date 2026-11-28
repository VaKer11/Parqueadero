using Microsoft.AspNetCore.Mvc.Filters;
using ParqueaderoZonasSuscripciones.Excepciones;
using ParqueaderoZonasSuscripciones.Modelos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Api.Seguridad
{
    // Filtro de autorización por rol.
    //   [Autorizar()]                   -> cualquier persona con sesión iniciada
    //   [Autorizar(Rol.Cajero)]         -> cajero (y administrador)
    //   [Autorizar(Rol.Administrador)]  -> solo administrador
    // El administrador puede hacer todo lo del operario y el cajero, como pide el dominio.
    // Si falla lanza una excepción del negocio y el middleware la convierte en 401 o 403.
    [AttributeUsage(AttributeTargets.Method)]
    public class AutorizarAttribute : Attribute, IAuthorizationFilter
    {
        private readonly Rol[] _roles;

        public AutorizarAttribute(params Rol[] roles)
        {
            _roles = roles;
        }

        public void OnAuthorization(AuthorizationFilterContext contexto)
        {
            IAutenticacionServicio autenticacion =
                contexto.HttpContext.RequestServices.GetRequiredService<IAutenticacionServicio>();

            SesionActiva? sesion = autenticacion.ObtenerSesion(contexto.HttpContext.Request.TokenDeSesion());

            if (sesion == null)
                throw new NoAutenticadoException("Debe iniciar sesión para realizar esta operación.");

            bool permitido = _roles.Length == 0
                || sesion.Rol == Rol.Administrador
                || _roles.Contains(sesion.Rol);

            if (!permitido)
                throw new AccesoDenegadoException("Su rol no tiene permiso para esta operación.");

            contexto.HttpContext.Items["Sesion"] = sesion;
        }
    }

    public static class ExtensionesDeSesion
    {
        // El token viaja en el encabezado "Authorization: Bearer <token>".
        public static string? TokenDeSesion(this HttpRequest peticion)
        {
            string? encabezado = peticion.Headers["Authorization"].FirstOrDefault();
            const string prefijo = "Bearer ";

            return encabezado != null && encabezado.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase)
                ? encabezado.Substring(prefijo.Length).Trim()
                : null;
        }

        // Sesión de la persona autenticada (solo existe en acciones marcadas con [Autorizar]).
        public static SesionActiva SesionActual(this HttpContext contexto)
        {
            return (SesionActiva)contexto.Items["Sesion"]!;
        }
    }
}
