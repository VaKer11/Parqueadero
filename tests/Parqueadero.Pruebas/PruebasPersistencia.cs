using Microsoft.Data.Sqlite;
using ParqueaderoZonasSuscripciones.Datos;
using ParqueaderoZonasSuscripciones.Datos.Repositorios;
using ParqueaderoZonasSuscripciones.Excepciones;
using ParqueaderoZonasSuscripciones.Modelos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Pruebas
{
    // Pruebas con una base SQLite real (archivo temporal): comprueban que lo que se guarda
    // se recupera al "reiniciar" el servicio, es decir, creando uno nuevo sobre la misma base.
    public static class PruebasPersistencia
    {
        private static int _correctas;
        private static int _fallidas;

        public static int Fallidas => _fallidas;

        public static void Ejecutar()
        {
            _correctas = 0;
            _fallidas = 0;

            string ruta = Path.Combine(Path.GetTempPath(),
                "parqueadero_pruebas_" + Guid.NewGuid().ToString("N") + ".db");

            try
            {
                PruebasDeDatosGuardados(ruta);
                PruebasDeFuncionesAdicionales(ruta);
                PruebasDeSesion(ruta);
                PruebasDeErrores();
            }
            finally
            {
                SqliteConnection.ClearAllPools();
                if (File.Exists(ruta))
                    File.Delete(ruta);
            }

            Console.WriteLine();
            Console.WriteLine($"Resultado (persistencia): {_correctas} correctas, {_fallidas} fallidas.");
        }

        // ---------- Ayudas ----------

        private static void Verificar(string nombre, bool condicion, string detalle = "")
        {
            if (condicion) _correctas++; else _fallidas++;
            Console.WriteLine($"{(condicion ? "OK    " : "FALLA ")}{nombre}{(condicion ? "" : detalle)}");
        }

        private static void VerificarLanza<T>(string nombre, Action accion) where T : Exception
        {
            try
            {
                accion();
                Verificar(nombre, false, $" (no lanzó {typeof(T).Name})");
            }
            catch (T)
            {
                Verificar(nombre, true);
            }
            catch (Exception ex)
            {
                Verificar(nombre, false, $" (lanzó {ex.GetType().Name}: {ex.Message})");
            }
        }

        // Crea un servicio nuevo sobre la misma base: equivale a reiniciar la aplicación.
        private static ParqueaderoServicio NuevoServicio(ConexionSqlite conexion)
        {
            return new ParqueaderoServicio(
                new RepositorioZonas(conexion),
                new RepositorioUsuarios(conexion),
                new RepositorioVehiculos(conexion),
                new RepositorioSuscripciones(conexion),
                new RepositorioTiquetes(conexion),
                new RepositorioRestricciones(conexion),
                new RepositorioSalidasSinRegistro(conexion),
                new RepositorioRechazos(conexion),
                new RepositorioCierresCaja(conexion),
                new RepositorioAuditoria(conexion));
        }

        // ---------- Pruebas ----------

        private static void PruebasDeDatosGuardados(string ruta)
        {
            Console.WriteLine("== Persistencia en SQLite ==");

            ConexionSqlite conexion = new ConexionSqlite(ruta);
            conexion.CrearEsquema();

            ParqueaderoServicio servicio1 = NuevoServicio(conexion);
            Verificar("Base vacía: no hay zonas", servicio1.ListarZonas().Count == 0);

            servicio1.CargarDatosDePruebaSiVacio();
            Verificar("Datos de prueba cargados: 4 zonas", servicio1.ListarZonas().Count == 4);

            ParqueaderoServicio servicio2 = NuevoServicio(conexion);
            Verificar("Tras reiniciar, siguen las 4 zonas", servicio2.ListarZonas().Count == 4);
            Verificar("Tras reiniciar, siguen los 3 usuarios", servicio2.ListarUsuarios().Count == 3);
            Verificar("Tras reiniciar, siguen los 6 vehículos", servicio2.ListarVehiculos().Count == 6);
            Verificar("Tras reiniciar, siguen las 2 suscripciones", servicio2.ListarSuscripciones().Count == 2);

            Usuario? residente = servicio2.ListarUsuarios().FirstOrDefault(u => u.Documento == "900222");
            Verificar("El residente se recupera como UsuarioResidente con 2 vehículos",
                residente is UsuarioResidente && residente.Vehiculos.Count == 2);

            servicio2.CargarDatosDePruebaSiVacio();
            Verificar("Cargar datos de prueba otra vez no duplica nada", servicio2.ListarZonas().Count == 4);

            // Ingreso persistido
            Tiquete ingreso = servicio2.RegistrarIngreso("XYZ123", "Nivel 1", "operario1");
            ParqueaderoServicio servicio3 = NuevoServicio(conexion);
            IReadOnlyList<Tiquete> abiertos = servicio3.ListarTiquetes(true);
            Verificar("El tiquete abierto sobrevive al reinicio",
                abiertos.Count == 1 && abiertos[0].CodigoId == ingreso.CodigoId && abiertos[0].Vehiculo.Placa == "XYZ123");
            Verificar("El vehículo adentro ocupa espacio tras el reinicio",
                servicio3.ListarZonas().First(z => z.Nombre == "Nivel 1").EspacioOcupado() == 1m);

            VerificarLanza<VehiculoYaDentroException>("Tras reiniciar sigue sin dejar ingresar al vehículo que ya está adentro",
                () => servicio3.RegistrarIngreso("XYZ123", "Nivel 1", "operario1"));

            // Salida persistida
            ResultadoSalida salida = servicio3.RegistrarSalida("XYZ123", "cajero1", "", "Efectivo", false);
            Verificar("Salida dentro de los 10 minutos gratis vale 0", salida.Valor == 0m);

            ParqueaderoServicio servicio4 = NuevoServicio(conexion);
            Verificar("Tras reiniciar no quedan tiquetes abiertos", servicio4.ListarTiquetes(true).Count == 0);
            Tiquete? cerrado = servicio4.ListarTiquetes(false).FirstOrDefault(t => t.CodigoId == ingreso.CodigoId);
            Verificar("El tiquete cerrado conserva estado, cajero y forma de pago",
                cerrado != null && cerrado.Estado == EstadoTiquete.Cerrado
                && cerrado.CajeroSalida == "cajero1" && cerrado.FormaPago == "Efectivo");

            // Consecutivo
            long ultimo = new RepositorioTiquetes(conexion).UltimoConsecutivo();
            Verificar("El último consecutivo guardado coincide con el código del tiquete",
                ultimo == long.Parse(ingreso.CodigoId.Substring(2)));

            // Suscripción suspendida persistida
            servicio4.SuspenderSuscripcion("900111");
            ParqueaderoServicio servicio5 = NuevoServicio(conexion);
            Suscripcion? suspendida = servicio5.ListarSuscripciones().FirstOrDefault(s => s.Titular.Documento == "900111");
            Verificar("La suspensión se conserva al reiniciar",
                suspendida != null && suspendida.Estado == EstadoSuscripcion.Suspendida);
            VerificarLanza<SuscripcionSuspendidaException>("Un mensualista suspendido no puede ingresar",
                () => servicio5.RegistrarIngreso("MEN001", "Nivel 2", "operario1"));

            // Usuarios y vehículos nuevos
            servicio5.RegistrarUsuario("555", "Persona de prueba", "300", TipoUsuario.Mensualista);
            servicio5.RegistrarVehiculo("PRU123", TipoVehiculo.Camioneta, "555");
            ParqueaderoServicio servicio6 = NuevoServicio(conexion);
            Vehiculo? nuevo = servicio6.ListarVehiculos().FirstOrDefault(v => v.Placa == "PRU123");
            Verificar("Usuario y vehículo nuevos se guardan (camioneta de mensualista)",
                nuevo is Camioneta && nuevo.Propietario.Documento == "555");

            VerificarLanza<RegistroDuplicadoException>("No se puede registrar dos veces el mismo documento",
                () => servicio6.RegistrarUsuario("555", "Otra", "300", TipoUsuario.Ocasional));
            VerificarLanza<NoEncontradoException>("Vehículo para un propietario inexistente lanza NoEncontrado",
                () => servicio6.RegistrarVehiculo("ZZZ999", TipoVehiculo.Moto, "no-existe"));
        }

        private static void PruebasDeFuncionesAdicionales(string ruta)
        {
            Console.WriteLine("== Persistencia de restricciones, anulaciones, salidas sin registro y caja ==");

            ConexionSqlite conexion = new ConexionSqlite(ruta);
            ParqueaderoServicio servicio = NuevoServicio(conexion);

            // Restricción
            servicio.RegistrarRestriccion("XYZ123", "Antecedente de prueba", "admin");
            ParqueaderoServicio recargado = NuevoServicio(conexion);
            VerificarLanza<PlacaRestringidaException>("La restricción sobrevive al reinicio y bloquea el ingreso",
                () => recargado.RegistrarIngreso("XYZ123", "Nivel 1", "operario1"));
            recargado.ResolverRestricciones("XYZ123", "admin");
            Verificar("Resuelta la restricción, la placa vuelve a poder ingresar",
                NuevoServicio(conexion).RegistrarIngreso("XYZ123", "Nivel 1", "operario1").Vehiculo.Placa == "XYZ123");
            NuevoServicio(conexion).RegistrarSalida("XYZ123", "cajero1", "", "Efectivo", false);

            // Anulación con motivo
            ParqueaderoServicio s2 = NuevoServicio(conexion);
            Tiquete erroneo = s2.RegistrarIngreso("ABC12D", "Zona motos", "operario1");
            s2.AnularTiquete(erroneo.CodigoId, "Error de digitación", "admin");
            Tiquete? anulado = NuevoServicio(conexion).ListarTiquetes(false).FirstOrDefault(t => t.CodigoId == erroneo.CodigoId);
            Verificar("La anulación y su motivo sobreviven al reinicio",
                anulado != null && anulado.Estado == EstadoTiquete.Anulado && anulado.MotivoAnulacion == "Error de digitación");
            Verificar("Un tiquete anulado no deja el espacio ocupado",
                NuevoServicio(conexion).ListarZonas().First(z => z.Nombre == "Zona motos").EspacioOcupado() == 0m);

            // Salida sin registro de ingreso: queda guardada y auditada
            ResultadoSalida sinRegistro = NuevoServicio(conexion).RegistrarSalida("CAM123", "cajero1", "999", "Efectivo", true);
            Verificar("Tiquete perdido sin registro: tarifa máxima diaria + multa", sinRegistro.SinRegistroDeIngreso && sinRegistro.Valor == 40000m);
            ParqueaderoServicio s3 = NuevoServicio(conexion);
            Verificar("La salida sin registro sobrevive al reinicio",
                s3.ReporteSinTiquete(DateTime.Now.Year, DateTime.Now.Month).Cantidad == 1);
            Verificar("La salida sin registro queda en la auditoría",
                s3.ListarAuditoria(100).Any(a => a.Accion == "SalidaSinRegistro"));

            // Cierre de caja
            s3.CerrarCaja("cajero1", DateTime.Today, Turno.Manana, 0m);
            Verificar("El cierre de caja sobrevive al reinicio",
                NuevoServicio(conexion).ReporteDiferenciasDeCaja(DateTime.Today, DateTime.Today).Count == 1);
            VerificarLanza<RegistroDuplicadoException>("No se cierra dos veces la caja del mismo turno (tras reiniciar)",
                () => NuevoServicio(conexion).CerrarCaja("cajero1", DateTime.Today, Turno.Manana, 0m));

            // Novedad vinculada a un tiquete abierto
            ParqueaderoServicio s4 = NuevoServicio(conexion);
            Tiquete abierto = s4.RegistrarIngreso("RES001", "Nivel 1", "operario1");
            RegistroAuditoria novedad = s4.RegistrarNovedad("operario1", "RES001", "Rayón en la puerta");
            Verificar("La novedad queda vinculada al tiquete abierto", novedad.Detalle.Contains(abierto.CodigoId));

            // Consulta del cliente
            ConsultaUsuario consulta = s4.ConsultarUsuario("900222");
            Verificar("La consulta del cliente trae su historial de ingresos", consulta.Historial.Count == 1);
            VerificarLanza<NoEncontradoException>("Consultar un documento inexistente", () => s4.ConsultarUsuario("000"));
            Verificar("Las tarifas salen de los vehículos (3 tipos)", s4.ListarTarifas().Count == 3);
            Verificar("Tarifa mensual del residente en automóvil = $126.000",
                s4.ListarTarifas().First(t => t.Tipo == TipoVehiculo.Automovil).TarifaMensualResidente == 126000m);

            // Rechazos (repositorio)
            RepositorioRechazos repo = new RepositorioRechazos(conexion);
            repo.Guardar(new RechazoCupo("ZZZ000", TipoVehiculo.Camioneta, "Nivel 2", DateTime.Now));
            Verificar("Los rechazos por falta de cupo se guardan", repo.ObtenerTodos().Count == 1);
        }

        private static void PruebasDeSesion(string ruta)
        {
            Console.WriteLine("== Inicio de sesión del personal ==");

            ConexionSqlite conexion = new ConexionSqlite(ruta);
            AutenticacionServicio autenticacion = new AutenticacionServicio(new RepositorioPersonal(conexion));
            autenticacion.CargarCuentasDePruebaSiVacio();

            SesionActiva sesion = autenticacion.IniciarSesion("Admin", "Admin123*");
            Verificar("El administrador inicia sesión (el usuario no distingue mayúsculas)", sesion.Rol == Rol.Administrador);
            Verificar("La sesión se puede consultar con su token", autenticacion.ObtenerSesion(sesion.Token) != null);
            Verificar("Cada rol existe: operario y cajero",
                autenticacion.IniciarSesion("operario1", "Operario123*").Rol == Rol.Operario
                && autenticacion.IniciarSesion("cajero1", "Cajero123*").Rol == Rol.Cajero);

            VerificarLanza<NoAutenticadoException>("Una clave incorrecta no inicia sesión", () => autenticacion.IniciarSesion("admin", "mala"));
            VerificarLanza<NoAutenticadoException>("Un usuario inexistente no inicia sesión", () => autenticacion.IniciarSesion("nadie", "Admin123*"));

            autenticacion.CerrarSesion(sesion.Token);
            Verificar("Al cerrar sesión el token deja de servir", autenticacion.ObtenerSesion(sesion.Token) == null);
            Verificar("Un token inventado no sirve", autenticacion.ObtenerSesion("abc") == null && autenticacion.ObtenerSesion(null) == null);

            autenticacion.CargarCuentasDePruebaSiVacio();
            Verificar("Cargar las cuentas de prueba otra vez no duplica nada", new RepositorioPersonal(conexion).ObtenerTodas().Count == 3);
        }

        private static void PruebasDeErrores()
        {
            Console.WriteLine("== Errores de la base de datos ==");

            string rutaInvalida = Path.Combine(Path.GetTempPath(),
                "carpeta_que_no_existe_" + Guid.NewGuid().ToString("N"), "x.db");

            VerificarLanza<PersistenciaException>("Una base inaccesible lanza PersistenciaException",
                () => new RepositorioZonas(new ConexionSqlite(rutaInvalida)).ObtenerTodas());
        }
    }
}
