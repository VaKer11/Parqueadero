# Documentación técnica · Parqueadero con Zonas y Suscripciones

Programación Orientada a Objetos · IF2002 · Grupo 604 · Dominio 08 · Semestre 2026-2

## 1. Alcance

El sistema controla el cupo de un parqueadero por **zona** y por **tipo de vehículo**, calcula tarifas (fracciones, tope diario y recargo nocturno), gestiona **suscripciones** de mensualistas y residentes, y resuelve el **tiquete perdido** con documento de quien retira, dejando todo auditado.

**Incluido**

- Ingreso y salida con tiquete consecutivo; cupo medido en espacio ocupado (la camioneta ocupa 1,5 puestos) con reserva para suscriptores.
- Tarifa por tiempo, tarifa mensual por tipo de vehículo y de usuario, y prorrateo.
- Estados de tiquete (Abierto, Cerrado, Cerrado sin tiquete, Anulado, Abandonado) y de suscripción (Vigente, Por vencer, Vencida, Suspendida, Cancelada).
- Tiquete perdido con y sin registro de ingreso (este último queda guardado para auditoría).
- Abandono de vehículos (más de 72 horas), anulación de tiquetes, lista de restricción por antecedente y carga manual autorizada tras una falla del sistema.
- Novedades, cierre de caja por turno y auditoría de las acciones sensibles.
- Los siete reportes de la sección 10 del documento de dominio.
- Roles y permisos: usuario (consulta pública), operario, cajero y administrador, con inicio de sesión.
- Persistencia en SQLite y API REST en C#/.NET con front web.

**Fuera del alcance de esta entrega** (el documento de dominio pide justificarlo)

| Punto del dominio | Decisión |
|---|---|
| Definir tarifas y topes desde el sistema (administrador) | Las tarifas y topes son fijos por tipo de vehículo y están definidos en las clases `Moto`, `Automovil` y `Camioneta`. Cambiarlos exige modificar el código. |
| Mensualista que llega y no hay puesto en su zona | No se implementa la asignación sin costo; el ingreso se rechaza como cualquier otro y queda en el reporte de rechazos. |
| Camioneta ubicada por error en un puesto de automóvil | No se implementa la alerta de desbalance. El operario puede reportarlo como novedad. |
| Incidente por daño de un vehículo | Se registra como **novedad** vinculada al tiquete abierto; no hay un módulo de peritaje. |
| Notificación a la autoridad por vehículo abandonado | El sistema marca el tiquete, deja constancia en la auditoría y sigue cobrando la tarifa diaria. No envía ninguna notificación a una entidad externa. |
| Usuario que no puede pagar al salir | No se registra la salida: el tiquete queda abierto acumulando tarifa. Se puede dejar una novedad. |

## 2. Decisiones sobre los puntos abiertos del dominio

- **Tope diario:** por día calendario; se reinicia a la medianoche.
- **Recargo nocturno:** se evalúa por fracción de 15 minutos, según la hora en que empieza cada una.
- **Prorrateo del primer periodo:** se aplica a mensualistas y también a residentes.
- **Cupo reservado con varios vehículos:** se aparta el espacio del vehículo más grande del titular.
- **Vehículo abandonado:** sigue ocupando espacio y al retirarlo se cobra el tope diario por cada día calendario.
- **Turnos de caja:** Mañana 6:00-14:00, Tarde 14:00-22:00, Noche 22:00-6:00 (día siguiente). La caja solo cuenta los pagos en efectivo.
- **Consulta del cliente:** se identifica solo con su documento (sin clave), como una consulta informativa.

## 3. Arquitectura

El sistema tiene tres capas, cada una en su propio proyecto. Las dependencias van solo hacia abajo y las capas se comunican por interfaces.

