namespace ParqueaderoZonasSuscripciones.Modelos
{
    public class Zona
    {
        public string Nombre { get; private set; }
        public int Nivel { get; private set; }
        public decimal Capacidad { get; private set; }
        public bool RestriccionAltura { get; private set; }
        public bool EsZonaMotos { get; private set; }

        public List<Tiquete> Tiquetes { get; private set; }
        public List<Suscripcion> Suscripciones { get; private set; }

        public Zona(string nombre, int nivel, decimal capacidad, bool restriccionAltura,
            bool esZonaMotos = false)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException("El nombre de la zona no puede estar vacío.");
            if (nivel < 0)
                throw new ArgumentOutOfRangeException(nameof(nivel), "El nivel no puede ser negativo.");
            if (capacidad < 0)
                throw new ArgumentOutOfRangeException(nameof(capacidad), "La capacidad no puede ser negativa.");

            Nombre = nombre.Trim();
            Nivel = nivel;
            Capacidad = capacidad;
            RestriccionAltura = restriccionAltura;
            EsZonaMotos = esZonaMotos;
            Tiquetes = new List<Tiquete>();
            Suscripciones = new List<Suscripcion>();
        }

        // Suma de puestos consumidos por los vehículos que están adentro (1,5 por camioneta).
        public decimal EspacioOcupado()
        {
            return Tiquetes
                .Where(t => t.EstaAdentro)
                .Sum(t => t.Vehiculo.EspacioQueOcupa());
        }

        // Espacio asignable a ocasionales en ese instante:
        // capacidad - ocupado - reservado (de suscriptores que NO están adentro).
        public decimal EspacioDisponible(DateTime? hora = null)
        {
            DateTime momento = hora ?? DateTime.Now;
            return Math.Max(0m, Capacidad - EspacioOcupado() - PuestosReservados(momento));
        }

        // Espacio reservado por cupos garantizados vigentes en ese horario,
        // solo de titulares que no tienen un vehículo adentro en esta zona.
        public decimal PuestosReservados(DateTime? hora = null)
        {
            DateTime momento = hora ?? DateTime.Now;
            return Suscripciones
                .Where(s => !TitularEstaAdentro(s.Titular))
                .Sum(s => s.ReservaEspacio(momento));
        }

        public bool TieneEspacioPara(Vehiculo vehiculo, DateTime? hora = null)
        {
            if (vehiculo == null || !vehiculo.PuedeUsar(this))
                return false;

            DateTime momento = hora ?? DateTime.Now;

            // Si quien llega es un suscriptor con cupo en esta zona, su propia
            // reserva está disponible para él.
            decimal libre = Capacidad
                - EspacioOcupado()
                - PuestosReservados(momento)
                + ReservaPropia(vehiculo.Propietario, momento);

            return libre >= vehiculo.EspacioQueOcupa();
        }

        private decimal ReservaPropia(Usuario propietario, DateTime momento)
        {
            Suscripcion? suscripcion = propietario.Suscripcion;

            if (suscripcion == null
                || suscripcion.ZonaAsignada != this
                || TitularEstaAdentro(propietario))
                return 0m;

            return suscripcion.ReservaEspacio(momento);
        }

        private bool TitularEstaAdentro(Usuario titular)
        {
            return Tiquetes.Any(t => t.EstaAdentro
                && t.Vehiculo.Propietario == titular);
        }

        public override string ToString()
        {
            return $"{Nombre} (nivel {Nivel}) - Disponible: {EspacioDisponible()} de {Capacidad}";
        }
    }
}
