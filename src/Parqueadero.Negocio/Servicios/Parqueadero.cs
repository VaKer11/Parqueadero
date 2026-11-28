using ParqueaderoZonasSuscripciones.Excepciones;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Servicios
{
    public class Parqueadero
    {
        public List<Usuario> Usuarios { get; private set; }
        public List<Zona> Zonas { get; private set; }
        public List<Vehiculo> Vehiculos { get; private set; }
        public List<Tiquete> Tiquetes { get; private set; }
        public List<Restriccion> Restricciones { get; private set; }
        public List<SalidaSinRegistro> SalidasSinRegistro { get; private set; }
        public List<RechazoCupo> Rechazos { get; private set; }
        public List<CierreCaja> CierresCaja { get; private set; }

        private readonly IGeneradorCodigos _generadorCodigos;

        // Si no se entrega un generador, se usa el Singleton del consecutivo.
        public Parqueadero(IGeneradorCodigos? generadorCodigos = null)
        {
            _generadorCodigos = generadorCodigos ?? GeneradorConsecutivo.Instancia;
            Usuarios = new List<Usuario>();
            Zonas = new List<Zona>();
            Vehiculos = new List<Vehiculo>();
            Tiquetes = new List<Tiquete>();
            Restricciones = new List<Restriccion>();
            SalidasSinRegistro = new List<SalidaSinRegistro>();
            Rechazos = new List<RechazoCupo>();
            CierresCaja = new List<CierreCaja>();
        }

        public void RegistrarUsuario(Usuario usuario)
        {
            if (usuario == null)
                throw new ArgumentNullException(nameof(usuario));

            if (Usuarios.Any(u => u.Documento == usuario.Documento))
                throw new RegistroDuplicadoException("Ya existe un usuario con ese documento.");

            Usuarios.Add(usuario);
        }

        public void RegistrarZona(Zona zona)
        {
            if (zona == null)
                throw new ArgumentNullException(nameof(zona));

            if (Zonas.Any(z => z.Nombre.Equals(zona.Nombre, StringComparison.OrdinalIgnoreCase)))
                throw new RegistroDuplicadoException("Ya existe una zona con ese nombre.");

            Zonas.Add(zona);
        }

        public void RegistrarVehiculo(Vehiculo vehiculo)
        {
            if (vehiculo == null)
                throw new ArgumentNullException(nameof(vehiculo));

            if (Vehiculos.Any(v => v.Placa == vehiculo.Placa))
                throw new RegistroDuplicadoException("Ya existe un vehículo con esa placa.");

            // Primero el propietario valida su límite de vehículos; si falla, no se registra nada.
            vehiculo.Propietario.AgregarVehiculo(vehiculo);
            Vehiculos.Add(vehiculo);
        }

        public Tiquete RegistrarIngreso(string placa, string nombreZona, string operario,
            DateTime? hora = null)
        {
            DateTime momento = hora ?? DateTime.Now;

            Vehiculo? vehiculo = Vehiculos.FirstOrDefault(
                v => v.Placa.Equals(placa?.Trim(), StringComparison.OrdinalIgnoreCase));

            if (vehiculo == null)
                throw new NoEncontradoException("No existe un vehículo registrado con esa placa.");

            if (Tiquetes.Any(t => t.Vehiculo.Placa == vehiculo.Placa && t.EstaAdentro))
                throw new VehiculoYaDentroException("El vehículo ya tiene un tiquete abierto.");

            if (Restricciones.Any(r => !r.Resuelta && r.Placa == vehiculo.Placa))
                throw new PlacaRestringidaException(
                    "La placa está en la lista de restricción por antecedente sin resolver: requiere autorización del administrador.");

            Usuario propietario = vehiculo.Propietario;

            if (propietario.Suscripcion != null
                && propietario.Suscripcion.EstadoEn(momento) == EstadoSuscripcion.Suspendida)
                throw new SuscripcionSuspendidaException("La suscripción está suspendida: el vehículo no puede ingresar.");

            // Un residente puede registrar dos vehículos, pero solo uno adentro a la vez.
            if (propietario.SoloUnVehiculoAdentro
                && Tiquetes.Any(t => t.EstaAdentro && t.Vehiculo.Propietario == propietario))
                throw new VehiculoYaDentroException("Solo uno de los vehículos del residente puede estar adentro a la vez.");

            Zona? zona = Zonas.FirstOrDefault(
                z => z.Nombre.Equals(nombreZona?.Trim(), StringComparison.OrdinalIgnoreCase));

            if (zona == null)
                throw new NoEncontradoException("No existe esa zona.");

            if (!vehiculo.PuedeUsar(zona))
                throw new ZonaNoPermitidaException($"Un vehículo tipo {vehiculo.NombreTipo} no puede usar la zona {zona.Nombre}.");

            if (!zona.TieneEspacioPara(vehiculo, momento))
            {
                // Se guarda el rechazo para el reporte de ampliación del parqueadero.
                Rechazos.Add(new RechazoCupo(vehiculo.Placa, vehiculo.Tipo, zona.Nombre, momento));
                throw new SinCupoException($"La zona {zona.Nombre} no tiene espacio disponible para este vehículo.");
            }

            string codigo = _generadorCodigos.SiguienteCodigoTiquete();
            Tiquete tiquete = new Tiquete(codigo, momento, vehiculo, zona, operario);
            Tiquetes.Add(tiquete);

            return tiquete;
        }

        public decimal RegistrarSalida(string placa, string cajero, string documentoRetira,
            string formaPago, DateTime? hora = null)
        {
            Tiquete? tiquete = BuscarTiqueteAbierto(placa);

            if (tiquete == null)
                throw new NoEncontradoException("No se encontró un tiquete abierto para esa placa.");

            tiquete.FormaPago = formaPago;
            return tiquete.Cerrar(hora ?? DateTime.Now, cajero, documentoRetira);
        }

        // Tiquete perdido:
        //  - si la placa tiene un ingreso abierto: tiempo real + multa;
        //  - si no hay registro de ingreso: tarifa máxima diaria del tipo de vehículo + multa.
        // En ambos casos es obligatorio el documento de quien retira.
        // Si no hay registro de ingreso, la salida queda guardada en SalidasSinRegistro (auditoría).
        public decimal RegistrarSalidaSinTiquete(string placa, string cajero, string documentoRetira,
            string formaPago, DateTime? hora = null)
        {
            if (string.IsNullOrWhiteSpace(documentoRetira))
                throw new ArgumentException("El procedimiento de tiquete perdido exige el documento de quien retira el vehículo.");

            Tiquete? abierto = BuscarTiqueteAbierto(placa);

            if (abierto != null)
            {
                abierto.FormaPago = formaPago;
                return abierto.CerrarSinTiquete(cajero, documentoRetira, hora);
            }

            Vehiculo? vehiculo = Vehiculos.FirstOrDefault(
                v => v.Placa.Equals(placa?.Trim(), StringComparison.OrdinalIgnoreCase));

            if (vehiculo == null)
                throw new NoEncontradoException("No hay registro de esa placa: no se puede determinar el tipo de vehículo.");

            decimal valor = vehiculo.TopeDiario() + Tiquete.MultaTiquetePerdido;
            SalidasSinRegistro.Add(new SalidaSinRegistro(vehiculo.Placa, vehiculo.Tipo, valor,
                cajero, documentoRetira, formaPago, hora ?? DateTime.Now));
            return valor;
        }

        private Tiquete? BuscarTiqueteAbierto(string placa)
        {
            return Tiquetes.LastOrDefault(t =>
                t.Vehiculo.Placa.Equals(placa?.Trim(), StringComparison.OrdinalIgnoreCase)
                && t.EstaAdentro);
        }

        public IEnumerable<Tiquete> TiquetesAbiertos()
        {
            return Tiquetes.Where(t => t.Estado == EstadoTiquete.Abierto);
        }

        // Vehículos que siguen adentro: tiquetes abiertos y abandonados.
        public IEnumerable<Tiquete> TiquetesAdentro()
        {
            return Tiquetes.Where(t => t.EstaAdentro);
        }

        // Marca como abandonados los tiquetes con más de 72 horas adentro.
        // Siguen ocupando espacio y acumulando la tarifa diaria hasta que retiren el vehículo.
        public List<Tiquete> RevisarAbandonados(DateTime ahora)
        {
            List<Tiquete> marcados = Tiquetes.Where(t => t.DebeMarcarseAbandonado(ahora)).ToList();
            foreach (Tiquete tiquete in marcados)
                tiquete.MarcarAbandonado();
            return marcados;
        }

        public Tiquete AnularTiquete(string codigo, string motivo)
        {
            Tiquete tiquete = Tiquetes.FirstOrDefault(
                    t => t.CodigoId.Equals(codigo?.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw new NoEncontradoException("No existe un tiquete con ese código.");

            tiquete.Anular(motivo);
            return tiquete;
        }

        public Restriccion RegistrarRestriccion(string placa, string motivo)
        {
            Restriccion restriccion = new Restriccion(placa, motivo);

            if (Restricciones.Any(r => !r.Resuelta && r.Placa == restriccion.Placa))
                throw new RegistroDuplicadoException("Esa placa ya tiene una restricción sin resolver.");

            Restricciones.Add(restriccion);
            return restriccion;
        }

        public List<Restriccion> ResolverRestricciones(string placa)
        {
            string buscada = placa?.Trim().ToUpper() ?? "";
            List<Restriccion> pendientes = Restricciones.Where(r => !r.Resuelta && r.Placa == buscada).ToList();

            if (pendientes.Count == 0)
                throw new NoEncontradoException("Esa placa no tiene restricciones sin resolver.");

            foreach (Restriccion restriccion in pendientes)
                restriccion.Resolver();
            return pendientes;
        }

        // Cierre de caja del turno: el sistema calcula cuánto efectivo debería tener el cajero
        // y lo compara con lo que él declara.
        public CierreCaja CerrarCaja(string cajero, DateTime fecha, Turno turno, decimal valorDeclarado,
            DateTime? ahora = null)
        {
            if (string.IsNullOrWhiteSpace(cajero))
                throw new ArgumentException("El cajero es obligatorio.");
            if (valorDeclarado < 0)
                throw new ArgumentException("El valor declarado no puede ser negativo.");

            string nombre = cajero.Trim();

            if (CierresCaja.Any(c => c.Cajero.Equals(nombre, StringComparison.OrdinalIgnoreCase)
                && c.Fecha == fecha.Date && c.Turno == turno))
                throw new RegistroDuplicadoException("Ya se cerró la caja de ese cajero en ese turno.");

            (DateTime inicio, DateTime fin) = CierreCaja.Ventana(turno, fecha);

            decimal esperadoTiquetes = Tiquetes
                .Where(t => (t.Estado == EstadoTiquete.Cerrado || t.Estado == EstadoTiquete.CerradoSinTiquete)
                    && t.HoraSalida.HasValue && t.HoraSalida.Value >= inicio && t.HoraSalida.Value < fin
                    && t.CajeroSalida.Equals(nombre, StringComparison.OrdinalIgnoreCase)
                    && t.FormaPago.Equals("Efectivo", StringComparison.OrdinalIgnoreCase))
                .Sum(t => t.ValorCalculado);

            decimal esperadoSinRegistro = SalidasSinRegistro
                .Where(s => s.Fecha >= inicio && s.Fecha < fin
                    && s.Cajero.Equals(nombre, StringComparison.OrdinalIgnoreCase)
                    && s.FormaPago.Equals("Efectivo", StringComparison.OrdinalIgnoreCase))
                .Sum(s => s.Valor);

            CierreCaja cierre = new CierreCaja(nombre, fecha, turno, esperadoTiquetes + esperadoSinRegistro,
                valorDeclarado, ahora ?? DateTime.Now);
            CierresCaja.Add(cierre);
            return cierre;
        }

        public void CargarDatosDePrueba()
        {
            // 340 puestos: 80 de motos y 260 repartidos en tres niveles.
            Zona nivel1 = new Zona("Nivel 1", 1, 70m, false);
            Zona nivel2 = new Zona("Nivel 2", 2, 110m, false);
            Zona nivel3 = new Zona("Nivel 3", 3, 80m, true);   // restricción de altura
            Zona zonaMotos = new Zona("Zona motos", 1, 80m, false, esZonaMotos: true);
            RegistrarZona(nivel1);
            RegistrarZona(nivel2);
            RegistrarZona(nivel3);
            RegistrarZona(zonaMotos);

            // Ocasional con tres vehículos.
            Usuario ocasional = Usuario.Crear("123456789", "Usuario ocasional",
                "3001234567", TipoUsuario.Ocasional);
            RegistrarUsuario(ocasional);
            RegistrarVehiculo(new Moto("ABC12D", ocasional));
            RegistrarVehiculo(new Automovil("XYZ123", ocasional));
            RegistrarVehiculo(new Camioneta("CAM123", ocasional));

            // Mensualista: un vehículo, cupo reservado de 6 a. m. a 10 p. m. en el nivel 2.
            DateTime inicio = DateTime.Today.AddDays(-10);
            Usuario mensualista = Usuario.Crear("900111", "Mensualista de prueba",
                "3007654321", TipoUsuario.Mensualista);
            RegistrarUsuario(mensualista);
            RegistrarVehiculo(new Automovil("MEN001", mensualista));
            new Suscripcion(mensualista, inicio, Suscripcion.CalcularFechaFin(inicio), nivel2, true);

            // Residente: hasta dos vehículos (solo uno adentro), cupo 24 horas en el nivel 1.
            Usuario residente = Usuario.Crear("900222", "Residente de prueba",
                "3009998877", TipoUsuario.Residente);
            RegistrarUsuario(residente);
            RegistrarVehiculo(new Automovil("RES001", residente));
            RegistrarVehiculo(new Camioneta("RES002", residente));
            new Suscripcion(residente, inicio, Suscripcion.CalcularFechaFin(inicio), nivel1, true);
        }
    }
}
