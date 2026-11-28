# Manual de usuario · Parqueadero con Zonas y Suscripciones

## Cómo abrir el sistema

1. Inicie la API (ver `README.md`): `dotnet run --project src/Parqueadero.Api`.
2. Abra el navegador en **http://localhost:5080**.

Si algo falla, aparece un mensaje en rojo debajo del menú; si sale bien, aparece en verde.

## Quién puede hacer qué

| Rol | Cómo entra | Pantallas |
|---|---|---|
| Cliente | Sin clave | Ocupación y Consulta de usuarios |
| Operario | Inicia sesión | Anteriores + Ingreso y salida (registra ingresos) + Usuarios y vehículos |
| Cajero | Inicia sesión | Anteriores + Ingreso y salida (registra salidas) + Caja |
| Administrador | Inicia sesión | Todas, incluidas Suscripciones, Administración y Reportes |

Cuentas de demostración: `admin / Admin123*`, `operario1 / Operario123*`, `cajero1 / Cajero123*`.

El menú solo muestra las pantallas que su rol puede usar.

---

## 1. Ocupación (todos)

Muestra, para cada zona, cuánto espacio hay **disponible para usuarios ocasionales** en este momento. Ese valor descuenta los puestos ocupados y los reservados por mensualistas y residentes que no están adentro.

![Pantalla de ocupación por zona](capturas/01-ocupacion.png)

- **Actualizar:** vuelve a consultar los datos.
- La columna **Uso** muestra qué porcentaje de la zona está ocupado o reservado.
- Una camioneta ocupa 1,5 puestos, por eso los números pueden tener medio puesto.

## 2. Consulta de usuarios (todos)

![Pantalla de consulta de usuarios](capturas/02-consulta.png)

- La tabla de **Tarifas** muestra el valor por hora, el tope diario y la tarifa mensual de cada tipo de vehículo.
- Para ver su suscripción, escriba su **número de documento** y pulse **Consultar**: verá su estado, su vigencia y el historial de sus ingresos.

## 3. Iniciar sesión (personal)

![Pantalla de inicio de sesión](capturas/03-login.png)

Pulse **Iniciar sesión** (arriba a la derecha), escriba su usuario y su clave. Arriba aparece su nombre y su rol. Para salir pulse **Cerrar sesión**; la sesión también termina sola a las 8 horas.

## 4. Ingreso y salida (operario y cajero)

![Pantalla de ingreso y salida](capturas/04-ingreso-salida.png)

**Registrar ingreso** (operario)

1. Escriba la **placa** (el vehículo debe estar registrado) y elija la **zona**. Las motos solo pueden usar la zona de motos; las camionetas no pueden entrar al nivel 3.
2. Pulse **Registrar ingreso**. El sistema muestra el número de tiquete. El operario queda registrado automáticamente con su sesión.

**Registrar salida** (cajero)

1. Escriba la **placa** y la **forma de pago**, y pulse **Registrar salida**. El sistema muestra el **valor a cobrar**.
2. Si el cliente perdió el tiquete, marque **Tiquete perdido** y escriba el **documento de quien retira el vehículo** (obligatorio). El valor incluye una multa de $10.000. Si el vehículo no tenía registro de ingreso, se cobra la tarifa máxima diaria más la multa y queda en la auditoría.

**Reportar novedad** (operario y cajero): describa lo que ocurrió (por ejemplo, un daño en un vehículo). Si el vehículo está adentro, la novedad queda vinculada a su tiquete.

La tabla **Vehículos adentro** lista los tiquetes abiertos y abandonados con el valor acumulado hasta el momento.

## 5. Usuarios y vehículos (operario)

![Pantalla de usuarios y vehículos](capturas/05-usuarios-vehiculos.png)

**Registrar usuario:** documento, nombre, teléfono y tipo (Ocasional, Mensualista o Residente).

**Registrar vehículo:** placa, tipo (Automóvil, Moto o Camioneta) y documento del propietario. Un mensualista solo puede tener 1 vehículo y un residente hasta 2 (solo uno puede estar adentro a la vez).

## 6. Suscripciones (administrador)

![Pantalla de suscripciones](capturas/06-suscripciones.png)

**Nueva suscripción o renovación:** escriba el **documento del titular** (mensualista o residente ya registrado), elija la **zona** y la **fecha de inicio**. Dura de fecha a fecha: quien contrata el 15 paga hasta el 14 del mes siguiente. Si se contrata después del día 20, el primer periodo se cobra proporcional.

**Lista de suscripciones:** muestra el estado (Vigente, Por vencer, Vencida, Suspendida o Cancelada) y los botones **Suspender** (el vehículo no podrá ingresar), **Reactivar** y **Cancelar** (libera el cupo reservado; pide confirmación).

## 7. Caja (cajero)

![Pantalla de cierre de caja](capturas/07-caja.png)

Al terminar el turno, elija la **fecha**, el **turno** (mañana, tarde o noche), escriba el **efectivo que tiene** y pulse **Cerrar caja**. El sistema muestra cuánto efectivo esperaba, cuánto declaró y si sobra o falta dinero. Solo se puede cerrar una vez la caja de cada turno.

## 8. Administración (administrador)

![Pantalla de administración](capturas/08-administracion.png)

- **Anular tiquete:** escriba el código (por ejemplo `T-00012`) y el motivo. Solo se pueden anular tiquetes abiertos; se libera el espacio y queda en auditoría.
- **Autorizar carga manual:** para ingresos anotados en papel durante una falla del sistema. Indique placa, zona, el operario que lo anotó y la **hora real** de ingreso.
- **Lista de restricción:** agregue una placa con antecedente; no podrá ingresar hasta que pulse **Resolver** en la tabla.
- **Revisar vehículos abandonados:** marca los vehículos con más de 72 horas adentro. Siguen ocupando espacio y acumulando la tarifa diaria hasta que los retiren. También se revisa solo al arrancar el sistema.
- **Auditoría:** muestra las últimas 100 acciones sensibles (anulaciones, abandonos, cargas manuales, restricciones, tiquetes perdidos, novedades y cierres de caja) con quién las hizo.

## 9. Reportes (administrador)

![Pantalla de reportes](capturas/09-reportes.png)

Cada tarjeta es un reporte: elija los parámetros y pulse **Generar**.

1. Ocupación promedio por zona y franja horaria.
2. Ingresos diarios por tipo de vehículo y de usuario.
3. Suscripciones por vencer en los próximos días.
4. Tiquetes cerrados sin tiquete en el mes y su valor.
5. Vehículos con permanencia superior a un número de horas.
6. Diferencias de caja por cajero y por turno.
7. Rechazos por falta de cupo, para evaluar una ampliación.

---

## Mensajes frecuentes

| Mensaje | Qué significa |
|---|---|
| La zona … no tiene espacio disponible para este vehículo | No cabe el vehículo en esa zona; pruebe con otra. |
| El vehículo ya tiene un tiquete abierto | Ya registró su ingreso y no ha salido. |
| La suscripción está suspendida: el vehículo no puede ingresar | Un administrador debe reactivar la suscripción. |
| La placa está en la lista de restricción… | Un administrador debe resolver la restricción. |
| Un vehículo tipo … no puede usar la zona … | Motos solo en la zona de motos; camionetas no al nivel 3. |
| Su rol no tiene permiso para esta operación | Esa acción es de otro rol. |
| Su sesión terminó. Inicie sesión de nuevo | La sesión venció o se cerró. |
| No se pudo conectar con el servidor | La API no está en ejecución. |
