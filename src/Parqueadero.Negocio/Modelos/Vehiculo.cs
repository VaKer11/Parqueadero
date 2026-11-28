namespace ParqueaderoZonasSuscripciones.Modelos
{
    // Clase abstracta: no se crean Vehiculos directamente.
    // Se crean Moto, Automovil o Camioneta.
    public abstract class Vehiculo
    {
        public string Placa { get; private set; }
        public Usuario Propietario { get; private set; }
        public bool TieneCondicionEspecial { get; set; }

        public List<Tiquete> HistorialTiquetes { get; private set; }

        protected Vehiculo(string placa, Usuario propietario, bool tieneCondicionEspecial = false)
        {
            if (string.IsNullOrWhiteSpace(placa))
                throw new ArgumentException("La placa no puede estar vacía.");

            Placa = placa.Trim().ToUpper();
            Propietario = propietario ?? throw new ArgumentNullException(nameof(propietario));
            TieneCondicionEspecial = tieneCondicionEspecial;
            HistorialTiquetes = new List<Tiquete>();
        }

        public abstract decimal EspacioQueOcupa();
        public abstract decimal TarifaBase();
        public abstract decimal TopeDiario();
        public abstract decimal TarifaMensualBase();

        // Nombre legible del tipo, definido por cada subclase (evita usar GetType().Name).
        public abstract string NombreTipo { get; }

        // Tipo como enumeración (se usa para guardar y para recibir datos desde la API).
        public abstract TipoVehiculo Tipo { get; }

        // Método fábrica: único lugar donde se elige la subclase al CREAR un vehículo.
        public static Vehiculo Crear(TipoVehiculo tipo, string placa, Usuario propietario,
            bool tieneCondicionEspecial = false)
        {
            return tipo switch
            {
                TipoVehiculo.Moto => new Moto(placa, propietario, tieneCondicionEspecial),
                TipoVehiculo.Camioneta => new Camioneta(placa, propietario, tieneCondicionEspecial),
                _ => new Automovil(placa, propietario, tieneCondicionEspecial)
            };
        }

        // Regla general: un vehículo que no es moto usa las zonas de automóviles.
        // Cada subclase refina la regla sin necesidad de preguntar "qué tipo es".
        public virtual bool PuedeUsar(Zona zona)
        {
            return zona != null && !zona.EsZonaMotos;
        }

        public override string ToString()
        {
            return $"{NombreTipo} - {Placa}";
        }
    }
}
