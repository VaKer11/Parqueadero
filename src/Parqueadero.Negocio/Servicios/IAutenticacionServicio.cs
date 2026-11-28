using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Servicios
{
    public record SesionActiva(string Token, string NombreUsuario, string NombreCompleto, Rol Rol, DateTime Expira);

    // Inicio de sesión del personal. El cliente del parqueadero no inicia sesión.
    public interface IAutenticacionServicio
    {
        SesionActiva IniciarSesion(string nombreUsuario, string clave);
        SesionActiva? ObtenerSesion(string? token);
        void CerrarSesion(string? token);
        void CargarCuentasDePruebaSiVacio();
    }
}