```mermaid
flowchart TB
    subgraph P["Presentación"]
        F["Front web (HTML + CSS + JavaScript)<br/>wwwroot"]
        A["API REST - Parqueadero.Api<br/>Controladores · DTOs · Filtro de roles · Middleware de excepciones"]
    end
    subgraph N["Negocio - Parqueadero.Negocio"]
        IS["IParqueaderoServicio / IAutenticacionServicio"]
        S["ParqueaderoServicio / AutenticacionServicio"]
        M["Parqueadero (motor de reglas) + GeneradorReportes<br/>Modelos del dominio"]
        IR["IRepositorio... (contratos)"]
    end
    subgraph D["Datos - Parqueadero.Datos"]
        R["Repositorios SQLite<br/>(consultas parametrizadas)"]
    end
    DB[("SQLite<br/>parqueadero.db")]

    F -->|"HTTP + JSON + token"| A
    A -->|"usa la interfaz"| IS
    IS -.->|"implementa"| S
    S --> M
    S -->|"usa las interfaces"| IR
    R -.->|"implementa"| IR
    R --> DB
```

| Capa | Proyecto | Responsabilidad |
|---|---|---|
| Presentación | `Parqueadero.Api` (+ `wwwroot`) | Recibir peticiones HTTP, validar la forma de los datos, verificar el rol, convertir a DTOs y traducir excepciones a códigos HTTP. **No tiene lógica de negocio.** |
| Negocio | `Parqueadero.Negocio` | Modelo del dominio, reglas, cálculos, reportes y excepciones propias. Define los contratos de repositorio. |
| Datos | `Parqueadero.Datos` | Guardar y leer en SQLite con repositorios. Implementa los contratos del negocio. |

El negocio **define** las interfaces (`IRepositorioZonas`, etc.) y los datos las **implementan**, de modo que el negocio no depende de SQLite. La API solo conoce `IParqueaderoServicio` e `IAutenticacionServicio`; el ensamblado de todas las piezas ocurre en `Program.cs` (inyección de dependencias).

**Flujo de una operación** (ingreso de un vehículo): el front hace `POST /api/tiquetes/ingreso` con el token de sesión → el filtro `[Autorizar]` verifica que el rol sea operario o administrador → `TiquetesController` → `IParqueaderoServicio.RegistrarIngreso` → `Parqueadero` valida las reglas y crea el `Tiquete` → `IRepositorioTiquetes.Guardar` → SQLite. Si una regla falla, el negocio lanza una excepción propia y el middleware la convierte en la respuesta HTTP. Si el rechazo fue por falta de cupo, además se guarda para el reporte de ampliación.

## 4. Diagrama de clases final

### 4.1 Dominio

