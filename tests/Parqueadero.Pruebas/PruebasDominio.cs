using ParqueaderoZonasSuscripciones.Excepciones;
using ParqueaderoZonasSuscripciones.Modelos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Pruebas
{
    // Verificación sin librerías externas contra los ejemplos resueltos del documento de dominio.
    // Ejecutar con:  dotnet run --project tests/Parqueadero.Pruebas
    public static class PruebasDominio
    {
        private static int _correctas;
        private static int _fallidas;
        private static int _contadorTiquetes;

        public static int Fallidas => _fallidas;

        public static void Ejecutar()
        {
            _correctas = 0;
            _fallidas = 0;

            PruebasTarifaOcasional();
            PruebasTarifaPorTipoDeUsuario();
            PruebasTarifaMensual();
            PruebasEspacioDisponible();
            PruebasZonasPorVehiculo();
            PruebasEstadosYFechas();
            PruebasTiquetePerdido();
            PruebasIngresoYRestricciones();
            PruebasJerarquiaDeUsuarios();
            PruebasGeneradorDeCodigos();
            PruebasReglasAdicionales();

            Console.WriteLine();
            Console.WriteLine($"Resultado (dominio): {_correctas} correctas, {_fallidas} fallidas.");
        }

        // ---------- Ayudas ----------

        private static void Verificar(string nombre, decimal esperado, decimal obtenido)
        {
            bool ok = esperado == obtenido;
            Registrar(nombre, ok, ok ? "" : $" (esperado {esperado}, obtenido {obtenido})");
        }

        private static void VerificarVerdadero(string nombre, bool condicion)
        {
            Registrar(nombre, condicion, "");
        }

        private static void VerificarLanza<T>(string nombre, Action accion) where T : Exception
        {
            try
            {
                accion();
                Registrar(nombre, false, $" (no lanzó {typeof(T).Name})");
            }
            catch (T)
            {
                Registrar(nombre, true, "");
            }
            catch (Exception ex)
            {
                Registrar(nombre, false, $" (lanzó {ex.GetType().Name}: {ex.Message})");
            }
        }

        private static void Registrar(string nombre, bool ok, string detalle)
        {
            if (ok) _correctas++; else _fallidas++;
            Console.WriteLine($"{(ok ? "OK    " : "FALLA ")}{nombre}{detalle}");
        }

        private static Usuario Nuevo(string documento, TipoUsuario tipo)
        {
            return Usuario.Crear(documento, "Prueba " + documento, "3000000000", tipo);
        }

        private static decimal Cobrar(Vehiculo vehiculo, Zona zona, DateTime ingreso, DateTime salida)
        {
            _contadorTiquetes++;
            Tiquete tiquete = new Tiquete("P-" + _contadorTiquetes, ingreso, vehiculo, zona, "operario");
            return tiquete.Cerrar(salida, "cajero", "1000");
        }

        private static Suscripcion Suscribir(Usuario titular, Zona zona, DateTime inicio, DateTime fin)
        {
            return new Suscripcion(titular, inicio, fin, zona, true);
        }

        // ---------- Pruebas ----------

        private static void PruebasTarifaOcasional()
        {
            Console.WriteLine("== Tarifa de usuario ocasional ==");

            Zona zona = new Zona("Nivel 1", 1, 70m, false);
            Zona zonaMotos = new Zona("Zona motos", 1, 80m, false, true);
            Usuario u = Nuevo("OCA1", TipoUsuario.Ocasional);
            Vehiculo auto = new Automovil("AAA111", u);
            Vehiculo camioneta = new Camioneta("CCC333", u);
            Vehiculo moto = new Moto("MMM22A", u);

            DateTime dia = new DateTime(2026, 10, 14, 10, 0, 0);
            DateTime noche = new DateTime(2026, 10, 14, 23, 0, 0);

            Verificar("Automóvil 8 min diurno = 0", 0m, Cobrar(auto, zona, dia, dia.AddMinutes(8)));
            Verificar("Automóvil 10 min = 1 fracción", 875m, Cobrar(auto, zona, dia, dia.AddMinutes(10)));
            Verificar("Automóvil 16 min = 2 fracciones", 1750m, Cobrar(auto, zona, dia, dia.AddMinutes(16)));
            Verificar("Automóvil 25 min diurno = 1.750", 1750m, Cobrar(auto, zona, dia, dia.AddMinutes(25)));
            Verificar("Automóvil 3 h 10 min diurno = 11.375", 11375m, Cobrar(auto, zona, dia, dia.AddMinutes(190)));
            Verificar("Automóvil 10 h diurno = tope 22.000", 22000m, Cobrar(auto, zona, dia, dia.AddHours(10)));
            Verificar("Camioneta 2 h nocturno (cruza medianoche) = 12.000", 12000m, Cobrar(camioneta, zona, noche, noche.AddHours(2)));
            Verificar("Moto 45 min diurno = 900", 900m, Cobrar(moto, zonaMotos, dia, dia.AddMinutes(45)));

            // El tope se reinicia a la medianoche: 48 h = 3 días calendario con tope cada uno.
            DateTime inicio48 = new DateTime(2026, 10, 14, 8, 0, 0);
            Verificar("Automóvil 48 h = tope por cada día calendario", 66000m, Cobrar(auto, zona, inicio48, inicio48.AddHours(48)));
        }

        private static void PruebasTarifaPorTipoDeUsuario()
        {
            Console.WriteLine("== Tarifa según tipo de usuario ==");

            Zona nivel2 = new Zona("Nivel 2", 2, 110m, false);
            DateTime dia = new DateTime(2026, 10, 14, 10, 0, 0);
            DateTime noche = new DateTime(2026, 10, 14, 23, 0, 0);
            DateTime inicioSub = new DateTime(2026, 10, 1);
            DateTime finSub = new DateTime(2026, 10, 31);

            Usuario mensualista = Nuevo("MEN1", TipoUsuario.Mensualista);
            Vehiculo autoM = new Automovil("MEN111", mensualista);
            mensualista.AgregarVehiculo(autoM);
            Suscribir(mensualista, nivel2, inicioSub, finSub);

            Verificar("Mensualista dentro de su horario (6-22) = 0", 0m, Cobrar(autoM, nivel2, dia, dia.AddHours(2)));
            Verificar("Mensualista fuera de horario = ocasional con 50 %", 4375m, Cobrar(autoM, nivel2, noche, noche.AddHours(2)));

            Usuario residente = Nuevo("RES1", TipoUsuario.Residente);
            Vehiculo autoR = new Automovil("RES111", residente);
            residente.AgregarVehiculo(autoR);
            Suscribir(residente, nivel2, inicioSub, finSub);

            Verificar("Residente con cupo 24 h, de noche = 0", 0m, Cobrar(autoR, nivel2, noche, noche.AddHours(3)));

            Usuario vencido = Nuevo("RES2", TipoUsuario.Residente);
            Vehiculo autoV = new Automovil("RES222", vencido);
            vencido.AgregarVehiculo(autoV);
            Suscribir(vencido, nivel2, inicioSub, new DateTime(2026, 10, 10));

            Verificar("Suscripción vencida: paga como ocasional (1 h = 4 x 875)", 3500m, Cobrar(autoV, nivel2, dia, dia.AddHours(1)));
        }

        private static void PruebasTarifaMensual()
        {
            Console.WriteLine("== Tarifa mensual y prorrateo ==");

            Zona zona = new Zona("Nivel 1", 1, 70m, false);
            DateTime inicioSub = new DateTime(2026, 10, 1);
            DateTime finSub = new DateTime(2026, 10, 31);

            Usuario mensualistaAuto = Nuevo("TM1", TipoUsuario.Mensualista);
            Vehiculo auto = new Automovil("TM1AAA", mensualistaAuto);
            Usuario residente = Nuevo("TM2", TipoUsuario.Residente);
            Vehiculo autoR = new Automovil("TM2AAA", residente);
            Vehiculo camR = new Camioneta("TM2BBB", residente);
            Usuario mensualistaMoto = Nuevo("TM3", TipoUsuario.Mensualista);
            Vehiculo moto = new Moto("TM3AAA", mensualistaMoto);

            Verificar("Mensual automóvil mensualista = 180.000", 180000m, mensualistaAuto.TarifaMensual(auto));
            Verificar("Mensual automóvil residente = 126.000", 126000m, residente.TarifaMensual(autoR));
            Verificar("Mensual camioneta residente = 168.000", 168000m, residente.TarifaMensual(camR));
            Verificar("Mensual moto mensualista = 70.000", 70000m, mensualistaMoto.TarifaMensual(moto));

            DateTime dia21 = new DateTime(2026, 11, 21);
            Suscripcion s21 = Suscribir(mensualistaAuto, zona, dia21, Suscripcion.CalcularFechaFin(dia21));
            Verificar("Contratado el 21 (nov, 30 días): 10/30 de 180.000", 60000m, s21.CalcularValorPrimerPeriodo(auto));

            DateTime dia15 = new DateTime(2026, 11, 15);
            Suscripcion s15 = Suscribir(mensualistaAuto, zona, dia15, Suscripcion.CalcularFechaFin(dia15));
            Verificar("Contratado el 15: sin prorrateo", 180000m, s15.CalcularValorPrimerPeriodo(auto));

            DateTime dia20 = new DateTime(2026, 11, 20);
            Suscripcion s20 = Suscribir(mensualistaAuto, zona, dia20, Suscripcion.CalcularFechaFin(dia20));
            Verificar("Contratado el 20: sin prorrateo (es después del 20)", 180000m, s20.CalcularValorPrimerPeriodo(auto));

            VerificarVerdadero("Contratado el 15 vence el 14 del mes siguiente",
                Suscripcion.CalcularFechaFin(new DateTime(2026, 10, 15)) == new DateTime(2026, 11, 14));
        }

        private static void PruebasEspacioDisponible()
        {
            Console.WriteLine("== Espacio disponible por zona ==");

            DateTime hora = new DateTime(2026, 10, 14, 12, 0, 0);
            Zona nivel2 = new Zona("Nivel 2", 2, 110m, false);
            Usuario ocupantes = Nuevo("OCU", TipoUsuario.Ocasional);

            // 78,5 ocupados = 1 camioneta (1,5) + 77 automóviles.
            new Tiquete("O-0", hora.AddHours(-1), new Camioneta("OCAM00", ocupantes), nivel2, "op");
            for (int i = 1; i <= 77; i++)
                new Tiquete("O-" + i, hora.AddHours(-1), new Automovil("OAUT" + i, ocupantes), nivel2, "op");

            // 22 mensualistas con cupo garantizado, ninguno adentro.
            for (int i = 0; i < 22; i++)
            {
                Usuario m = Nuevo("MS" + i, TipoUsuario.Mensualista);
                Vehiculo v = new Automovil("MSV" + i, m);
                m.AgregarVehiculo(v);
                Suscribir(m, nivel2, new DateTime(2026, 10, 1), new DateTime(2026, 10, 31));
            }

            Verificar("Nivel 2: ocupado = 78,5", 78.5m, nivel2.EspacioOcupado());
            Verificar("Nivel 2: reservado = 22", 22m, nivel2.PuestosReservados(hora));
            Verificar("Nivel 2: disponible = 9,5", 9.5m, nivel2.EspacioDisponible(hora));
            VerificarVerdadero("Nivel 2: cabe una camioneta más", nivel2.TieneEspacioPara(new Camioneta("NCAM01", ocupantes), hora));

            DateTime madrugada = new DateTime(2026, 10, 14, 23, 0, 0);
            Verificar("Fuera del horario del mensualista no hay reserva: disponible = 31,5", 31.5m, nivel2.EspacioDisponible(madrugada));

            // Un ocasional no puede ocupar el puesto reservado; el suscriptor sí.
            Zona chica = new Zona("Chica", 1, 1m, false);
            Usuario mc = Nuevo("MC", TipoUsuario.Mensualista);
            Vehiculo vc = new Automovil("MC0001", mc);
            mc.AgregarVehiculo(vc);
            Suscribir(mc, chica, new DateTime(2026, 10, 1), new DateTime(2026, 10, 31));
            Vehiculo vo = new Automovil("OC0001", Nuevo("OC", TipoUsuario.Ocasional));

            VerificarVerdadero("Ocasional no entra a un puesto reservado", !chica.TieneEspacioPara(vo, hora));
            VerificarVerdadero("El mensualista sí entra a su cupo", chica.TieneEspacioPara(vc, hora));

            // Una vez adentro, su puesto cuenta como ocupado y no se descuenta dos veces.
            new Tiquete("MC-1", hora, vc, chica, "op");
            Verificar("Suscriptor adentro: reservado = 0 (ya está ocupado)", 0m, chica.PuestosReservados(hora));
            Verificar("Suscriptor adentro: disponible = 0", 0m, chica.EspacioDisponible(hora));

            // Una camioneta ocupa 1,5: con 2 puestos libres entra una y sobra medio.
            Zona dos = new Zona("Dos", 1, 2m, false);
            Usuario u = Nuevo("DOS", TipoUsuario.Ocasional);
            new Tiquete("D-1", hora, new Camioneta("DCAM01", u), dos, "op");
            VerificarVerdadero("Con 0,5 libre no entra otra camioneta", !dos.TieneEspacioPara(new Camioneta("DCAM02", u), hora));
            VerificarVerdadero("Con 0,5 libre no entra ni un automóvil", !dos.TieneEspacioPara(new Automovil("DAUT01", u), hora));
        }

        private static void PruebasZonasPorVehiculo()
        {
            Console.WriteLine("== Zonas permitidas por tipo de vehículo ==");

            Zona nivel1 = new Zona("Nivel 1", 1, 70m, false);
            Zona nivel3 = new Zona("Nivel 3", 3, 80m, true);
            Zona motos = new Zona("Zona motos", 1, 80m, false, true);
            Usuario u = Nuevo("ZV", TipoUsuario.Ocasional);
            Vehiculo auto = new Automovil("ZV0001", u);
            Vehiculo camioneta = new Camioneta("ZV0002", u);
            Vehiculo moto = new Moto("ZV003A", u);

            VerificarVerdadero("Automóvil usa nivel 1", auto.PuedeUsar(nivel1));
            VerificarVerdadero("Automóvil usa nivel 3", auto.PuedeUsar(nivel3));
            VerificarVerdadero("Automóvil no usa zona de motos", !auto.PuedeUsar(motos));
            VerificarVerdadero("Camioneta usa nivel 1", camioneta.PuedeUsar(nivel1));
            VerificarVerdadero("Camioneta no usa nivel 3 (altura)", !camioneta.PuedeUsar(nivel3));
            VerificarVerdadero("Camioneta no usa zona de motos", !camioneta.PuedeUsar(motos));
            VerificarVerdadero("Moto usa zona de motos", moto.PuedeUsar(motos));
            VerificarVerdadero("Moto no usa puestos de automóvil", !moto.PuedeUsar(nivel1));
        }

        private static void PruebasEstadosYFechas()
        {
            Console.WriteLine("== Estados de suscripción ==");

            Zona zona = new Zona("Nivel 1", 1, 70m, false);
            Usuario m = Nuevo("ES", TipoUsuario.Mensualista);
            m.AgregarVehiculo(new Automovil("ES0001", m));
            Suscripcion s = Suscribir(m, zona, new DateTime(2026, 10, 1), new DateTime(2026, 10, 31));

            VerificarVerdadero("A 11 días de vencer: Vigente", s.EstadoEn(new DateTime(2026, 10, 20)) == EstadoSuscripcion.Vigente);
            VerificarVerdadero("A 6 días de vencer: Vigente", s.EstadoEn(new DateTime(2026, 10, 25)) == EstadoSuscripcion.Vigente);
            VerificarVerdadero("A 5 días de vencer: Por vencer", s.EstadoEn(new DateTime(2026, 10, 26)) == EstadoSuscripcion.PorVencer);
            VerificarVerdadero("Último día, a las 15:00, sigue vigente", s.EstaVigente(new DateTime(2026, 10, 31, 15, 0, 0)));
            VerificarVerdadero("Pasada la fecha fin: Vencida", s.EstadoEn(new DateTime(2026, 11, 1)) == EstadoSuscripcion.Vencida);
            VerificarVerdadero("Por vencer conserva el cupo garantizado", m.TieneCupoGarantizado(new DateTime(2026, 10, 28, 12, 0, 0)));

            s.Suspender();
            VerificarVerdadero("Suspendida pierde el cupo", !m.TieneCupoGarantizado(new DateTime(2026, 10, 20, 12, 0, 0)));
            s.Reactivar();
            VerificarVerdadero("Reactivada recupera el cupo", m.TieneCupoGarantizado(new DateTime(2026, 10, 20, 12, 0, 0)));
            s.Cancelar();
            VerificarVerdadero("Cancelada libera el cupo", !m.TieneCupoGarantizado(new DateTime(2026, 10, 20, 12, 0, 0)));
        }

        private static void PruebasTiquetePerdido()
        {
            Console.WriteLine("== Tiquete perdido ==");

            Zona zona = new Zona("Nivel 1", 1, 70m, false);
            Usuario u = Nuevo("TP", TipoUsuario.Ocasional);
            Vehiculo auto = new Automovil("TP0001", u);
            DateTime ingreso = new DateTime(2026, 10, 14, 10, 0, 0);

            Tiquete t = new Tiquete("TP-1", ingreso, auto, zona, "op");
            decimal valor = t.CerrarSinTiquete("cajero", "1017", ingreso.AddMinutes(25));
            Verificar("Con registro: tiempo real (1.750) + multa (10.000)", 11750m, valor);
            VerificarVerdadero("Queda en estado Cerrado sin tiquete", t.Estado == EstadoTiquete.CerradoSinTiquete);
            VerificarVerdadero("Queda registrado el documento de quien retira", t.DocumentoRetira == "1017");

            Tiquete t2 = new Tiquete("TP-2", ingreso, auto, zona, "op");
            VerificarLanza<ArgumentException>("Exige el documento de quien retira",
                () => t2.CerrarSinTiquete("cajero", "", ingreso.AddMinutes(25)));
            VerificarVerdadero("Si falta el documento el tiquete sigue abierto", t2.Estado == EstadoTiquete.Abierto);

            Parqueadero p = new Parqueadero();
            p.RegistrarUsuario(u);
            p.RegistrarVehiculo(auto);
            Verificar("Sin registro de ingreso: tope diario (22.000) + multa", 32000m,
                p.RegistrarSalidaSinTiquete("TP0001", "cajero", "1017", "efectivo", ingreso));
        }

        private static void PruebasIngresoYRestricciones()
        {
            Console.WriteLine("== Ingreso y restricciones ==");

            DateTime hora = new DateTime(2026, 10, 14, 12, 0, 0);
            Parqueadero p = new Parqueadero();
            Zona nivel1 = new Zona("Nivel 1", 1, 10m, false);
            p.RegistrarZona(nivel1);
            p.RegistrarZona(new Zona("Nivel 3", 3, 10m, true));
            p.RegistrarZona(new Zona("Zona motos", 1, 10m, false, true));

            Usuario residente = Nuevo("IR1", TipoUsuario.Residente);
            p.RegistrarUsuario(residente);
            p.RegistrarVehiculo(new Automovil("RES001", residente));
            p.RegistrarVehiculo(new Camioneta("RES002", residente));
            Suscribir(residente, nivel1, new DateTime(2026, 10, 1), new DateTime(2026, 10, 31));

            p.RegistrarIngreso("RES001", "Nivel 1", "operario", hora);
            VerificarVerdadero("Ingreso del residente registrado", p.TiquetesAbiertos().Count() == 1);
            VerificarLanza<VehiculoYaDentroException>("Residente no puede ingresar su segundo vehículo",
                () => p.RegistrarIngreso("RES002", "Nivel 1", "operario", hora));
            VerificarLanza<LimiteVehiculosException>("Residente no puede registrar un tercer vehículo",
                () => p.RegistrarVehiculo(new Automovil("RES003", residente)));
            VerificarLanza<VehiculoYaDentroException>("Un vehículo no puede ingresar dos veces",
                () => p.RegistrarIngreso("RES001", "Nivel 1", "operario", hora));
            Verificar("Salida del residente a las 3 h = 0 (tarifa plana)", 0m,
                p.RegistrarSalida("RES001", "cajero", "1000", "efectivo", hora.AddHours(3)));

            Usuario otro = Nuevo("IR2", TipoUsuario.Ocasional);
            p.RegistrarUsuario(otro);
            p.RegistrarVehiculo(new Camioneta("CAM999", otro));
            p.RegistrarVehiculo(new Moto("MOT99A", otro));
            VerificarLanza<ZonaNoPermitidaException>("Camioneta rechazada en nivel 3",
                () => p.RegistrarIngreso("CAM999", "Nivel 3", "operario", hora));
            VerificarLanza<ZonaNoPermitidaException>("Moto rechazada en zona de automóviles",
                () => p.RegistrarIngreso("MOT99A", "Nivel 1", "operario", hora));
            VerificarLanza<NoEncontradoException>("Placa inexistente",
                () => p.RegistrarIngreso("NOEXISTE", "Nivel 1", "operario", hora));

            Usuario suspendido = Nuevo("IR3", TipoUsuario.Mensualista);
            p.RegistrarUsuario(suspendido);
            p.RegistrarVehiculo(new Automovil("SUS001", suspendido));
            Suscripcion sub = Suscribir(suspendido, nivel1, new DateTime(2026, 10, 1), new DateTime(2026, 10, 31));
            sub.Suspender();
            VerificarLanza<SuscripcionSuspendidaException>("Suscripción suspendida no puede ingresar",
                () => p.RegistrarIngreso("SUS001", "Nivel 1", "operario", hora));

            Zona llena = new Zona("Llena", 1, 1m, false);
            p.RegistrarZona(llena);
            Usuario o1 = Nuevo("IR4", TipoUsuario.Ocasional);
            p.RegistrarUsuario(o1);
            p.RegistrarVehiculo(new Automovil("LLE001", o1));
            p.RegistrarVehiculo(new Automovil("LLE002", o1));
            p.RegistrarIngreso("LLE001", "Llena", "operario", hora);
            VerificarLanza<SinCupoException>("Zona llena rechaza el ingreso",
                () => p.RegistrarIngreso("LLE002", "Llena", "operario", hora));
        }

        // Generador falso para comprobar que Parqueadero usa la interfaz y no un conteo propio.
        private class GeneradorFijo : IGeneradorCodigos
        {
            private int _n;
            public string SiguienteCodigoTiquete() => "FIJO-" + (++_n);
        }

        private static void PruebasJerarquiaDeUsuarios()
        {
            Console.WriteLine("== Jerarquía de usuarios (sin switch por tipo) ==");

            Usuario ocasional = Nuevo("JU1", TipoUsuario.Ocasional);
            Usuario mensualista = Nuevo("JU2", TipoUsuario.Mensualista);
            Usuario residente = Nuevo("JU3", TipoUsuario.Residente);

            VerificarVerdadero("La fábrica crea UsuarioOcasional", ocasional is UsuarioOcasional && ocasional.TipoUsuario == TipoUsuario.Ocasional);
            VerificarVerdadero("La fábrica crea UsuarioMensualista", mensualista is UsuarioMensualista && mensualista.TipoUsuario == TipoUsuario.Mensualista);
            VerificarVerdadero("La fábrica crea UsuarioResidente", residente is UsuarioResidente && residente.TipoUsuario == TipoUsuario.Residente);

            ocasional.AgregarVehiculo(new Automovil("JUO001", ocasional));
            ocasional.AgregarVehiculo(new Automovil("JUO002", ocasional));
            ocasional.AgregarVehiculo(new Moto("JUO03A", ocasional));
            VerificarVerdadero("Ocasional puede registrar varios vehículos", ocasional.Vehiculos.Count == 3);

            mensualista.AgregarVehiculo(new Automovil("JUM001", mensualista));
            VerificarLanza<LimiteVehiculosException>("Mensualista no puede registrar un segundo vehículo",
                () => mensualista.AgregarVehiculo(new Automovil("JUM002", mensualista)));

            residente.AgregarVehiculo(new Automovil("JUR001", residente));
            residente.AgregarVehiculo(new Camioneta("JUR002", residente));
            VerificarLanza<LimiteVehiculosException>("Residente no puede registrar un tercer vehículo",
                () => residente.AgregarVehiculo(new Automovil("JUR003", residente)));

            DateTime diaHora = new DateTime(2026, 10, 14, 10, 0, 0);
            DateTime nocheHora = new DateTime(2026, 10, 14, 23, 0, 0);
            VerificarVerdadero("Mensualista cubre las 10 a. m.", mensualista.CubreHorarioDeCupo(diaHora));
            VerificarVerdadero("Mensualista no cubre las 11 p. m.", !mensualista.CubreHorarioDeCupo(nocheHora));
            VerificarVerdadero("Residente cubre las 11 p. m. (24 horas)", residente.CubreHorarioDeCupo(nocheHora));
            VerificarVerdadero("Ocasional nunca tiene horario de cupo", !ocasional.CubreHorarioDeCupo(diaHora));

            Verificar("Factor mensual del mensualista = 1", 1m, mensualista.FactorTarifa());
            Verificar("Factor mensual del residente = 0,70", 0.70m, residente.FactorTarifa());
            VerificarVerdadero("Solo el residente limita a un vehículo adentro",
                residente.SoloUnVehiculoAdentro && !mensualista.SoloUnVehiculoAdentro && !ocasional.SoloUnVehiculoAdentro);

            Zona zona = new Zona("Nivel 1", 1, 70m, false);
            VerificarLanza<ArgumentException>("Un ocasional no puede tener suscripción",
                () => new Suscripcion(ocasional, new DateTime(2026, 10, 1), new DateTime(2026, 10, 31), zona, true));
            VerificarLanza<ArgumentException>("Documento vacío rechazado en la fábrica",
                () => Usuario.Crear("", "Nombre", "300", TipoUsuario.Residente));

            VerificarVerdadero("Cada vehículo informa su propio nombre de tipo",
                new Moto("NT001A", ocasional).NombreTipo == "Moto"
                && new Automovil("NT002", ocasional).NombreTipo == "Automóvil"
                && new Camioneta("NT003", ocasional).NombreTipo == "Camioneta");
        }

        private static void PruebasGeneradorDeCodigos()
        {
            Console.WriteLine("== Consecutivo de tiquetes (Singleton) ==");

            GeneradorConsecutivo generador = GeneradorConsecutivo.Instancia;
            VerificarVerdadero("Singleton: siempre la misma instancia", ReferenceEquals(generador, GeneradorConsecutivo.Instancia));

            string a = generador.SiguienteCodigoTiquete();
            string b = generador.SiguienteCodigoTiquete();
            VerificarVerdadero("Dos códigos seguidos son distintos", a != b);
            VerificarVerdadero("Formato T-00000", System.Text.RegularExpressions.Regex.IsMatch(a, "^T-[0-9]{5,}$"));

            var codigos = new System.Collections.Concurrent.ConcurrentBag<string>();
            Parallel.For(0, 1000, _ => codigos.Add(generador.SiguienteCodigoTiquete()));
            VerificarVerdadero("1000 códigos pedidos en paralelo no se repiten", codigos.Distinct().Count() == 1000);

            Parqueadero p = new Parqueadero(new GeneradorFijo());
            p.RegistrarZona(new Zona("Nivel 1", 1, 10m, false));
            Usuario u = Nuevo("GC1", TipoUsuario.Ocasional);
            p.RegistrarUsuario(u);
            p.RegistrarVehiculo(new Automovil("GC0001", u));
            p.RegistrarVehiculo(new Automovil("GC0002", u));
            DateTime hora = new DateTime(2026, 10, 14, 12, 0, 0);
            Tiquete t1 = p.RegistrarIngreso("GC0001", "Nivel 1", "operario", hora);
            Tiquete t2 = p.RegistrarIngreso("GC0002", "Nivel 1", "operario", hora);
            VerificarVerdadero("Parqueadero usa el generador que recibe", t1.CodigoId == "FIJO-1" && t2.CodigoId == "FIJO-2");

            VerificarLanza<RegistroDuplicadoException>("Usuario duplicado lanza RegistroDuplicadoException",
                () => p.RegistrarUsuario(Nuevo("GC1", TipoUsuario.Ocasional)));
        }

        private static void PruebasReglasAdicionales()
        {
            Console.WriteLine("== Abandono, anulación, restricciones, rechazos, caja y reportes ==");

            DateTime hoy = new DateTime(2026, 11, 10, 12, 0, 0);
            Parqueadero p = new Parqueadero(new GeneradorFijo());
            Zona zona = new Zona("Nivel 1", 1, 3m, false);
            p.RegistrarZona(zona);

            Usuario u = Nuevo("RA1", TipoUsuario.Ocasional);
            p.RegistrarUsuario(u);
            foreach (string placa in new[] { "RA0001", "RA0002", "RA0003", "RA0004", "RA0005", "RA0006" })
                p.RegistrarVehiculo(new Automovil(placa, u));

            // --- Abandono: más de 72 horas adentro ---
            Tiquete abandonado = p.RegistrarIngreso("RA0001", "Nivel 1", "op", hoy.AddHours(-80));
            VerificarVerdadero("Con 80 horas adentro el tiquete debe marcarse abandonado", abandonado.DebeMarcarseAbandonado(hoy));
            Zona auxiliar = new Zona("Auxiliar", 2, 5m, false);
            Tiquete reciente = new Tiquete("X-1", hoy.AddHours(-60), new Automovil("RAX001", u), auxiliar, "op");
            VerificarVerdadero("Con 60 horas adentro todavía no se marca como abandonado", !reciente.DebeMarcarseAbandonado(hoy));
            List<Tiquete> marcados = p.RevisarAbandonados(hoy);
            VerificarVerdadero("RevisarAbandonados marca el tiquete como Abandonado",
                marcados.Count == 1 && abandonado.Estado == EstadoTiquete.Abandonado);
            Verificar("El vehículo abandonado sigue ocupando espacio", 1m, zona.EspacioOcupado());
            VerificarLanza<VehiculoYaDentroException>("Un abandonado no puede volver a ingresar",
                () => p.RegistrarIngreso("RA0001", "Nivel 1", "op", hoy));
            Verificar("Al retirarlo se cobra la tarifa diaria de 4 días (4 x $22.000)", 88000m,
                p.RegistrarSalida("RA0001", "caj1", "", "Efectivo", hoy));
            Verificar("Al retirarlo se libera el espacio", 0m, zona.EspacioOcupado());

            // --- Anulación ---
            Tiquete erroneo = p.RegistrarIngreso("RA0002", "Nivel 1", "op", hoy.AddHours(-1));
            VerificarLanza<ArgumentException>("Anular exige un motivo", () => p.AnularTiquete(erroneo.CodigoId, "  "));
            p.AnularTiquete(erroneo.CodigoId, "Placa mal digitada");
            VerificarVerdadero("El tiquete queda Anulado con su motivo",
                erroneo.Estado == EstadoTiquete.Anulado && erroneo.MotivoAnulacion == "Placa mal digitada");
            Verificar("Anular libera el espacio", 0m, zona.EspacioOcupado());
            VerificarLanza<InvalidOperationException>("No se puede anular dos veces", () => p.AnularTiquete(erroneo.CodigoId, "otra vez"));
            VerificarLanza<NoEncontradoException>("Anular un código inexistente", () => p.AnularTiquete("NO-EXISTE", "motivo"));

            // --- Lista de restricción ---
            p.RegistrarRestriccion("ra0003", "Antecedente de prueba");
            VerificarLanza<PlacaRestringidaException>("Una placa restringida no puede ingresar",
                () => p.RegistrarIngreso("RA0003", "Nivel 1", "op", hoy));
            VerificarLanza<RegistroDuplicadoException>("No se repite una restricción sin resolver",
                () => p.RegistrarRestriccion("RA0003", "otra"));
            p.ResolverRestricciones("RA0003");
            p.RegistrarIngreso("RA0003", "Nivel 1", "op", hoy);
            VerificarVerdadero("Resuelta la restricción, la placa puede ingresar", zona.EspacioOcupado() == 1m);
            VerificarLanza<NoEncontradoException>("Resolver sin restricciones pendientes", () => p.ResolverRestricciones("RA0003"));

            // --- Rechazo por falta de cupo ---
            p.RegistrarIngreso("RA0004", "Nivel 1", "op", hoy);
            p.RegistrarIngreso("RA0005", "Nivel 1", "op", hoy);
            VerificarLanza<SinCupoException>("Zona llena: el ingreso se rechaza", () => p.RegistrarIngreso("RA0006", "Nivel 1", "op", hoy));
            VerificarVerdadero("El rechazo queda guardado para el reporte de ampliación", p.Rechazos.Count == 1 && p.Rechazos[0].Placa == "RA0006");

            // --- Tiquete perdido sin registro de ingreso ---
            Verificar("Sin registro de ingreso: tarifa máxima diaria + multa", 32000m,
                p.RegistrarSalidaSinTiquete("RA0006", "caj1", "123456", "Efectivo", hoy));
            VerificarVerdadero("La salida sin registro queda guardada (auditoría)",
                p.SalidasSinRegistro.Count == 1 && p.SalidasSinRegistro[0].DocumentoRetira == "123456");

            // --- Cierre de caja ---
            CierreCaja cierre = p.CerrarCaja("caj1", hoy, Turno.Manana, 118000m, hoy);
            Verificar("Efectivo esperado = 88.000 (tiquete) + 32.000 (sin registro)", 120000m, cierre.ValorEsperado);
            Verificar("Diferencia de caja = declarado - esperado", -2000m, cierre.Diferencia);
            VerificarLanza<RegistroDuplicadoException>("No se cierra dos veces la caja del mismo turno",
                () => p.CerrarCaja("caj1", hoy, Turno.Manana, 0m, hoy));
            Verificar("Otro cajero sin cobros espera $0", 0m, p.CerrarCaja("caj2", hoy, Turno.Manana, 0m, hoy).ValorEsperado);
            (DateTime inicioNoche, DateTime finNoche) = CierreCaja.Ventana(Turno.Noche, hoy);
            VerificarVerdadero("El turno de noche va de 10 p. m. a 6 a. m. del día siguiente",
                inicioNoche == new DateTime(2026, 11, 10, 22, 0, 0) && finNoche == new DateTime(2026, 11, 11, 6, 0, 0));

            // --- Reportes ---
            ResumenIngresosDiarios ingresos = GeneradorReportes.IngresosDiarios(p, hoy);
            Verificar("Reporte de ingresos del día: total", 120000m, ingresos.Total);
            ResumenSinTiquete sinTiquete = GeneradorReportes.SinTiquete(p, 2026, 11);
            VerificarVerdadero("Reporte sin tiquete del mes: 1 caso por $32.000", sinTiquete.Cantidad == 1 && sinTiquete.Valor == 32000m);
            ResumenRechazos rechazos = GeneradorReportes.Rechazos(p, hoy, hoy);
            VerificarVerdadero("Reporte de rechazos: 1 en Nivel 1", rechazos.Total == 1 && rechazos.Filas[0].Zona == "Nivel 1");
            VerificarVerdadero("Reporte de permanencia: nadie lleva más de 24 horas",
                GeneradorReportes.PermanenciaMayorA(p, hoy, 24).Count == 0);
            VerificarVerdadero("Reporte de permanencia: con 1 hora de corte aparecen los 3 que están adentro después de 2 horas",
                GeneradorReportes.PermanenciaMayorA(p, hoy.AddHours(2), 1).Count == 3);
            VerificarVerdadero("Diferencias de caja: 2 cierres ese día", GeneradorReportes.DiferenciasDeCaja(p, hoy, hoy).Count == 2);

            Usuario residente = Nuevo("RA2", TipoUsuario.Residente);
            p.RegistrarUsuario(residente);
            Suscripcion porVencer = Suscribir(residente, zona, hoy.Date.AddDays(-25), hoy.Date.AddDays(5));
            VerificarVerdadero("Suscripciones por vencer en 10 días: 1",
                GeneradorReportes.SuscripcionesPorVencer(p, hoy, 10).Count == 1);
            porVencer.Cancelar();
            VerificarVerdadero("Una suscripción cancelada no aparece en por vencer",
                GeneradorReportes.SuscripcionesPorVencer(p, hoy, 10).Count == 0);

            List<FilaOcupacion> ocupacion = GeneradorReportes.OcupacionPromedio(p, hoy.Date, hoy.Date.AddDays(1), hoy);
            VerificarVerdadero("Ocupación promedio: hay datos para las franjas de la madrugada y la mañana", ocupacion.Count >= 2);

            // --- Cuentas del personal ---
            CuentaPersonal cuenta = CuentaPersonal.Crear("Admin", "Administrador", Rol.Administrador, "Clave1234");
            VerificarVerdadero("La cuenta guarda el usuario en minúsculas", cuenta.NombreUsuario == "admin");
            VerificarVerdadero("La clave correcta es aceptada", cuenta.VerificarClave("Clave1234"));
            VerificarVerdadero("Una clave incorrecta es rechazada", !cuenta.VerificarClave("otraClave"));
            VerificarVerdadero("La clave no se guarda en claro", cuenta.ClaveHash != "Clave1234" && !cuenta.ClaveHash.Contains("Clave1234"));
            VerificarLanza<ArgumentException>("Una clave de menos de 8 caracteres es rechazada",
                () => CuentaPersonal.Crear("x", "Nombre", Rol.Cajero, "corta"));
        }
    }
}
