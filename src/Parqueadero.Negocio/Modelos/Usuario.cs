using ParqueaderoZonasSuscripciones.Excepciones;

namespace ParqueaderoZonasSuscripciones.Modelos
{
    // Clase abstracta: cada tipo de usuario (Ocasional, Mensualista, Residente) es una subclase
    // que decide por sí misma su límite de vehículos, su horario de cupo y sus factores de tarifa.
    // Así no hace falta un switch sobre TipoUsuario: se llama al método y cada subclase responde.
    public abstract class Usuario
    {
        public string Documento { get; private set; }
        public string Nombre { get; set; }
        public string Telefono { get; set; }

        public List<Vehiculo> Vehiculos { get; private set; }
        public Suscripcion? Suscripcion { get; set; }

        // Lo que cambia entre tipos de usuario: lo define cada subclase.
        public abstract TipoUsuario TipoUsuario { get; }
        public abstract bool PuedeTenerSuscripcion { get; }
        protected abstract int LimiteVehiculos { get; }
        public abstract bool CubreHorarioDeCupo(DateTime hora);

        // Regla del residente: puede registrar dos vehículos, pero solo uno adentro a la vez.
        public virtual bool SoloUnVehiculoAdentro => false;

        // Factor de la tarifa MENSUAL (el residente paga el 70 %).
        public virtual decimal FactorTarifa() => 1.00m;

        // Factor por hora cuando NO está cubierto por su cupo garantizado.
        // Por defecto es tarifa plena; el mensualista lo refina (50 % fuera de su horario).
        protected virtual decimal FactorFueraDeCupo(DateTime hora) => 1m;

        protected Usuario(string documento, string nombre, string telefono)
        {
            if (string.IsNullOrWhiteSpace(documento))
                throw new ArgumentException("El documento no puede estar vacío.");
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException("El nombre no puede estar vacío.");

            Documento = documento.Trim();
            Nombre = nombre.Trim();
            Telefono = telefono?.Trim() ?? "";
            Vehiculos = new List<Vehiculo>();
        }

        // Método fábrica: único lugar donde se elige la subclase al CREAR un usuario
        // (por ejemplo, cuando llega un dato "tipo" desde la API). Después de creado,
        // el resto del sistema ya no pregunta por el tipo.
        public static Usuario Crear(string documento, string nombre, string telefono, TipoUsuario tipo)
        {
            return tipo switch
            {
                TipoUsuario.Mensualista => new UsuarioMensualista(documento, nombre, telefono),
                TipoUsuario.Residente => new UsuarioResidente(documento, nombre, telefono),
                _ => new UsuarioOcasional(documento, nombre, telefono)
            };
        }

        public void AgregarVehiculo(Vehiculo vehiculo)
        {
            if (vehiculo == null)
                throw new ArgumentNullException(nameof(vehiculo));

            if (Vehiculos.Contains(vehiculo))
                return;

            if (Vehiculos.Count >= LimiteVehiculos)
                throw new LimiteVehiculosException(
                    $"Un usuario {TipoUsuario} puede registrar máximo {LimiteVehiculos} vehículo(s).");

            Vehiculos.Add(vehiculo);
        }

        public bool TieneCupoGarantizado(DateTime hora)
        {
            return Suscripcion != null
                && Suscripcion.CupoGarantizado
                && Suscripcion.EstaVigente(hora)
                && CubreHorarioDeCupo(hora);
        }

        // Factor sobre la tarifa POR HORA en un instante dado:
        //   0   -> está cubierto por su tarifa plana (cupo garantizado en ese horario)
        //   otro -> lo decide la subclase (0.5 mensualista fuera de horario, 1 en los demás casos)
        public decimal FactorPorHora(DateTime hora)
        {
            if (TieneCupoGarantizado(hora))
                return 0m;

            return FactorFueraDeCupo(hora);
        }

        // La tarifa mensual depende del tipo de vehículo Y del tipo de usuario.
        public decimal TarifaMensual(Vehiculo vehiculo)
        {
            if (vehiculo == null)
                throw new ArgumentNullException(nameof(vehiculo));

            return Math.Round(vehiculo.TarifaMensualBase() * FactorTarifa(), 0, MidpointRounding.AwayFromZero);
        }
    }
}
