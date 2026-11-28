namespace ParqueaderoZonasSuscripciones.Modelos
{
    public class Tiquete
    {
        public const decimal MultaTiquetePerdido = 10000m;
        public const decimal RecargoNocturno = 1.25m;
        public const int HorasParaAbandono = 72;
        private const int MinutosGratis = 10;
        private const int MinutosPorFraccion = 15;

        public string CodigoId { get; private set; }
        public DateTime HoraIngreso { get; private set; }
        public DateTime? HoraSalida { get; private set; }
        public decimal ValorCalculado { get; private set; }
        public string FormaPago { get; set; }
        public EstadoTiquete Estado { get; private set; }
        public string OperarioIngreso { get; private set; }
        public string CajeroSalida { get; private set; }
        public string DocumentoRetira { get; private set; }
        public string MotivoAnulacion { get; private set; }
        public Vehiculo Vehiculo { get; private set; }
        public Zona Zona { get; private set; }

        public Tiquete(string codigoId, DateTime horaIngreso, Vehiculo vehiculo,
            Zona zona, string operarioIngreso)
        {
            if (string.IsNullOrWhiteSpace(codigoId))
                throw new ArgumentException("El código del tiquete no puede estar vacío.");

            CodigoId = codigoId.Trim();
            HoraIngreso = horaIngreso;
            Vehiculo = vehiculo ?? throw new ArgumentNullException(nameof(vehiculo));
            Zona = zona ?? throw new ArgumentNullException(nameof(zona));
            OperarioIngreso = operarioIngreso?.Trim() ?? "";
            CajeroSalida = "";
            DocumentoRetira = "";
            MotivoAnulacion = "";
            FormaPago = "";
            Estado = EstadoTiquete.Abierto;

            Zona.Tiquetes.Add(this);
            Vehiculo.HistorialTiquetes.Add(this);
        }

        // Reconstruye un tiquete guardado en la base de datos con su estado real
        // (cerrado, con valor, cajero, etc.) sin volver a ejecutar las reglas de cierre.
        public static Tiquete Restaurar(string codigoId, DateTime horaIngreso, DateTime? horaSalida,
            decimal valorCalculado, string formaPago, EstadoTiquete estado, string operarioIngreso,
            string cajeroSalida, string documentoRetira, string motivoAnulacion,
            Vehiculo vehiculo, Zona zona)
        {
            Tiquete tiquete = new Tiquete(codigoId, horaIngreso, vehiculo, zona, operarioIngreso);
            tiquete.HoraSalida = horaSalida;
            tiquete.ValorCalculado = valorCalculado;
            tiquete.FormaPago = formaPago ?? "";
            tiquete.Estado = estado;
            tiquete.CajeroSalida = cajeroSalida ?? "";
            tiquete.DocumentoRetira = documentoRetira ?? "";
            tiquete.MotivoAnulacion = motivoAnulacion ?? "";
            return tiquete;
        }

        // El vehículo sigue adentro (y ocupa espacio) si el tiquete está abierto o abandonado.
        public bool EstaAdentro => Estado == EstadoTiquete.Abierto || Estado == EstadoTiquete.Abandonado;

        // Más de 72 horas adentro sin salida: se marca como abandonado.
        public bool DebeMarcarseAbandonado(DateTime ahora)
        {
            return Estado == EstadoTiquete.Abierto
                && (ahora - HoraIngreso) > TimeSpan.FromHours(HorasParaAbandono);
        }

        public void MarcarAbandonado()
        {
            if (Estado != EstadoTiquete.Abierto)
                throw new InvalidOperationException("Solo un tiquete abierto puede marcarse como abandonado.");

            Estado = EstadoTiquete.Abandonado;
        }

        // Registro erróneo corregido por el administrador: libera el espacio y queda en auditoría.
        public void Anular(string motivo)
        {
            if (string.IsNullOrWhiteSpace(motivo))
                throw new ArgumentException("Para anular un tiquete se debe indicar el motivo.");
            if (Estado != EstadoTiquete.Abierto)
                throw new InvalidOperationException("Solo se puede anular un tiquete abierto.");

            Estado = EstadoTiquete.Anulado;
            MotivoAnulacion = motivo.Trim();
            ValorCalculado = 0m;
        }

        // Momento hasta el cual se calcula la permanencia.
        private DateTime Hasta => HoraSalida ?? DateTime.Now;

        // Fracciones de 15 minutos, redondeando hacia arriba. Menos de 10 minutos no se cobra;
        // desde 10 minutos se cobra al menos una fracción (10 min = 1, 16 min = 2).
        public int Fracciones()
        {
            TimeSpan permanencia = Hasta - HoraIngreso;

            if (permanencia < TimeSpan.FromMinutes(MinutosGratis))
                return 0;

            long ticksFraccion = TimeSpan.FromMinutes(MinutosPorFraccion).Ticks;
            return (int)((permanencia.Ticks + ticksFraccion - 1) / ticksFraccion);
        }

        private static bool EsHoraNocturna(DateTime hora)
        {
            return hora.Hour >= 22 || hora.Hour < 6;
        }

        // ¿Alguna parte de la estadía cae entre las 10 p. m. y las 6 a. m.?
        // Se calcula por intersección de intervalos, sin recorrer minuto a minuto.
        public bool EsNocturno()
        {
            DateTime fin = Hasta;

            for (DateTime dia = HoraIngreso.Date; dia <= fin.Date; dia = dia.AddDays(1))
            {
                if (Solapa(dia, dia.AddHours(6), HoraIngreso, fin))
                    return true;
                if (Solapa(dia.AddHours(22), dia.AddDays(1), HoraIngreso, fin))
                    return true;
            }

            return false;
        }

        private static bool Solapa(DateTime inicio1, DateTime fin1, DateTime inicio2, DateTime fin2)
        {
            return inicio1 < fin2 && inicio2 < fin1;
        }

        // Cada fracción vale TarifaBase / 4 y se evalúa en el instante en que empieza:
        //  - si es nocturna (10 p. m. - 6 a. m.), se recarga 25 %;
        //  - se multiplica por el factor del usuario en ese instante (tarifa plana, 50 %, plena);
        //  - el tope diario se aplica por día calendario (se reinicia a la medianoche).
        public decimal CalcularValor()
        {
            if (!EstaAdentro)
                return ValorCalculado;

            int fracciones = Fracciones();
            decimal valorFraccion = Vehiculo.TarifaBase() / 4m;
            var acumuladoPorDia = new Dictionary<DateTime, decimal>();

            for (int i = 0; i < fracciones; i++)
            {
                DateTime inicioFraccion = HoraIngreso.AddMinutes(MinutosPorFraccion * i);

                decimal factorUsuario = Vehiculo.Propietario.FactorPorHora(inicioFraccion);
                if (factorUsuario == 0m)
                    continue;

                decimal valor = valorFraccion * factorUsuario;
                if (EsHoraNocturna(inicioFraccion))
                    valor *= RecargoNocturno;

                DateTime dia = inicioFraccion.Date;
                acumuladoPorDia[dia] = acumuladoPorDia.GetValueOrDefault(dia) + valor;
            }

            decimal tope = Vehiculo.TopeDiario();
            decimal total = acumuladoPorDia.Values.Sum(v => Math.Min(v, tope));

            return Math.Round(total, 0, MidpointRounding.AwayFromZero);
        }

        // Procedimiento de tiquete perdido: tiempo real + multa administrativa,
        // y es obligatorio registrar el documento de quien retira el vehículo.
        public decimal CerrarSinTiquete(string cajeroSalida, string documentoRetira,
            DateTime? horaSalida = null)
        {
            if (string.IsNullOrWhiteSpace(documentoRetira))
                throw new ArgumentException("El procedimiento de tiquete perdido exige el documento de quien retira el vehículo.");

            decimal tiempoReal = Cerrar(horaSalida ?? DateTime.Now, cajeroSalida,
                documentoRetira, sinTiquete: true);

            ValorCalculado = tiempoReal + MultaTiquetePerdido;
            return ValorCalculado;
        }

        public decimal Cerrar(DateTime horaSalida, string cajeroSalida,
            string documentoRetira, bool sinTiquete = false)
        {
            if (!EstaAdentro)
                throw new InvalidOperationException("Este tiquete ya está cerrado.");

            if (horaSalida < HoraIngreso)
                throw new ArgumentException("La salida no puede ser anterior al ingreso.");

            HoraSalida = horaSalida;
            CajeroSalida = cajeroSalida?.Trim() ?? "";
            DocumentoRetira = documentoRetira?.Trim() ?? "";
            ValorCalculado = CalcularValor();
            Estado = sinTiquete ? EstadoTiquete.CerradoSinTiquete : EstadoTiquete.Cerrado;

            return ValorCalculado;
        }
    }
}
