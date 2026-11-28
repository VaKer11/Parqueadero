namespace ParqueaderoZonasSuscripciones.Modelos
{
    // Lista de restricción: placas con antecedente que no pueden ingresar mientras
    // la restricción no esté resuelta (requieren autorización del administrador).
    public class Restriccion
    {
        public string Id { get; private set; }
        public string Placa { get; private set; }
        public string Motivo { get; private set; }
        public DateTime FechaRegistro { get; private set; }
        public bool Resuelta { get; private set; }
        public DateTime? FechaResolucion { get; private set; }

        public Restriccion(string placa, string motivo, DateTime? fechaRegistro = null, string? id = null,
            bool resuelta = false, DateTime? fechaResolucion = null)
        {
            if (string.IsNullOrWhiteSpace(placa))
                throw new ArgumentException("La placa no puede estar vacía.");
            if (string.IsNullOrWhiteSpace(motivo))
                throw new ArgumentException("El motivo de la restricción no puede estar vacío.");

            Id = id ?? Guid.NewGuid().ToString("N");
            Placa = placa.Trim().ToUpper();
            Motivo = motivo.Trim();
            FechaRegistro = fechaRegistro ?? DateTime.Now;
            Resuelta = resuelta;
            FechaResolucion = fechaResolucion;
        }

        public void Resolver(DateTime? fecha = null)
        {
            if (Resuelta)
                throw new InvalidOperationException("La restricción ya está resuelta.");

            Resuelta = true;
            FechaResolucion = fecha ?? DateTime.Now;
        }
    }
}
