using System.Collections.Concurrent;
using System.Security.Cryptography;
using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Excepciones;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Servicios
{
    public class AutenticacionServicio : IAutenticacionServicio
    {
        private static readonly TimeSpan DuracionSesion = TimeSpan.FromHours(8);

        private readonly IRepositorioPersonal _personal;
        private readonly ConcurrentDictionary<string, SesionActiva> _sesiones =
            new ConcurrentDictionary<string, SesionActiva>();

        public AutenticacionServicio(IRepositorioPersonal personal)
        {
            _personal = personal;
        }

        public SesionActiva IniciarSesion(string nombreUsuario, string clave)
        {
            string buscado = nombreUsuario?.Trim().ToLowerInvariant() ?? "";
            CuentaPersonal? cuenta = _personal.ObtenerTodas().FirstOrDefault(c => c.NombreUsuario == buscado);

            // El mismo mensaje para usuario inexistente o clave incorrecta: no revela cuál falló.
            if (cuenta == null || !cuenta.VerificarClave(clave))
                throw new NoAutenticadoException("Usuario o clave incorrectos.");

            string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            SesionActiva sesion = new SesionActiva(token, cuenta.NombreUsuario, cuenta.NombreCompleto,
                cuenta.Rol, DateTime.Now.Add(DuracionSesion));

            _sesiones[token] = sesion;
            return sesion;
        }

        public SesionActiva? ObtenerSesion(string? token)
        {
            if (string.IsNullOrWhiteSpace(token) || !_sesiones.TryGetValue(token, out SesionActiva? sesion))
                return null;

            if (sesion.Expira < DateTime.Now)
            {
                _sesiones.TryRemove(token, out _);
                return null;
            }

            return sesion;
        }

        public void CerrarSesion(string? token)
        {
            if (!string.IsNullOrWhiteSpace(token))
                _sesiones.TryRemove(token, out _);
        }

        // Cuentas de demostración (se crean solo la primera vez, con la base vacía).
        public void CargarCuentasDePruebaSiVacio()
        {
            if (_personal.ObtenerTodas().Count > 0)
                return;

            _personal.Guardar(CuentaPersonal.Crear("admin", "Administrador del parqueadero", Rol.Administrador, "Admin123*"));
            _personal.Guardar(CuentaPersonal.Crear("operario1", "Operario de turno", Rol.Operario, "Operario123*"));
            _personal.Guardar(CuentaPersonal.Crear("cajero1", "Cajero de turno", Rol.Cajero, "Cajero123*"));
        }
    }
}