```mermaid
classDiagram
    class Usuario {
        <<abstract>>
        +string Documento
        +string Nombre
        +string Telefono
        +TipoUsuario TipoUsuario
        +bool PuedeTenerSuscripcion
        +bool SoloUnVehiculoAdentro
        +CubreHorarioDeCupo(DateTime hora)* bool
        +FactorTarifa() decimal
        +TieneCupoGarantizado(DateTime hora) bool
        +FactorPorHora(DateTime hora) decimal
        +TarifaMensual(Vehiculo v) decimal
        +AgregarVehiculo(Vehiculo v)
        +Crear(...)$ Usuario
    }
    class UsuarioOcasional
    class UsuarioMensualista
    class UsuarioResidente
    Usuario <|-- UsuarioOcasional
    Usuario <|-- UsuarioMensualista
    Usuario <|-- UsuarioResidente

    class Vehiculo {
        <<abstract>>
        +string Placa
        +bool TieneCondicionEspecial
        +string NombreTipo
        +TipoVehiculo Tipo
        +EspacioQueOcupa()* decimal
        +TarifaBase()* decimal
        +TopeDiario()* decimal
        +TarifaMensualBase()* decimal
        +PuedeUsar(Zona zona) bool
        +Crear(...)$ Vehiculo
    }
    class Moto
    class Automovil
    class Camioneta
    Vehiculo <|-- Moto
    Vehiculo <|-- Automovil
    Vehiculo <|-- Camioneta

    class Zona {
        +string Nombre
        +int Nivel
        +decimal Capacidad
        +bool RestriccionAltura
        +bool EsZonaMotos
        +EspacioOcupado() decimal
        +PuestosReservados(DateTime hora) decimal
        +EspacioDisponible(DateTime hora) decimal
        +TieneEspacioPara(Vehiculo v, DateTime hora) bool
    }
    class Tiquete {
        +string CodigoId
        +DateTime HoraIngreso
        +DateTime? HoraSalida
        +decimal ValorCalculado
        +EstadoTiquete Estado
        +string MotivoAnulacion
        +bool EstaAdentro
        +CalcularValor() decimal
        +Cerrar(...) decimal
        +CerrarSinTiquete(...) decimal
        +Anular(string motivo)
        +DebeMarcarseAbandonado(DateTime ahora) bool
        +MarcarAbandonado()
    }
    class Suscripcion {
        +DateTime FechaInicio
        +DateTime FechaFin
        +bool CupoGarantizado
        +EstadoSuscripcion Estado
        +EstaVigente(DateTime hoy) bool
        +ReservaEspacio(DateTime hora) decimal
        +CalcularProrrateo() decimal
        +Suspender()
        +Reactivar()
        +Cancelar()
    }

    Usuario "1" --> "0..*" Vehiculo : tiene
    Usuario "1" --> "0..1" Suscripcion : titular de
    Suscripcion "0..*" --> "1" Zona : reserva cupo en
    Tiquete "0..*" --> "1" Vehiculo : de
    Tiquete "0..*" --> "1" Zona : en

    class Restriccion {
        +string Placa
        +string Motivo
        +bool Resuelta
        +Resolver()
    }
    class SalidaSinRegistro {
        +string Placa
        +decimal Valor
        +string DocumentoRetira
    }
    class RechazoCupo {
        +string Placa
        +string Zona
        +DateTime Fecha
    }
    class CierreCaja {
        +string Cajero
        +Turno Turno
        +decimal ValorEsperado
        +decimal ValorDeclarado
        +decimal Diferencia
        +Ventana(Turno t, DateTime f)$
    }
    class RegistroAuditoria {
        +string Actor
        +string Accion
        +string Detalle
    }
    class CuentaPersonal {
        +string NombreUsuario
        +Rol Rol
        +VerificarClave(string clave) bool
    }
```

Enumeraciones: `TipoUsuario` (Ocasional, Mensualista, Residente), `TipoVehiculo` (Moto, Automovil, Camioneta), `EstadoTiquete` (Abierto, Cerrado, CerradoSinTiquete, Anulado, Abandonado), `EstadoSuscripcion` (Vigente, PorVencer, Vencida, Suspendida, Cancelada), `Rol` (Operario, Cajero, Administrador) y `Turno` (Manana, Tarde, Noche).

### 4.2 Servicios, contratos y datos

