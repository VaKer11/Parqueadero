using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Servicios
{
    // Resultado de registrar una salida. Si el vehículo no tenía registro de ingreso
    // (tiquete perdido sin registro), Tiquete es null y solo hay un valor a cobrar.
    public class ResultadoSalida
    {
        public decimal Valor { get; }
        public Tiquete? Tiquete { get; }
        public bool SinRegistroDeIngreso { get; }

        public ResultadoSalida(decimal valor, Tiquete? tiquete, bool sinRegistroDeIngreso)
        {
            Valor = valor;
            Tiquete = tiquete;
            SinRegistroDeIngreso = sinRegistroDeIngreso;
        }
    }
}
