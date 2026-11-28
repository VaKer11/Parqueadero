using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Excepciones;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Servicios
{
    // Capa de negocio hacia afuera: coordina el motor de reglas (Parqueadero) con los repositorios.
    //  - Al arrancar carga todo lo guardado y reconstruye los objetos del dominio.
    //  - En cada operación ejecuta las reglas en el dominio y después guarda lo que cambió.
    //  - Si falla el guardado, vuelve a cargar desde la base para que memoria y datos coincidan.
    // Solo usa interfaces de repositorio: no depende de SQLite.
    public class ParqueaderoServicio : IParqueaderoServicio
    {
        private readonly IRepositorioZonas _zonas;
        private readonly IRepositorioUsuarios _usuarios;
        private readonly IRepositorioVehiculos _vehiculos;
        private readonly IRepositorioSuscripciones _suscripciones;
        private readonly IRepositorioTiquetes _tiquetes;
        private readonly IRepositorioRestricciones _restricciones;
        private readonly IRepositorioSalidasSinRegistro _salidasSinRegistro;
        private readonly IRepositorioRechazos _rechazos;
        private readonly IRepositorioCierresCaja _cierres;
        private readonly IRepositorioAuditoria _auditoria;

        private readonly object _candado = new object();
        private Parqueadero _motor;

        public ParqueaderoServicio(IRepositorioZonas zonas, IRepositorioUsuarios usuarios,
            IRepositorioVehiculos vehiculos, IRepositorioSuscripciones suscripciones,
            IRepositorioTiquetes tiquetes, IRepositorioRestricciones restricciones,
            IRepositorioSalidasSinRegistro salidasSinRegistro, IRepositorioRechazos rechazos,
            IRepositorioCierresCaja cierres, IRepositorioAuditoria auditoria)
        {
            _zonas = zonas;
            _usuarios = usuarios;
            _vehiculos = vehiculos;
            _suscripciones = suscripciones;
            _tiquetes = tiquetes;
            _restricciones = restricciones;
            _salidasSinRegistro = salidasSinRegistro;
            _rechazos = rechazos;
            _cierres = cierres;
            _auditoria = auditoria;
            _motor = Cargar();
        }

        // ---------- Carga inicial ----------

        private Parqueadero Cargar()
        {
            Parqueadero motor = new Parqueadero();

            foreach (Zona zona in _zonas.ObtenerTodas())
                motor.RegistrarZona(zona);

            foreach (Usuario usuario in _usuarios.ObtenerTodos())
                motor.RegistrarUsuario(usuario);

            Dictionary<string, Usuario> usuariosPorDocumento = motor.Usuarios.ToDictionary(u => u.Documento);
            foreach (Vehiculo vehiculo in _vehiculos.ObtenerTodos(usuariosPorDocumento))
                motor.RegistrarVehiculo(vehiculo);

            Dictionary<string, Zona> zonasPorNombre =
                motor.Zonas.ToDictionary(z => z.Nombre, StringComparer.OrdinalIgnoreCase);

            // El constructor de Suscripcion la enlaza con su titular y su zona.
            _suscripciones.ObtenerTodas(usuariosPorDocumento, zonasPorNombre);

            Dictionary<string, Vehiculo> vehiculosPorPlaca = motor.Vehiculos.ToDictionary(v => v.Placa);
            foreach (Tiquete tiquete in _tiquetes.ObtenerTodos(vehiculosPorPlaca, zonasPorNombre))
                motor.Tiquetes.Add(tiquete);

            motor.Restricciones.AddRange(_restricciones.ObtenerTodas());
            motor.SalidasSinRegistro.AddRange(_salidasSinRegistro.ObtenerTodas());
            motor.Rechazos.AddRange(_rechazos.ObtenerTodos());
            motor.CierresCaja.AddRange(_cierres.ObtenerTodos());

            GeneradorConsecutivo.Instancia.ContinuarDesde(_tiquetes.UltimoConsecutivo());
            return motor;
        }

        public void CargarDatosDePruebaSiVacio()
        {
            EjecutarSinResultado(() =>
            {
                if (_motor.Zonas.Count > 0)
                    return;

                _motor.CargarDatosDePrueba();

                foreach (Zona zona in _motor.Zonas) _zonas.Guardar(zona);
                foreach (Usuario usuario in _motor.Usuarios) _usuarios.Guardar(usuario);
                foreach (Vehiculo vehiculo in _motor.Vehiculos) _vehiculos.Guardar(vehiculo);
                foreach (Usuario usuario in _motor.Usuarios)
                {
                    if (usuario.Suscripcion != null)
                        _suscripciones.Guardar(usuario.Suscripcion);
                }
            });
        }

        // ---------- Consultas ----------

        public IReadOnlyList<Zona> ListarZonas()
            => Ejecutar<IReadOnlyList<Zona>>(() => _motor.Zonas.ToList());

        public IReadOnlyList<Usuario> ListarUsuarios()
            => Ejecutar<IReadOnlyList<Usuario>>(() => _motor.Usuarios.ToList());

        public IReadOnlyList<Vehiculo> ListarVehiculos()
            => Ejecutar<IReadOnlyList<Vehiculo>>(() => _motor.Vehiculos.ToList());

        public IReadOnlyList<Suscripcion> ListarSuscripciones()
            => Ejecutar<IReadOnlyList<Suscripcion>>(() => _motor.Usuarios
                .Where(u => u.Suscripcion != null)
                .Select(u => u.Suscripcion!)
                .ToList());

        public IReadOnlyList<Tiquete> ListarTiquetes(bool soloAdentro)
            => Ejecutar<IReadOnlyList<Tiquete>>(() => soloAdentro
                ? _motor.TiquetesAdentro().ToList()
                : _motor.Tiquetes.ToList());

        public IReadOnlyList<Restriccion> ListarRestricciones()
            => Ejecutar<IReadOnlyList<Restriccion>>(() => _motor.Restricciones
                .OrderByDescending(r => r.FechaRegistro).ToList());

        public IReadOnlyList<RegistroAuditoria> ListarAuditoria(int maximo)
            => Ejecutar<IReadOnlyList<RegistroAuditoria>>(
                () => _auditoria.ObtenerUltimos(Math.Clamp(maximo, 1, 500)));

        // Las tarifas salen de los propios vehículos (polimorfismo): no hay valores repetidos.
        public IReadOnlyList<TarifaVehiculo> ListarTarifas()
        {
            Usuario ocasional = new UsuarioOcasional("0", "tarifas", "");
            Usuario residente = new UsuarioResidente("0", "tarifas", "");
            List<TarifaVehiculo> tarifas = new List<TarifaVehiculo>();

            foreach (TipoVehiculo tipo in Enum.GetValues<TipoVehiculo>())
            {
                Vehiculo modelo = Vehiculo.Crear(tipo, "TARIFA", ocasional);
                tarifas.Add(new TarifaVehiculo(tipo, modelo.NombreTipo, modelo.TarifaBase(),
                    modelo.TopeDiario(), ocasional.TarifaMensual(modelo), residente.TarifaMensual(modelo),
                    modelo.EspacioQueOcupa()));
            }

            return tarifas;
        }

        // El cliente consulta su información, el estado de su suscripción y su historial de ingresos.
        public ConsultaUsuario ConsultarUsuario(string documento)
        {
            return Ejecutar(() =>
            {
                Usuario usuario = BuscarUsuario(documento);
                List<Tiquete> historial = _motor.Tiquetes
                    .Where(t => t.Vehiculo.Propietario == usuario)
                    .OrderByDescending(t => t.HoraIngreso)
                    .Take(50)
                    .ToList();
                return new ConsultaUsuario(usuario, historial);
            });
        }

        // ---------- Usuarios y vehículos ----------

        public Usuario RegistrarUsuario(string documento, string nombre, string telefono, TipoUsuario tipo)
        {
            return Ejecutar(() =>
            {
                Usuario usuario = Usuario.Crear(documento, nombre, telefono, tipo);
                _motor.RegistrarUsuario(usuario);
                _usuarios.Guardar(usuario);
                return usuario;
            });
        }

        public Vehiculo RegistrarVehiculo(string placa, TipoVehiculo tipo, string documentoPropietario)
        {
            return Ejecutar(() =>
            {
                Usuario propietario = BuscarUsuario(documentoPropietario);
                Vehiculo vehiculo = Vehiculo.Crear(tipo, placa, propietario);
                _motor.RegistrarVehiculo(vehiculo);
                _vehiculos.Guardar(vehiculo);
                return vehiculo;
            });
        }

        // ---------- Suscripciones ----------

        public Suscripcion RegistrarSuscripcion(string documentoTitular, string nombreZona, DateTime fechaInicio)
        {
            return Ejecutar(() =>
            {
                Usuario titular = BuscarUsuario(documentoTitular);
                Zona zona = BuscarZona(nombreZona);

                // La fecha de fin va de fecha a fecha (contrata el 15, paga hasta el 14 del mes siguiente).
                Suscripcion suscripcion = new Suscripcion(titular, fechaInicio,
                    Suscripcion.CalcularFechaFin(fechaInicio), zona, true);

                _suscripciones.Guardar(suscripcion);
                return suscripcion;
            });
        }

        public Suscripcion SuspenderSuscripcion(string documentoTitular)
            => Modificar(documentoTitular, s => s.Suspender());

        public Suscripcion ReactivarSuscripcion(string documentoTitular)
            => Modificar(documentoTitular, s => s.Reactivar());

        public Suscripcion CancelarSuscripcion(string documentoTitular)
            => Modificar(documentoTitular, s => s.Cancelar());

        private Suscripcion Modificar(string documentoTitular, Action<Suscripcion> cambio)
        {
            return Ejecutar(() =>
            {
                Usuario titular = BuscarUsuario(documentoTitular);
                Suscripcion suscripcion = titular.Suscripcion
                    ?? throw new NoEncontradoException("El usuario no tiene suscripción.");

                cambio(suscripcion);
                _suscripciones.Guardar(suscripcion);
                return suscripcion;
            });
        }

        // ---------- Ingreso y salida ----------

        public Tiquete RegistrarIngreso(string placa, string nombreZona, string operario)
        {
            return Ejecutar(() => IngresarYGuardar(placa, nombreZona, operario, null));
        }

        // Carga manual autorizada por el administrador después de una falla del sistema:
        // el ingreso queda con su hora real y se deja constancia en la auditoría.
        public Tiquete RegistrarIngresoManual(string placa, string nombreZona, string operario,
            DateTime horaIngreso, string autorizadoPor)
        {
            return Ejecutar(() =>
            {
                if (horaIngreso > DateTime.Now.AddMinutes(5))
                    throw new ArgumentException("La hora de ingreso no puede ser futura.");

                Tiquete tiquete = IngresarYGuardar(placa, nombreZona, operario, horaIngreso);
                Auditar(autorizadoPor, "CargaManual",
                    $"Ingreso manual del tiquete {tiquete.CodigoId} (placa {tiquete.Vehiculo.Placa}) con hora real {horaIngreso:yyyy-MM-dd HH:mm}.");
                return tiquete;
            });
        }

        private Tiquete IngresarYGuardar(string placa, string nombreZona, string operario, DateTime? hora)
        {
            int rechazosAntes = _motor.Rechazos.Count;

            try
            {
                Tiquete tiquete = _motor.RegistrarIngreso(placa, nombreZona, operario, hora);
                _tiquetes.Guardar(tiquete);
                return tiquete;
            }
            catch (SinCupoException)
            {
                // El rechazo por falta de cupo se guarda aunque el ingreso no se complete.
                foreach (RechazoCupo rechazo in _motor.Rechazos.Skip(rechazosAntes).ToList())
                    _rechazos.Guardar(rechazo);
                throw;
            }
        }

        public ResultadoSalida RegistrarSalida(string placa, string cajero, string documentoRetira,
            string formaPago, bool tiquetePerdido)
        {
            return Ejecutar(() =>
            {
                string placaBuscada = placa?.Trim() ?? "";
                Tiquete? adentro = _motor.TiquetesAdentro().LastOrDefault(
                    t => t.Vehiculo.Placa.Equals(placaBuscada, StringComparison.OrdinalIgnoreCase));
                int salidasAntes = _motor.SalidasSinRegistro.Count;

                decimal valor = tiquetePerdido
                    ? _motor.RegistrarSalidaSinTiquete(placa!, cajero, documentoRetira, formaPago)
                    : _motor.RegistrarSalida(placa!, cajero, documentoRetira, formaPago);

                if (adentro != null)
                    _tiquetes.Guardar(adentro);

                foreach (SalidaSinRegistro salida in _motor.SalidasSinRegistro.Skip(salidasAntes).ToList())
                {
                    _salidasSinRegistro.Guardar(salida);
                    Auditar(cajero, "SalidaSinRegistro",
                        $"Tiquete perdido sin registro de ingreso: placa {salida.Placa}, valor {salida.Valor:N0}, retira documento {salida.DocumentoRetira}.");
                }

                if (tiquetePerdido && adentro != null)
                    Auditar(cajero, "TiquetePerdido",
                        $"Se aplicó el procedimiento de tiquete perdido al tiquete {adentro.CodigoId} (placa {adentro.Vehiculo.Placa}), retira documento {documentoRetira}.");

                return new ResultadoSalida(valor, adentro, adentro == null);
            });
        }

        public RegistroAuditoria RegistrarNovedad(string actor, string placa, string detalle)
        {
            return Ejecutar(() =>
            {
                if (string.IsNullOrWhiteSpace(detalle))
                    throw new ArgumentException("Describa la novedad.");

                // Si el vehículo está adentro, la novedad queda vinculada a su tiquete.
                string placaTexto = placa?.Trim().ToUpper() ?? "";
                Tiquete? tiquete = string.IsNullOrEmpty(placaTexto)
                    ? null
                    : _motor.TiquetesAdentro().LastOrDefault(t => t.Vehiculo.Placa == placaTexto);

                string vinculo = tiquete != null ? $" [tiquete {tiquete.CodigoId}]" : "";
                string placaDetalle = string.IsNullOrEmpty(placaTexto) ? "" : $" (placa {placaTexto})";
                return Auditar(actor, "Novedad", detalle.Trim() + placaDetalle + vinculo);
            });
        }

        public CierreCaja CerrarCaja(string cajero, DateTime fecha, Turno turno, decimal valorDeclarado)
        {
            return Ejecutar(() =>
            {
                CierreCaja cierre = _motor.CerrarCaja(cajero, fecha, turno, valorDeclarado);
                _cierres.Guardar(cierre);
                Auditar(cierre.Cajero, "CierreCaja",
                    $"Cierre de caja {cierre.Fecha:yyyy-MM-dd} turno {cierre.Turno}: esperado {cierre.ValorEsperado:N0}, declarado {cierre.ValorDeclarado:N0}, diferencia {cierre.Diferencia:N0}.");
                return cierre;
            });
        }

        // ---------- Administración ----------

        public Tiquete AnularTiquete(string codigo, string motivo, string actor)
        {
            return Ejecutar(() =>
            {
                Tiquete tiquete = _motor.AnularTiquete(codigo, motivo);
                _tiquetes.Guardar(tiquete);
                Auditar(actor, "Anulacion",
                    $"Tiquete {tiquete.CodigoId} (placa {tiquete.Vehiculo.Placa}) anulado. Motivo: {tiquete.MotivoAnulacion}.");
                return tiquete;
            });
        }

        public IReadOnlyList<Tiquete> RevisarAbandonados(string actor)
        {
            return Ejecutar<IReadOnlyList<Tiquete>>(() =>
            {
                List<Tiquete> marcados = _motor.RevisarAbandonados(DateTime.Now);

                foreach (Tiquete tiquete in marcados)
                {
                    _tiquetes.Guardar(tiquete);
                    Auditar(actor, "Abandono",
                        $"Tiquete {tiquete.CodigoId} (placa {tiquete.Vehiculo.Placa}) lleva más de {Tiquete.HorasParaAbandono} horas adentro: "
                        + "se marca como abandonado, queda registrado en la auditoría y se sigue cobrando la tarifa diaria hasta que lo retiren.");
                }

                return marcados;
            });
        }

        public Restriccion RegistrarRestriccion(string placa, string motivo, string actor)
        {
            return Ejecutar(() =>
            {
                Restriccion restriccion = _motor.RegistrarRestriccion(placa, motivo);
                _restricciones.Guardar(restriccion);
                Auditar(actor, "Restriccion", $"Placa {restriccion.Placa} agregada a la lista de restricción. Motivo: {restriccion.Motivo}.");
                return restriccion;
            });
        }

        public IReadOnlyList<Restriccion> ResolverRestricciones(string placa, string actor)
        {
            return Ejecutar<IReadOnlyList<Restriccion>>(() =>
            {
                List<Restriccion> resueltas = _motor.ResolverRestricciones(placa);

                foreach (Restriccion restriccion in resueltas)
                    _restricciones.Guardar(restriccion);

                Auditar(actor, "RestriccionResuelta", $"Se resolvió la restricción de la placa {resueltas[0].Placa}.");
                return resueltas;
            });
        }

        // ---------- Reportes ----------

        public IReadOnlyList<FilaOcupacion> ReporteOcupacionPromedio(DateTime desde, DateTime hasta)
        {
            ValidarRango(desde, hasta, 31);
            return Ejecutar<IReadOnlyList<FilaOcupacion>>(() => GeneradorReportes.OcupacionPromedio(
                _motor, desde.Date, hasta.Date.AddDays(1), DateTime.Now));
        }

        public ResumenIngresosDiarios ReporteIngresosDiarios(DateTime dia)
            => Ejecutar(() => GeneradorReportes.IngresosDiarios(_motor, dia));

        public IReadOnlyList<Suscripcion> ReporteSuscripcionesPorVencer(int dias)
        {
            if (dias < 1 || dias > 365)
                throw new ArgumentException("Los días deben estar entre 1 y 365.");

            return Ejecutar<IReadOnlyList<Suscripcion>>(
                () => GeneradorReportes.SuscripcionesPorVencer(_motor, DateTime.Today, dias));
        }

        public ResumenSinTiquete ReporteSinTiquete(int anio, int mes)
        {
            if (mes < 1 || mes > 12 || anio < 2000 || anio > 2100)
                throw new ArgumentException("El año o el mes no son válidos.");

            return Ejecutar(() => GeneradorReportes.SinTiquete(_motor, anio, mes));
        }

        public IReadOnlyList<Tiquete> ReportePermanencia(int horas)
        {
            if (horas < 1 || horas > 720)
                throw new ArgumentException("Las horas deben estar entre 1 y 720.");

            return Ejecutar<IReadOnlyList<Tiquete>>(
                () => GeneradorReportes.PermanenciaMayorA(_motor, DateTime.Now, horas));
        }

        public IReadOnlyList<CierreCaja> ReporteDiferenciasDeCaja(DateTime desde, DateTime hasta)
        {
            ValidarRango(desde, hasta, 366);
            return Ejecutar<IReadOnlyList<CierreCaja>>(
                () => GeneradorReportes.DiferenciasDeCaja(_motor, desde, hasta));
        }

        public ResumenRechazos ReporteRechazos(DateTime desde, DateTime hasta)
        {
            ValidarRango(desde, hasta, 366);
            return Ejecutar(() => GeneradorReportes.Rechazos(_motor, desde, hasta));
        }

        private static void ValidarRango(DateTime desde, DateTime hasta, int maximoDias)
        {
            if (desde.Date > hasta.Date)
                throw new ArgumentException("La fecha inicial no puede ser posterior a la final.");
            if ((hasta.Date - desde.Date).TotalDays > maximoDias)
                throw new ArgumentException($"El rango no puede superar {maximoDias} días.");
        }

        // ---------- Apoyo ----------

        private Usuario BuscarUsuario(string documento)
        {
            return _motor.Usuarios.FirstOrDefault(u => u.Documento == documento?.Trim())
                ?? throw new NoEncontradoException("No existe un usuario con ese documento.");
        }

        private Zona BuscarZona(string nombreZona)
        {
            return _motor.Zonas.FirstOrDefault(
                    z => z.Nombre.Equals(nombreZona?.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw new NoEncontradoException("No existe esa zona.");
        }

        private RegistroAuditoria Auditar(string actor, string accion, string detalle)
        {
            RegistroAuditoria registro = new RegistroAuditoria(actor, accion, detalle);
            _auditoria.Guardar(registro);
            return registro;
        }

        private T Ejecutar<T>(Func<T> operacion)
        {
            lock (_candado)
            {
                try
                {
                    return operacion();
                }
                catch (PersistenciaException)
                {
                    // Memoria y base de datos pueden haber quedado distintas: se recarga lo guardado.
                    _motor = Cargar();
                    throw;
                }
            }
        }

        private void EjecutarSinResultado(Action operacion)
        {
            Ejecutar<object?>(() =>
            {
                operacion();
                return null;
            });
        }
    }
}