```mermaid
classDiagram
    class IGeneradorCodigos {
        <<interface>>
        +SiguienteCodigoTiquete() string
    }
    class GeneradorConsecutivo {
        <<Singleton>>
        +Instancia GeneradorConsecutivo
        +SiguienteCodigoTiquete() string
        +ContinuarDesde(long ultimo)
    }
    IGeneradorCodigos <|.. GeneradorConsecutivo

    class Parqueadero {
        +RegistrarIngreso(...) Tiquete
        +RegistrarSalida(...) decimal
        +RegistrarSalidaSinTiquete(...) decimal
        +RevisarAbandonados(DateTime ahora) List
        +AnularTiquete(string codigo, string motivo) Tiquete
        +RegistrarRestriccion(...) Restriccion
        +CerrarCaja(...) CierreCaja
    }
    Parqueadero --> IGeneradorCodigos : usa
    class GeneradorReportes {
        <<static>>
        +OcupacionPromedio(...)
        +IngresosDiarios(...)
        +SuscripcionesPorVencer(...)
        +SinTiquete(...)
        +PermanenciaMayorA(...)
        +DiferenciasDeCaja(...)
        +Rechazos(...)
    }

    class IParqueaderoServicio {
        <<interface>>
    }
    class ParqueaderoServicio
    IParqueaderoServicio <|.. ParqueaderoServicio
    ParqueaderoServicio --> Parqueadero : motor de reglas
    ParqueaderoServicio ..> GeneradorReportes

    class IAutenticacionServicio {
        <<interface>>
    }
    class AutenticacionServicio
    IAutenticacionServicio <|.. AutenticacionServicio

    class IRepositorio {
        <<interface>>
        Zonas · Usuarios · Vehiculos · Suscripciones · Tiquetes
        Restricciones · SalidasSinRegistro · Rechazos
        CierresCaja · Auditoria · Personal
    }
    ParqueaderoServicio --> IRepositorio
    AutenticacionServicio --> IRepositorio
    class RepositorioSqlite {
        <<abstract>>
        #Consultar(accion) T
        #Ejecutar(accion)
    }
    class RepositoriosConcretos {
        11 repositorios SQLite
    }
    IRepositorio <|.. RepositoriosConcretos
    RepositorioSqlite <|-- RepositoriosConcretos
```

### Herencia, polimorfismo y composición

- **Vehiculo** (IS-A): `Moto`, `Automovil` y `Camioneta` redefinen espacio, tarifas, tope y la zona que pueden usar. `Tiquete.CalcularValor()` llama a `Vehiculo.TarifaBase()` y `TopeDiario()` sin preguntar por el tipo. Incluso la lista de tarifas que se muestra a los clientes se arma preguntándole a cada vehículo.
- **Usuario** (IS-A): cada subclase define su límite de vehículos, su horario de cupo y sus factores. No hay `switch` por tipo; los únicos están en los métodos fábrica `Usuario.Crear` y `Vehiculo.Crear`, que se usan solo al crear.
- **Repositorios** (IS-A): los once repositorios heredan de `RepositorioSqlite`, que maneja la conexión y los errores una sola vez.
- **Composición (HAS-A):** `Suscripcion` y `Tiquete` no heredan de nada; un usuario *tiene* una suscripción y un tiquete *tiene* un vehículo y una zona. Heredar ahí sería un error: una suscripción no *es* un usuario.

## 5. Casos de uso

```mermaid
flowchart LR
    Cl(["Usuario (cliente)"])
    Op(["Operario"])
    Ca(["Cajero"])
    Ad(["Administrador"])

    CU1(["CU1 Consultar ocupación"])
    CU2(["CU2 Consultar tarifas y su suscripción"])
    CU3(["CU3 Registrar ingreso"])
    CU4(["CU4 Registrar usuario y vehículo"])
    CU5(["CU5 Reportar novedad"])
    CU6(["CU6 Registrar salida y cobrar"])
    CU7(["CU7 Aplicar tiquete perdido"])
    CU8(["CU8 Cerrar caja del turno"])
    CU9(["CU9 Gestionar suscripciones"])
    CU10(["CU10 Anular tiquete y autorizar carga manual"])
    CU11(["CU11 Gestionar lista de restricción"])
    CU12(["CU12 Revisar vehículos abandonados"])
    CU13(["CU13 Consultar reportes y auditoría"])

    Cl --- CU1
    Cl --- CU2
    Op --- CU3
    Op --- CU4
    Op --- CU5
    Ca --- CU6
    Ca --- CU7
    Ca --- CU8
    Ca --- CU5
    Ad --- CU9
    Ad --- CU10
    Ad --- CU11
    Ad --- CU12
    Ad --- CU13
```

El administrador puede hacer además todo lo del operario y el cajero ("todo lo anterior" del documento de dominio).

