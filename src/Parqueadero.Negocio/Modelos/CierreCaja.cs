namespace ParqueaderoZonasSuscripciones.Modelos
{
    // Cierre de caja de un cajero en un turno: compara lo que el sistema espera en efectivo
    // con lo que el cajero declara. La diferencia es lo que se reporta.
    public class CierreCaja
    {
        public string Id { get; private set; }
        public string Cajero { get; private set; }
        public DateTime Fecha { get; private set; }
        public Turno Turno { get; private set; }
        public decimal ValorEsperado { get; private set; }
        public decimal ValorDeclarado { get; private set; }
        public DateTime FechaCierre { get; private set; }

        // Positivo = sobra dinero; negativo = falta dinero.
        public decimal Diferencia => ValorDeclarado - ValorEsperado;

        public CierreCaja(string cajero, DateTime fecha, Turno turno, decimal valorEsperado,
            decimal valorDeclarado, DateTime fechaCierre, string? id = null)
        {
            Id = id ?? Guid.NewGuid().ToString("N");
            Cajero = cajero;
            Fecha = fecha.Date;
            Turno = turno;
            ValorEsperado = valorEsperado;
            ValorDeclarado = valorDeclarado;
            FechaCierre = fechaCierre;
        }

        // Intervalo de tiempo que cubre cada turno en la fecha indicada.
        public static (DateTime Inicio, DateTime Fin) Ventana(Turno turno, DateTime fecha)
        {
            DateTime dia = fecha.Date;

            return turno switch
            {
                Turno.Manana => (dia.AddHours(6), dia.AddHours(14)),
                Turno.Tarde => (dia.AddHours(14), dia.AddHours(22)),
                _ => (dia.AddHours(22), dia.AddDays(1).AddHours(6))
            };
        }
    }
}
