namespace ParqueaderoZonasSuscripciones.Modelos
{
    // Tiquete perdido de un vehículo que no tiene registro de ingreso abierto:
    // se cobra la tarifa máxima diaria más la multa y queda guardado para auditoría.
    public class SalidaSinRegistro
    {
        public string Id { get; private set; }
        public DateTime Fecha { get; private set; }
        public string Placa { get; private set; }
        public TipoVehiculo TipoVehiculo { get; private set; }
        public decimal Valor { get; private set; }
        public string Cajero { get; private set; }
        public string DocumentoRetira { get; private set; }
        public string FormaPago { get; private set; }

        public SalidaSinRegistro(string placa, TipoVehiculo tipoVehiculo, decimal valor, string cajero,
            string documentoRetira, string formaPago, DateTime fecha, string? id = null)
        {
            Id = id ?? Guid.NewGuid().ToString("N");
            Fecha = fecha;
            Placa = placa;
            TipoVehiculo = tipoVehiculo;
            Valor = valor;
            Cajero = cajero?.Trim() ?? "";
            DocumentoRetira = documentoRetira?.Trim() ?? "";
            FormaPago = formaPago?.Trim() ?? "";
        }
    }
}