| Caso de uso | Reglas que aplica | Resultados posibles |
|---|---|---|
| CU3 Registrar ingreso | Placa registrada, sin tiquete abierto ni abandonado, no está en la lista de restricción, suscripción no suspendida, un solo vehículo del residente adentro, zona permitida para el tipo de vehículo, espacio suficiente | Tiquete creado · 404 · 409 · 403 · 422 |
| CU6 Registrar salida | 10 minutos gratis, fracciones de 15 min, recargo nocturno 25 %, tope diario, factor del usuario | Valor a cobrar · 404 |
| CU7 Tiquete perdido | Tiempo real + multa de $10.000; sin registro: tarifa máxima diaria + multa y registro en auditoría; exige documento de quien retira | Valor a cobrar · 400 · 404 |
| CU8 Cerrar caja | Compara el efectivo esperado del turno con el declarado; un cierre por cajero y turno | Diferencia · 409 |
| CU9 Suscripción | Fecha a fecha, prorrateo si se contrata después del día 20, tarifa mensual por vehículo y usuario | Suscripción creada · 400 · 404 |
| CU10 Anular tiquete | Solo tiquetes abiertos, con motivo obligatorio; libera el espacio y queda en auditoría | Tiquete anulado · 400 · 404 · 409 |
| CU12 Abandonados | Más de 72 horas adentro: se marca Abandonado, sigue ocupando espacio y cobrando tarifa diaria | Lista de tiquetes marcados |

## 6. API REST

Base: `http://localhost:5080`. Todas las rutas devuelven JSON y las enumeraciones viajan como texto. Las rutas protegidas exigen el encabezado `Authorization: Bearer <token>`, que entrega `POST /api/sesion/iniciar`.

**Roles:** 🌐 público · O operario · C cajero · A administrador (el administrador también puede lo de O y C).

