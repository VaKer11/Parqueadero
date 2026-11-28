namespace ParqueaderoZonasSuscripciones.Modelos
{
    public class Suscripcion
    {
        public const int DiasAlertaVencimiento = 5;   // "Por vencer": vence en 5 días o menos.
        public const int DiaLimiteProrrateo = 20;     // Se prorratea si se contrata después del día 20.

        // Solo guarda los estados que decide una persona (Suspendida/Cancelada).
        // Vigente, PorVencer y Vencida se calculan a partir de las fechas.
        private EstadoSuscripcion? _estadoForzado;

        public Usuario Titular { get; private set; }
        public DateTime FechaInicio { get; private set; }
        public DateTime FechaFin { get; private set; }
        public Zona ZonaAsignada { get; private set; }
        public bool CupoGarantizado { get; private set; }

        public EstadoSuscripcion Estado => EstadoEn(DateTime.Now);

        // Solo para guardar y restaurar: estado decidido por una persona (Suspendida/Cancelada).
        public EstadoSuscripcion? EstadoForzado => _estadoForzado;

        public void RestaurarEstadoForzado(EstadoSuscripcion? estado)
        {
            _estadoForzado = estado;
        }

        public Suscripcion(Usuario titular, DateTime fechaInicio, DateTime fechaFin,
            Zona zonaAsignada, bool cupoGarantizado)
        {
            if (titular == null)
                throw new ArgumentNullException(nameof(titular));
            if (!titular.PuedeTenerSuscripcion)
                throw new ArgumentException("Un usuario ocasional no tiene suscripción.");
            if (fechaFin.Date < fechaInicio.Date)
                throw new ArgumentException("La fecha final no puede ser anterior a la fecha inicial.");

            Titular = titular;
            FechaInicio = fechaInicio;
            FechaFin = fechaFin;
            ZonaAsignada = zonaAsignada ?? throw new ArgumentNullException(nameof(zonaAsignada));
            CupoGarantizado = cupoGarantizado;

            // Una renovación reemplaza a la suscripción anterior: no se debe reservar dos veces.
            Suscripcion? anterior = titular.Suscripcion;
            if (anterior != null)
                anterior.ZonaAsignada.Suscripciones.Remove(anterior);

            titular.Suscripcion = this;
            ZonaAsignada.Suscripciones.Add(this);
        }

        // La suscripción va de fecha a fecha: quien contrata el 15 paga hasta el 14 del mes siguiente.
        public static DateTime CalcularFechaFin(DateTime fechaInicio)
        {
            return fechaInicio.Date.AddMonths(1).AddDays(-1);
        }

        public EstadoSuscripcion EstadoEn(DateTime momento)
        {
            if (_estadoForzado.HasValue)
                return _estadoForzado.Value;

            if (momento.Date > FechaFin.Date)
                return EstadoSuscripcion.Vencida;

            if ((FechaFin.Date - momento.Date).Days <= DiasAlertaVencimiento)
                return EstadoSuscripcion.PorVencer;

            return EstadoSuscripcion.Vigente;
        }

        public void Suspender()
        {
            if (_estadoForzado == EstadoSuscripcion.Cancelada)
                throw new InvalidOperationException("Una suscripción cancelada no puede suspenderse.");
            _estadoForzado = EstadoSuscripcion.Suspendida;
        }

        public void Reactivar()
        {
            if (_estadoForzado == EstadoSuscripcion.Suspendida)
                _estadoForzado = null;
        }

        public void Cancelar()
        {
            _estadoForzado = EstadoSuscripcion.Cancelada;
        }

        // Vigente y Por vencer conservan el cupo. Vencida, Suspendida y Cancelada no.
        public bool EstaVigente(DateTime hoy)
        {
            if (hoy.Date < FechaInicio.Date || hoy.Date > FechaFin.Date)
                return false;

            EstadoSuscripcion estado = EstadoEn(hoy);
            return estado == EstadoSuscripcion.Vigente || estado == EstadoSuscripcion.PorVencer;
        }

        // Espacio que se aparta en la zona, ocupado o no. Depende del tipo de vehículo registrado:
        // si el titular tiene varios, se aparta el espacio del más grande.
        public decimal ReservaEspacio(DateTime hora)
        {
            if (!CupoGarantizado || !EstaVigente(hora) || !Titular.CubreHorarioDeCupo(hora))
                return 0m;

            if (Titular.Vehiculos.Count == 0)
                return 0m;

            return Titular.Vehiculos.Max(v => v.EspacioQueOcupa());
        }

        // Fracción del primer periodo que se cobra. Se prorratea por días si se contrata
        // después del día 20: desde el día de inicio hasta el fin de ese mes calendario.
        public decimal CalcularProrrateo()
        {
            if (FechaInicio.Day <= DiaLimiteProrrateo)
                return 1m;

            int diasMes = DateTime.DaysInMonth(FechaInicio.Year, FechaInicio.Month);
            int diasRestantes = diasMes - FechaInicio.Day + 1;
            return (decimal)diasRestantes / diasMes;
        }

        // Valor del primer periodo con el vehículo de mayor tarifa del titular
        // (null si todavía no tiene vehículos registrados).
        public decimal? ValorPrimerPeriodoEstimado()
        {
            if (Titular.Vehiculos.Count == 0)
                return null;

            Vehiculo mayor = Titular.Vehiculos.OrderByDescending(v => v.TarifaMensualBase()).First();
            return CalcularValorPrimerPeriodo(mayor);
        }

        // Valor del primer periodo: tarifa mensual (tipo de vehículo x tipo de usuario) x prorrateo.
        public decimal CalcularValorPrimerPeriodo(Vehiculo vehiculo)
        {
            decimal valor = Titular.TarifaMensual(vehiculo) * CalcularProrrateo();
            return Math.Round(valor, 0, MidpointRounding.AwayFromZero);
        }
    }
}
