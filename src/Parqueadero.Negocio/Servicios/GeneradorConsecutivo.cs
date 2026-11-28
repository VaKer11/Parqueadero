namespace ParqueaderoZonasSuscripciones.Servicios
{
    // PATRÓN SINGLETON (seguro entre hilos).
    // Problema que resuelve: el documento de dominio exige un número consecutivo de tiquete
    // que no se repita. Antes se calculaba con Tiquetes.Count + 1, lo que repite códigos si
    // se borra o anula un tiquete, o si hay dos contadores a la vez. Aquí hay UN solo
    // contador para todo el programa, y dos ingresos simultáneos nunca reciben el mismo número.
    //  - Lazy<T> garantiza que la instancia se cree una sola vez, aunque varios hilos la pidan.
    //  - Interlocked.Increment hace el incremento de forma atómica.
    //  - El constructor es privado y la clase es sealed: nadie puede crear otra instancia.
    public sealed class GeneradorConsecutivo : IGeneradorCodigos
    {
        private static readonly Lazy<GeneradorConsecutivo> _instancia =
            new Lazy<GeneradorConsecutivo>(() => new GeneradorConsecutivo());

        private long _ultimo;

        private GeneradorConsecutivo() { }

        public static GeneradorConsecutivo Instancia => _instancia.Value;

        public string SiguienteCodigoTiquete()
        {
            long numero = System.Threading.Interlocked.Increment(ref _ultimo);
            return "T-" + numero.ToString("D5");
        }

        // Para cuando haya persistencia: al arrancar se continúa desde el último número guardado.
        // Solo avanza el contador; nunca lo devuelve atrás.
        public void ContinuarDesde(long ultimoUsado)
        {
            if (ultimoUsado < 0)
                throw new ArgumentOutOfRangeException(nameof(ultimoUsado), "El consecutivo no puede ser negativo.");

            long actual;
            do
            {
                actual = System.Threading.Interlocked.Read(ref _ultimo);
                if (ultimoUsado <= actual)
                    return;
            }
            while (System.Threading.Interlocked.CompareExchange(ref _ultimo, ultimoUsado, actual) != actual);
        }
    }
}