| Rol | Método | Ruta | Entrada | Salida (éxito) | Errores |
|---|---|---|---|---|---|
| 🌐 | POST | `/api/sesion/iniciar` | `{ nombreUsuario, clave }` | 200: `{ token, nombreUsuario, nombreCompleto, rol, expira }` | 400, 401 |
| todos | POST | `/api/sesion/cerrar` | — | 204 | — |
| con sesión | GET | `/api/sesion/actual` | — | 200: sesión | 401 |
| 🌐 | GET | `/api/zonas` | — | 200: lista de `ZonaDto` (ocupado, reservado, disponible...) | 500 |
| 🌐 | GET | `/api/tarifas` | — | 200: tarifas por hora, tope y mensual por tipo de vehículo | 500 |
| 🌐 | GET | `/api/consulta/{documento}` | — | 200: usuario, suscripción e historial | 404 |
| O, C | GET | `/api/usuarios` | — | 200: lista de `UsuarioDto` | 401, 403 |
| O | POST | `/api/usuarios` | `{ documento, nombre, telefono, tipoUsuario }` | 201: `UsuarioDto` | 400, 401, 403, 409 |
| O, C | GET | `/api/vehiculos` | — | 200: lista de `VehiculoDto` | 401, 403 |
| O | POST | `/api/vehiculos` | `{ placa, tipoVehiculo, documentoPropietario }` | 201: `VehiculoDto` | 400, 404, 409, 422 |
| A | GET | `/api/suscripciones` | — | 200: lista de `SuscripcionDto` | 401, 403 |
| A | POST | `/api/suscripciones` | `{ documentoTitular, zona, fechaInicio }` | 201: `SuscripcionDto` | 400, 404 |
| A | PUT | `/api/suscripciones/{documento}/suspender` | — | 200 | 404, 409 |
| A | PUT | `/api/suscripciones/{documento}/reactivar` | — | 200 | 404 |
| A | PUT | `/api/suscripciones/{documento}/cancelar` | — | 200 | 404 |
| O, C | GET | `/api/tiquetes?abiertos=true` | — | 200: vehículos adentro (abiertos y abandonados) | 401, 403 |
| O | POST | `/api/tiquetes/ingreso` | `{ placa, zona }` (el operario sale de la sesión) | 201: `TiqueteDto` | 400, 403, 404, 409, 422 |
| C | POST | `/api/tiquetes/salida` | `{ placa, formaPago, documentoRetira, tiquetePerdido }` (el cajero sale de la sesión) | 200: `{ valor, sinRegistroDeIngreso, tiquete }` | 400, 404 |
| A | PUT | `/api/tiquetes/{codigo}/anular` | `{ motivo }` | 200: `TiqueteDto` | 400, 404, 409 |
| A | POST | `/api/tiquetes/ingreso-manual` | `{ placa, zona, operario, horaIngreso }` | 201: `TiqueteDto` | 400, 403, 404, 409, 422 |
| A | POST | `/api/tiquetes/abandonados/revisar` | — | 200: `{ marcados, tiquetes }` | 401, 403 |
| O | GET | `/api/restricciones` | — | 200: lista | 401, 403 |
| A | POST | `/api/restricciones` | `{ placa, motivo }` | 201 | 400, 409 |
| A | PUT | `/api/restricciones/{placa}/resolver` | — | 200 | 404 |
| O, C | POST | `/api/novedades` | `{ placa?, detalle }` | 201: registro de auditoría | 400 |
| C | POST | `/api/cajas/cierre` | `{ fecha, turno, valorDeclarado, cajero? }` | 201: `CierreCajaDto` | 400, 409 |
| A | GET | `/api/auditoria?maximo=100` | — | 200: últimas acciones | 401, 403 |
| A | GET | `/api/reportes/ocupacion-promedio?desde=&hasta=` | fechas | 200: promedio por zona y franja | 400 |
| A | GET | `/api/reportes/ingresos-diarios?dia=` | fecha | 200: total y filas por vehículo y usuario | — |
| A | GET | `/api/reportes/suscripciones-por-vencer?dias=10` | días | 200: lista | 400 |
| A | GET | `/api/reportes/sin-tiquete?anio=&mes=` | año y mes | 200: cantidad, valor y detalle | 400 |
| A | GET | `/api/reportes/permanencia?horas=24` | horas | 200: lista de tiquetes | 400 |
| A | GET | `/api/reportes/diferencias-caja?desde=&hasta=` | fechas | 200: cierres con su diferencia | 400 |
| A | GET | `/api/reportes/rechazos?desde=&hasta=` | fechas | 200: total y filas por zona y vehículo | 400 |

**Formato de error:** `{ "codigo": "SinCupo", "mensaje": "La zona Nivel 2 no tiene espacio disponible para este vehículo." }`

| Excepción del negocio | HTTP | Código |
|---|---|---|
| `NoAutenticadoException` | 401 | NoAutenticado |
| `AccesoDenegadoException` | 403 | AccesoDenegado |
| `PlacaRestringidaException` | 403 | PlacaRestringida |
| `SuscripcionSuspendidaException` | 403 | SuscripcionSuspendida |
| `NoEncontradoException` | 404 | NoEncontrado |
| `RegistroDuplicadoException` | 409 | RegistroDuplicado |
| `SinCupoException` | 409 | SinCupo |
| `VehiculoYaDentroException` | 409 | VehiculoYaDentro |
| `InvalidOperationException` (el estado no permite la operación) | 409 | OperacionNoPermitida |
| `ZonaNoPermitidaException` | 422 | ZonaNoPermitida |
| `LimiteVehiculosException` | 422 | LimiteVehiculos |
| `ArgumentException` (datos inválidos) | 400 | DatosInvalidos |
| `PersistenciaException` (falla de SQLite) | 500 | ErrorDeDatos |

## 7. Seguridad y roles

