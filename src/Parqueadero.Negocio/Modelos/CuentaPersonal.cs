using System.Security.Cryptography;

namespace ParqueaderoZonasSuscripciones.Modelos
{
    // Cuenta de una persona del personal (operario, cajero o administrador).
    // La clave nunca se guarda: solo un hash PBKDF2 con una sal aleatoria.
    public class CuentaPersonal
    {
        private const int Iteraciones = 100000;

        public string NombreUsuario { get; private set; }
        public string NombreCompleto { get; private set; }
        public Rol Rol { get; private set; }
        public string ClaveHash { get; private set; }
        public string Sal { get; private set; }

        private CuentaPersonal(string nombreUsuario, string nombreCompleto, Rol rol,
            string claveHash, string sal)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario))
                throw new ArgumentException("El nombre de usuario no puede estar vacío.");
            if (string.IsNullOrWhiteSpace(nombreCompleto))
                throw new ArgumentException("El nombre completo no puede estar vacío.");

            NombreUsuario = nombreUsuario.Trim().ToLowerInvariant();
            NombreCompleto = nombreCompleto.Trim();
            Rol = rol;
            ClaveHash = claveHash;
            Sal = sal;
        }

        public static CuentaPersonal Crear(string nombreUsuario, string nombreCompleto, Rol rol, string clave)
        {
            if (string.IsNullOrWhiteSpace(clave) || clave.Length < 8)
                throw new ArgumentException("La clave debe tener al menos 8 caracteres.");

            byte[] sal = RandomNumberGenerator.GetBytes(16);
            string hash = Convert.ToBase64String(Calcular(clave, sal));
            return new CuentaPersonal(nombreUsuario, nombreCompleto, rol, hash, Convert.ToBase64String(sal));
        }

        public static CuentaPersonal Restaurar(string nombreUsuario, string nombreCompleto, Rol rol,
            string claveHash, string sal)
        {
            return new CuentaPersonal(nombreUsuario, nombreCompleto, rol, claveHash, sal);
        }

        public bool VerificarClave(string? clave)
        {
            if (string.IsNullOrEmpty(clave))
                return false;

            byte[] esperado = Convert.FromBase64String(ClaveHash);
            byte[] calculado = Calcular(clave, Convert.FromBase64String(Sal));
            return CryptographicOperations.FixedTimeEquals(esperado, calculado);
        }

        private static byte[] Calcular(string clave, byte[] sal)
        {
            return Rfc2898DeriveBytes.Pbkdf2(clave, sal, Iteraciones, HashAlgorithmName.SHA256, 32);
        }
    }
}