- Las claves nunca se guardan: se almacena un hash PBKDF2-SHA256 (100.000 iteraciones) con una sal aleatoria por cuenta, y se comparan en tiempo constante.
- Usuario inexistente y clave incorrecta devuelven el mismo mensaje.
- La sesión es un token aleatorio de 256 bits que vence a las 8 horas y se guarda en memoria del servidor.
- El filtro `[Autorizar(...)]` verifica el rol en **cada** petición; el front solo oculta opciones por comodidad.
- El operario y el cajero registrados en un tiquete salen de la sesión, no de un campo que se pueda escribir.
- Cuentas de demostración (se crean con la base vacía): `admin / Admin123*`, `operario1 / Operario123*`, `cajero1 / Cajero123*`. Se desactivan con `"CrearCuentasDePrueba": false` en `appsettings.json`; en un entorno real habría que cambiarlas.

## 8. Persistencia

Base SQLite en `src/Parqueadero.Api/datos/parqueadero.db` (se crea sola). Tablas: `Zonas`, `Usuarios`, `Vehiculos`, `Suscripciones`, `Tiquetes`, `Restricciones`, `SalidasSinRegistro`, `Rechazos`, `CierresCaja`, `Auditoria` y `Personal`, con llaves primarias y referencias entre ellas.

- Todas las consultas usan **parámetros** (`$nombre`, `$placa`...); nunca se concatena texto en el SQL.
- Cada repositorio abre la conexión, ejecuta, traduce `SqliteException` a `PersistenciaException` y cierra la conexión en `finally`.
- Al arrancar, el servicio reconstruye los objetos del dominio desde la base. Si un guardado falla, vuelve a cargar lo guardado para que la memoria no quede distinta de la base.
- Una base creada con una versión anterior se actualiza sola (se agrega la columna `MotivoAnulacion`).
- La primera vez (base vacía) se cargan datos de prueba: 4 zonas, 3 usuarios, 6 vehículos y 2 suscripciones. Se desactiva con `"CargarDatosDePrueba": false`.

## 9. Patrón de diseño: Singleton (`GeneradorConsecutivo`)

El dominio exige un número consecutivo de tiquete que no se repita. Antes se calculaba con `Tiquetes.Count + 1`, que repite códigos si se anula o se borra un tiquete.

- Una única instancia entrega los códigos (`T-00001`, `T-00002`, ...).
- Es seguro entre hilos: `Lazy<T>` crea la instancia una sola vez e `Interlocked.Increment` incrementa de forma atómica (la API atiende varias peticiones a la vez).
- `Parqueadero` depende de `IGeneradorCodigos`, no de la clase concreta.
- Al arrancar, `ContinuarDesde(...)` retoma el último consecutivo guardado en la base.

## 10. Pruebas

`dotnet run --project tests/Parqueadero.Pruebas` ejecuta:

- Los ejemplos resueltos del documento de dominio (tarifas, tarifa mensual, espacio disponible).
- La jerarquía de usuarios y el Singleton (incluye 1000 códigos generados en paralelo sin repetirse).
- Abandono, anulación, lista de restricción, rechazos, salida sin registro, cierre de caja, los reportes y las cuentas del personal.
- La persistencia con una base SQLite temporal: lo guardado se recupera al "reiniciar" el servicio, y el inicio de sesión funciona contra la base.

## 11. Declaración de uso de IA

1. Herramientas utilizadas: Claude (Anthropic) y ChatGPT (OpenAI).

2. Uso de las herramientas: Se utilizaron como apoyo durante el desarrollo del proyecto para resolver dudas de programación orientada a objetos, revisar y comprender fragmentos de código, identificar posibles errores y recibir sugerencias para mejorar la implementación de las clases y las reglas del negocio. También se utilizaron como apoyo en la elaboración de documentación y en el diseño inicial de la interfaz web.

3. Participación del equipo: Los integrantes del equipo revisaron las sugerencias proporcionadas por estas herramientas, realizaron ajustes según los requerimientos del documento de dominio y efectuaron pruebas para comprobar el funcionamiento del sistema. Las decisiones finales de diseño, implementación y validación corresponden al equipo de trabajo.
