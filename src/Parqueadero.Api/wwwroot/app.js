'use strict';

// Front del parqueadero. Solo presenta datos y valida la FORMA de los formularios.
// Todas las reglas (tarifas, cupos, restricciones, permisos) las resuelve la API.
// Ocultar opciones según el rol es solo comodidad: la API vuelve a validar cada petición.

const formatoMoneda = new Intl.NumberFormat('es-CO', { style: 'currency', currency: 'COP', maximumFractionDigits: 0 });
const formatoFechaHora = new Intl.DateTimeFormat('es-CO', { dateStyle: 'short', timeStyle: 'short' });
const formatoFecha = new Intl.DateTimeFormat('es-CO', { dateStyle: 'medium' });

const NOMBRES_VEHICULO = { Moto: 'Moto', Automovil: 'Automóvil', Camioneta: 'Camioneta' };
const NOMBRES_TURNO = { Manana: 'Mañana', Tarde: 'Tarde', Noche: 'Noche' };
const ESTADOS_SUSCRIPCION = {
  Vigente: ['Vigente', 'bueno'], PorVencer: ['Por vencer', 'alerta'], Vencida: ['Vencida', 'malo'],
  Suspendida: ['Suspendida', 'malo'], Cancelada: ['Cancelada', 'malo']
};
const ESTADOS_TIQUETE = {
  Abierto: ['Abierto', 'bueno'], Cerrado: ['Cerrado', ''], CerradoSinTiquete: ['Cerrado sin tiquete', 'alerta'],
  Anulado: ['Anulado', 'malo'], Abandonado: ['Abandonado', 'malo']
};

// Roles que pueden ver cada pantalla (null = pública).
const TODOS = ['Operario', 'Cajero', 'Administrador'];
const VISTAS = {
  ocupacion: { titulo: 'Ocupación', roles: null, cargar: cargarZonas },
  consulta: { titulo: 'Consulta de usuarios', roles: null, cargar: cargarTarifas },
  login: { titulo: 'Iniciar sesión', roles: null, cargar: () => {}, oculta: true },
  movimientos: { titulo: 'Ingreso y salida', roles: TODOS, cargar: cargarMovimientos },
  registro: { titulo: 'Usuarios y vehículos', roles: ['Operario', 'Administrador'], cargar: cargarUsuarios },
  suscripciones: { titulo: 'Suscripciones', roles: ['Administrador'], cargar: cargarSuscripciones },
  caja: { titulo: 'Caja', roles: ['Cajero', 'Administrador'], cargar: () => {} },
  administracion: { titulo: 'Administración', roles: ['Administrador'], cargar: cargarAdministracion },
  reportes: { titulo: 'Reportes', roles: ['Administrador'], cargar: construirReportes }
};

const $ = (selector) => document.querySelector(selector);

function esc(valor) {
  return String(valor ?? '').replace(/[&<>"']/g,
    (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
}

function fechaHora(texto) { return texto ? formatoFechaHora.format(new Date(texto)) : '—'; }
function soloFecha(texto) { return texto ? formatoFecha.format(new Date(texto)) : '—'; }
function dinero(valor) { return valor == null ? '—' : formatoMoneda.format(valor); }

function hoyLocal() {
  const d = new Date();
  const dos = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${dos(d.getMonth() + 1)}-${dos(d.getDate())}`;
}

function etiqueta(texto, clase) { return `<span class="etiqueta ${clase || ''}">${esc(texto)}</span>`; }

// Tabla genérica. Cada columna: { titulo, valor(fila), num?, html?, cab? }.
// Si html es verdadero, valor() debe devolver HTML ya escapado.
function tabla(columnas, filas, titulo) {
  const encabezado = columnas.map((c) => `<th scope="col"${c.num ? ' class="numero"' : ''}>${esc(c.titulo)}</th>`).join('');
  const cuerpo = filas.map((fila) => '<tr>' + columnas.map((c) => {
    const celda = c.html ? c.valor(fila) : esc(c.valor(fila));
    return c.cab ? `<th scope="row">${celda}</th>` : `<td${c.num ? ' class="numero"' : ''}>${celda}</td>`;
  }).join('') + '</tr>').join('');
  return `<div class="tabla-contenedor"><table><caption class="solo-lectores">${esc(titulo || '')}</caption>`
    + `<thead><tr>${encabezado}</tr></thead><tbody>${cuerpo}</tbody></table></div>`;
}

// ---------- Sesión ----------

function sesionActual() {
  try { return JSON.parse(sessionStorage.getItem('parqueadero.sesion')); } catch { return null; }
}
function guardarSesion(sesion) { sessionStorage.setItem('parqueadero.sesion', JSON.stringify(sesion)); }
function borrarSesion() { sessionStorage.removeItem('parqueadero.sesion'); }
function rolActual() { const s = sesionActual(); return s ? s.rol : null; }
function tieneAcceso(roles) { return roles === null || (rolActual() !== null && roles.includes(rolActual())); }

function dibujarMenu() {
  $('#menu').innerHTML = Object.entries(VISTAS)
    .filter(([, v]) => !v.oculta && tieneAcceso(v.roles))
    .map(([id, v]) => `<a href="#/${id}" data-vista="${id}">${esc(v.titulo)}</a>`).join('');

  const sesion = sesionActual();
  $('#sesion-info').innerHTML = sesion
    ? `<span>${esc(sesion.nombreCompleto)} · ${esc(sesion.rol)}</span><button type="button" id="cerrar-sesion">Cerrar sesión</button>`
    : '<a href="#/login" class="enlace-sesion">Iniciar sesión</a>';

  for (const elemento of document.querySelectorAll('[data-roles]')) {
    const roles = elemento.dataset.roles.split(' ');
    elemento.hidden = !(rolActual() && roles.includes(rolActual()));
  }

  const boton = $('#cerrar-sesion');
  if (boton) boton.addEventListener('click', cerrarSesion);
}

async function cerrarSesion() {
  try { await api('/sesion/cerrar', { method: 'POST' }); } catch { /* se cierra igual en el navegador */ }
  borrarSesion();
  dibujarMenu();
  location.hash = '#/ocupacion';
  avisar('Sesión cerrada.', 'ok');
}

// ---------- Comunicación con la API ----------

async function api(ruta, opciones = {}) {
  const cabeceras = { 'Content-Type': 'application/json' };
  const sesion = sesionActual();
  if (sesion) cabeceras['Authorization'] = 'Bearer ' + sesion.token;

  let respuesta;
  try {
    respuesta = await fetch('/api' + ruta, { ...opciones, headers: cabeceras });
  } catch {
    throw new Error('No se pudo conectar con el servidor. Verifique que la API esté en ejecución.');
  }

  let datos = null;
  const texto = await respuesta.text();
  if (texto) {
    try { datos = JSON.parse(texto); } catch { datos = null; }
  }

  if (!respuesta.ok) {
    if (respuesta.status === 401 && sesion) {
      borrarSesion();
      dibujarMenu();
      location.hash = '#/login';
      throw new Error('Su sesión terminó. Inicie sesión de nuevo.');
    }
    throw new Error((datos && (datos.mensaje || datos.title)) || `Error ${respuesta.status} del servidor.`);
  }
  return datos;
}

function enviarJson(metodo, cuerpo) {
  return { method: metodo, body: JSON.stringify(cuerpo) };
}

// ---------- Avisos y validación de forma ----------

let temporizadorAviso = null;

function avisar(mensaje, tipo) {
  const aviso = $('#aviso');
  aviso.textContent = mensaje;
  aviso.className = 'aviso ' + tipo;
  aviso.setAttribute('role', tipo === 'error' ? 'alert' : 'status');
  aviso.hidden = false;
  clearTimeout(temporizadorAviso);
  temporizadorAviso = setTimeout(() => { aviso.hidden = true; }, 9000);
}

function estadoDe(idElemento, mensaje, esError = false) {
  const elemento = $(idElemento);
  elemento.textContent = mensaje;
  elemento.className = 'estado' + (esError ? ' error' : '');
}

function validarFormulario(formulario) {
  let primerInvalido = null;
  for (const campo of formulario.querySelectorAll('input, select')) {
    const oculto = campo.closest('[hidden]') !== null;
    const vacio = campo.required && !oculto && campo.value.trim() === '';
    campo.setAttribute('aria-invalid', vacio ? 'true' : 'false');
    if (vacio && !primerInvalido) primerInvalido = campo;
  }
  if (primerInvalido) {
    primerInvalido.focus();
    avisar('Complete los campos obligatorios.', 'error');
    return false;
  }
  return true;
}

async function enviarFormulario(evento, accion) {
  evento.preventDefault();
  const formulario = evento.target;
  if (!validarFormulario(formulario)) return;

  const boton = formulario.querySelector('button[type="submit"]');
  boton.disabled = true;
  try {
    await accion(formulario);
  } catch (error) {
    avisar(error.message, 'error');
  } finally {
    boton.disabled = false;
  }
}

function alEnviar(selector, accion) {
  $(selector).addEventListener('submit', (e) => enviarFormulario(e, accion));
}

// ---------- Ocupación ----------

async function cargarZonas() {
  estadoDe('#zonas-estado', 'Cargando zonas…');
  $('#tabla-zonas').hidden = true;
  try {
    const zonas = await api('/zonas');
    if (zonas.length === 0) {
      estadoDe('#zonas-estado', 'No hay zonas registradas.');
      return;
    }
    $('#tabla-zonas tbody').innerHTML = zonas.map((z) => {
      const uso = z.capacidad > 0 ? Math.min(100, Math.round(((z.ocupado + z.reservado) / z.capacidad) * 100)) : 0;
      return `<tr>
        <th scope="row">${esc(z.nombre)}${z.restriccionAltura ? ' ' + etiqueta('Altura restringida', 'alerta') : ''}</th>
        <td>${z.nivel}</td><td>${z.capacidad}</td><td>${z.ocupado}</td><td>${z.reservado}</td>
        <td><strong>${z.disponible}</strong></td>
        <td><progress max="100" value="${uso}" aria-label="Uso de ${esc(z.nombre)}">${uso}%</progress> ${uso}%</td>
      </tr>`;
    }).join('');
    $('#tabla-zonas').hidden = false;
    estadoDe('#zonas-estado', `${zonas.length} zona(s). Actualizado ${formatoFechaHora.format(new Date())}.`);
  } catch (error) {
    estadoDe('#zonas-estado', error.message, true);
  }
}

// ---------- Consulta pública ----------

async function cargarTarifas() {
  estadoDe('#tarifas-estado', 'Cargando tarifas…');
  $('#tarifas-contenedor').innerHTML = '';
  try {
    const tarifas = await api('/tarifas');
    $('#tarifas-contenedor').innerHTML = tabla([
      { titulo: 'Vehículo', valor: (t) => t.nombre, cab: true },
      { titulo: 'Tarifa por hora', valor: (t) => dinero(t.tarifaPorHora), num: true },
      { titulo: 'Tope diario', valor: (t) => dinero(t.topeDiario), num: true },
      { titulo: 'Mensual (mensualista)', valor: (t) => dinero(t.tarifaMensual), num: true },
      { titulo: 'Mensual (residente)', valor: (t) => dinero(t.tarifaMensualResidente), num: true },
      { titulo: 'Puestos que ocupa', valor: (t) => t.espacioQueOcupa, num: true }
    ], tarifas, 'Tarifas');
    estadoDe('#tarifas-estado', 'De 10 p. m. a 6 a. m. la tarifa por hora sube 25 %. Los primeros 10 minutos son gratis.');
  } catch (error) {
    estadoDe('#tarifas-estado', error.message, true);
  }
}

function dibujarConsulta(c) {
  const u = c.usuario;
  const s = c.suscripcion;
  const [textoEstado, claseEstado] = s ? (ESTADOS_SUSCRIPCION[s.estado] || [s.estado, '']) : ['', ''];

  const datos = `<div class="resultado"><h3>${esc(u.nombre)}</h3><dl>
    <dt>Documento</dt><dd>${esc(u.documento)}</dd>
    <dt>Tipo de usuario</dt><dd>${esc(u.tipoUsuario)}</dd>
    <dt>Placas registradas</dt><dd>${u.placas.length ? u.placas.map(esc).join(', ') : '—'}</dd>
    ${s ? `<dt>Suscripción</dt><dd>${etiqueta(textoEstado, claseEstado)} en ${esc(s.zona)}, del ${soloFecha(s.fechaInicio)} al ${soloFecha(s.fechaFin)}</dd>
    <dt>Primer periodo</dt><dd>${dinero(s.valorPrimerPeriodo)}</dd>` : '<dt>Suscripción</dt><dd>No tiene suscripción.</dd>'}
  </dl></div>`;

  const historial = c.historial.length === 0
    ? '<p class="estado">Todavía no tiene ingresos registrados.</p>'
    : tabla([
      { titulo: 'Tiquete', valor: (t) => t.codigo, cab: true },
      { titulo: 'Placa', valor: (t) => t.placa },
      { titulo: 'Zona', valor: (t) => t.zona },
      { titulo: 'Ingreso', valor: (t) => fechaHora(t.horaIngreso) },
      { titulo: 'Salida', valor: (t) => fechaHora(t.horaSalida) },
      { titulo: 'Estado', valor: (t) => etiqueta((ESTADOS_TIQUETE[t.estado] || [t.estado])[0], (ESTADOS_TIQUETE[t.estado] || [])[1]), html: true },
      { titulo: 'Valor', valor: (t) => dinero(t.valor), num: true }
    ], c.historial, 'Historial de ingresos');

  $('#consulta-resultado').innerHTML = datos + '<h3>Historial de ingresos</h3>' + historial;
}

// ---------- Ingreso y salida ----------

async function llenarZonas(selector) {
  const zonas = await api('/zonas');
  $(selector).innerHTML = zonas.map((z) => `<option value="${esc(z.nombre)}">${esc(z.nombre)}</option>`).join('');
}

async function cargarTiquetes() {
  estadoDe('#tiquetes-estado', 'Cargando tiquetes…');
  $('#tabla-tiquetes').hidden = true;
  try {
    const tiquetes = await api('/tiquetes?abiertos=true');
    if (tiquetes.length === 0) {
      estadoDe('#tiquetes-estado', 'No hay vehículos adentro en este momento.');
      return;
    }
    $('#tabla-tiquetes tbody').innerHTML = tiquetes.map((t) => {
      const [texto, clase] = ESTADOS_TIQUETE[t.estado] || [t.estado, ''];
      return `<tr>
        <th scope="row">${esc(t.codigo)}</th><td>${esc(t.placa)}</td>
        <td>${esc(NOMBRES_VEHICULO[t.tipoVehiculo] || t.tipoVehiculo)}</td><td>${esc(t.tipoUsuario)}</td>
        <td>${esc(t.zona)}</td><td>${fechaHora(t.horaIngreso)}</td>
        <td>${etiqueta(texto, clase)}</td>
        <td class="numero">${dinero(t.valor)}</td>
      </tr>`;
    }).join('');
    $('#tabla-tiquetes').hidden = false;
    estadoDe('#tiquetes-estado', `${tiquetes.length} vehículo(s) adentro.`);
  } catch (error) {
    estadoDe('#tiquetes-estado', error.message, true);
  }
}

async function cargarMovimientos() {
  try {
    await llenarZonas('#ingreso-zona');
  } catch (error) {
    avisar(error.message, 'error');
  }
  await cargarTiquetes();
}

// ---------- Suscripciones ----------

async function cargarSuscripciones() {
  estadoDe('#suscripciones-estado', 'Cargando suscripciones…');
  $('#tabla-suscripciones').hidden = true;
  try {
    await llenarZonas('#susc-zona');
    const suscripciones = await api('/suscripciones');
    if (suscripciones.length === 0) {
      estadoDe('#suscripciones-estado', 'No hay suscripciones registradas.');
      return;
    }
    $('#tabla-suscripciones tbody').innerHTML = suscripciones.map((s) => {
      const [texto, clase] = ESTADOS_SUSCRIPCION[s.estado] || [s.estado, ''];
      const doc = esc(s.documentoTitular);
      return `<tr>
        <th scope="row">${esc(s.nombreTitular)}<br><small>${doc}</small></th>
        <td>${esc(s.tipoUsuario)}</td><td>${esc(s.zona)}</td>
        <td>${soloFecha(s.fechaInicio)}</td><td>${soloFecha(s.fechaFin)}</td>
        <td>${etiqueta(texto, clase)}</td>
        <td class="numero">${dinero(s.valorPrimerPeriodo)}</td>
        <td>
          <button type="button" class="secundario" data-accion="suspender" data-documento="${doc}">Suspender</button>
          <button type="button" class="secundario" data-accion="reactivar" data-documento="${doc}">Reactivar</button>
          <button type="button" class="secundario peligro" data-accion="cancelar" data-documento="${doc}">Cancelar</button>
        </td>
      </tr>`;
    }).join('');
    $('#tabla-suscripciones').hidden = false;
    estadoDe('#suscripciones-estado', `${suscripciones.length} suscripción(es).`);
  } catch (error) {
    estadoDe('#suscripciones-estado', error.message, true);
  }
}

// ---------- Usuarios y vehículos ----------

async function cargarUsuarios() {
  estadoDe('#usuarios-estado', 'Cargando usuarios…');
  $('#tabla-usuarios').hidden = true;
  try {
    const usuarios = await api('/usuarios');
    if (usuarios.length === 0) {
      estadoDe('#usuarios-estado', 'No hay usuarios registrados.');
      return;
    }
    $('#tabla-usuarios tbody').innerHTML = usuarios.map((u) => {
      const estado = u.estadoSuscripcion ? (ESTADOS_SUSCRIPCION[u.estadoSuscripcion] || [u.estadoSuscripcion])[0] : '—';
      return `<tr>
        <th scope="row">${esc(u.documento)}</th><td>${esc(u.nombre)}</td><td>${esc(u.tipoUsuario)}</td>
        <td>${u.placas.length ? u.placas.map(esc).join(', ') : '—'}</td><td>${esc(estado)}</td>
      </tr>`;
    }).join('');
    $('#tabla-usuarios').hidden = false;
    estadoDe('#usuarios-estado', `${usuarios.length} usuario(s).`);
  } catch (error) {
    estadoDe('#usuarios-estado', error.message, true);
  }
}

// ---------- Administración ----------

async function cargarRestricciones() {
  estadoDe('#restricciones-estado', 'Cargando restricciones…');
  $('#restricciones-contenedor').innerHTML = '';
  try {
    const lista = await api('/restricciones');
    if (lista.length === 0) {
      estadoDe('#restricciones-estado', 'No hay placas en la lista de restricción.');
      return;
    }
    $('#restricciones-contenedor').innerHTML = tabla([
      { titulo: 'Placa', valor: (r) => r.placa, cab: true },
      { titulo: 'Antecedente', valor: (r) => r.motivo },
      { titulo: 'Registrada', valor: (r) => fechaHora(r.fechaRegistro) },
      { titulo: 'Estado', valor: (r) => r.resuelta ? etiqueta('Resuelta', 'bueno') : etiqueta('Sin resolver', 'malo'), html: true },
      { titulo: 'Acción', valor: (r) => r.resuelta ? '—' : `<button type="button" class="secundario" data-resolver="${esc(r.placa)}">Resolver</button>`, html: true }
    ], lista, 'Placas con restricción');
    estadoDe('#restricciones-estado', `${lista.length} registro(s).`);
  } catch (error) {
    estadoDe('#restricciones-estado', error.message, true);
  }
}

async function cargarAuditoria() {
  estadoDe('#auditoria-estado', 'Cargando auditoría…');
  $('#auditoria-contenedor').innerHTML = '';
  try {
    const registros = await api('/auditoria?maximo=100');
    if (registros.length === 0) {
      estadoDe('#auditoria-estado', 'Todavía no hay acciones registradas.');
      return;
    }
    $('#auditoria-contenedor').innerHTML = tabla([
      { titulo: 'Fecha', valor: (a) => fechaHora(a.fecha), cab: true },
      { titulo: 'Quién', valor: (a) => a.actor },
      { titulo: 'Acción', valor: (a) => a.accion },
      { titulo: 'Detalle', valor: (a) => a.detalle }
    ], registros, 'Auditoría');
    estadoDe('#auditoria-estado', `Últimas ${registros.length} acción(es).`);
  } catch (error) {
    estadoDe('#auditoria-estado', error.message, true);
  }
}

async function cargarAdministracion() {
  try {
    await llenarZonas('#manual-zona');
  } catch (error) {
    avisar(error.message, 'error');
  }
  await Promise.all([cargarRestricciones(), cargarAuditoria()]);
}

// ---------- Reportes ----------

const REPORTES = [
  {
    id: 'ocupacion', titulo: 'Ocupación promedio por zona y franja horaria', ruta: '/reportes/ocupacion-promedio',
    campos: [
      { name: 'desde', etiqueta: 'Desde', tipo: 'date', valor: () => { const d = new Date(); d.setDate(d.getDate() - 6); return fechaIso(d); } },
      { name: 'hasta', etiqueta: 'Hasta', tipo: 'date', valor: () => hoyLocal() }
    ],
    dibujar: (filas) => filas.length === 0 ? '<p class="estado">No hay datos en ese periodo.</p>' : tabla([
      { titulo: 'Zona', valor: (f) => f.zona, cab: true },
      { titulo: 'Franja', valor: (f) => f.franja },
      { titulo: 'Ocupado promedio', valor: (f) => f.promedioOcupado, num: true },
      { titulo: 'Capacidad', valor: (f) => f.capacidad, num: true },
      { titulo: '% promedio', valor: (f) => f.porcentajePromedio + ' %', num: true }
    ], filas, 'Ocupación promedio')
  },
  {
    id: 'ingresos', titulo: 'Ingresos diarios por tipo de vehículo y de usuario', ruta: '/reportes/ingresos-diarios',
    campos: [{ name: 'dia', etiqueta: 'Día', tipo: 'date', valor: () => hoyLocal() }],
    dibujar: (r) => (r.filas.length === 0 ? '<p class="estado">No hubo salidas ese día.</p>' : tabla([
      { titulo: 'Vehículo', valor: (f) => NOMBRES_VEHICULO[f.tipoVehiculo] || f.tipoVehiculo, cab: true },
      { titulo: 'Usuario', valor: (f) => f.tipoUsuario },
      { titulo: 'Cantidad', valor: (f) => f.cantidad, num: true },
      { titulo: 'Valor', valor: (f) => dinero(f.valor), num: true }
    ], r.filas, 'Ingresos diarios')) + `<p class="total">Total del día: ${esc(dinero(r.total))}</p>`
  },
  {
    id: 'porvencer', titulo: 'Suscripciones por vencer', ruta: '/reportes/suscripciones-por-vencer',
    campos: [{ name: 'dias', etiqueta: 'En los próximos (días)', tipo: 'number', valor: () => 10 }],
    dibujar: (filas) => filas.length === 0 ? '<p class="estado">No hay suscripciones por vencer en ese plazo.</p>' : tabla([
      { titulo: 'Titular', valor: (s) => s.nombreTitular, cab: true },
      { titulo: 'Documento', valor: (s) => s.documentoTitular },
      { titulo: 'Zona', valor: (s) => s.zona },
      { titulo: 'Vence', valor: (s) => soloFecha(s.fechaFin) },
      { titulo: 'Estado', valor: (s) => (ESTADOS_SUSCRIPCION[s.estado] || [s.estado])[0] }
    ], filas, 'Suscripciones por vencer')
  },
  {
    id: 'sintiquete', titulo: 'Tiquetes cerrados sin tiquete en el mes', ruta: '/reportes/sin-tiquete',
    campos: [{ name: 'mes', etiqueta: 'Mes', tipo: 'month', valor: () => hoyLocal().slice(0, 7) }],
    parametros: (v) => ({ anio: v.mes.slice(0, 4), mes: Number(v.mes.slice(5, 7)) }),
    dibujar: (r) => (r.detalle.length === 0 ? '<p class="estado">No hubo salidas sin tiquete en ese mes.</p>' : tabla([
      { titulo: 'Placa', valor: (d) => d.placa, cab: true },
      { titulo: 'Fecha', valor: (d) => fechaHora(d.fecha) },
      { titulo: 'Tenía registro de ingreso', valor: (d) => d.teniaRegistroDeIngreso ? 'Sí' : 'No' },
      { titulo: 'Retiró (documento)', valor: (d) => d.documentoRetira },
      { titulo: 'Cajero', valor: (d) => d.cajero },
      { titulo: 'Valor', valor: (d) => dinero(d.valor), num: true }
    ], r.detalle, 'Tiquetes sin tiquete')) + `<p class="total">${r.cantidad} caso(s) · Total: ${esc(dinero(r.valor))}</p>`
  },
  {
    id: 'permanencia', titulo: 'Vehículos con permanencia superior a un número de horas', ruta: '/reportes/permanencia',
    campos: [{ name: 'horas', etiqueta: 'Más de (horas)', tipo: 'number', valor: () => 24 }],
    dibujar: (filas) => filas.length === 0 ? '<p class="estado">No hay vehículos con esa permanencia.</p>' : tabla([
      { titulo: 'Tiquete', valor: (t) => t.codigo, cab: true },
      { titulo: 'Placa', valor: (t) => t.placa },
      { titulo: 'Zona', valor: (t) => t.zona },
      { titulo: 'Ingreso', valor: (t) => fechaHora(t.horaIngreso) },
      { titulo: 'Estado', valor: (t) => (ESTADOS_TIQUETE[t.estado] || [t.estado])[0] },
      { titulo: 'Valor acumulado', valor: (t) => dinero(t.valor), num: true }
    ], filas, 'Permanencia')
  },
  {
    id: 'caja', titulo: 'Diferencias de caja por cajero y por turno', ruta: '/reportes/diferencias-caja',
    campos: [
      { name: 'desde', etiqueta: 'Desde', tipo: 'date', valor: () => { const d = new Date(); d.setDate(d.getDate() - 30); return fechaIso(d); } },
      { name: 'hasta', etiqueta: 'Hasta', tipo: 'date', valor: () => hoyLocal() }
    ],
    dibujar: (filas) => filas.length === 0 ? '<p class="estado">No hay cierres de caja en ese periodo.</p>' : tabla([
      { titulo: 'Fecha', valor: (c) => soloFecha(c.fecha), cab: true },
      { titulo: 'Turno', valor: (c) => NOMBRES_TURNO[c.turno] || c.turno },
      { titulo: 'Cajero', valor: (c) => c.cajero },
      { titulo: 'Esperado', valor: (c) => dinero(c.valorEsperado), num: true },
      { titulo: 'Declarado', valor: (c) => dinero(c.valorDeclarado), num: true },
      { titulo: 'Diferencia', valor: (c) => dinero(c.diferencia), num: true }
    ], filas, 'Diferencias de caja')
  },
  {
    id: 'rechazos', titulo: 'Rechazos por falta de cupo', ruta: '/reportes/rechazos',
    campos: [
      { name: 'desde', etiqueta: 'Desde', tipo: 'date', valor: () => { const d = new Date(); d.setDate(d.getDate() - 30); return fechaIso(d); } },
      { name: 'hasta', etiqueta: 'Hasta', tipo: 'date', valor: () => hoyLocal() }
    ],
    dibujar: (r) => (r.filas.length === 0 ? '<p class="estado">No hubo rechazos en ese periodo.</p>' : tabla([
      { titulo: 'Zona', valor: (f) => f.zona, cab: true },
      { titulo: 'Vehículo', valor: (f) => NOMBRES_VEHICULO[f.tipoVehiculo] || f.tipoVehiculo },
      { titulo: 'Rechazos', valor: (f) => f.cantidad, num: true }
    ], r.filas, 'Rechazos por falta de cupo')) + `<p class="total">Total de rechazos: ${r.total}</p>`
  }
];

function fechaIso(d) {
  const dos = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${dos(d.getMonth() + 1)}-${dos(d.getDate())}`;
}

function construirReportes() {
  const contenedor = $('#reportes-contenedor');
  if (contenedor.dataset.listo === '1') return;
  contenedor.dataset.listo = '1';

  contenedor.innerHTML = REPORTES.map((r) => `
    <section class="tarjeta" aria-labelledby="rep-${r.id}-titulo">
      <h3 id="rep-${r.id}-titulo">${esc(r.titulo)}</h3>
      <form data-reporte="${r.id}" novalidate>
        ${r.campos.map((c) => `<div><label for="rep-${r.id}-${c.name}">${esc(c.etiqueta)}</label>
          <input id="rep-${r.id}-${c.name}" name="${c.name}" type="${c.tipo}" value="${esc(c.valor())}" required></div>`).join('')}
        <button type="submit">Generar</button>
      </form>
      <div id="rep-${r.id}-resultado" aria-live="polite"></div>
    </section>`).join('');

  for (const formulario of contenedor.querySelectorAll('form[data-reporte]')) {
    formulario.addEventListener('submit', (e) => enviarFormulario(e, async (f) => {
      const reporte = REPORTES.find((r) => r.id === f.dataset.reporte);
      const valores = {};
      for (const c of reporte.campos) valores[c.name] = f.elements[c.name].value;
      const parametros = reporte.parametros ? reporte.parametros(valores) : valores;
      const consulta = new URLSearchParams(parametros).toString();
      const datos = await api(`${reporte.ruta}?${consulta}`);
      $(`#rep-${reporte.id}-resultado`).innerHTML = reporte.dibujar(datos);
    }));
  }
}

// ---------- Navegación ----------

function mostrarVista() {
  let nombre = location.hash.replace('#/', '') || 'ocupacion';
  if (!VISTAS[nombre]) nombre = 'ocupacion';

  if (!tieneAcceso(VISTAS[nombre].roles)) {
    if (rolActual() === null) {
      avisar('Inicie sesión para ver esta pantalla.', 'error');
      location.hash = '#/login';
    } else {
      avisar('Su rol no tiene acceso a esa pantalla.', 'error');
      location.hash = '#/ocupacion';
    }
    return;
  }

  for (const seccion of document.querySelectorAll('main > section')) {
    seccion.hidden = seccion.id !== 'vista-' + nombre;
  }
  for (const enlace of document.querySelectorAll('nav a')) {
    if (enlace.dataset.vista === nombre) enlace.setAttribute('aria-current', 'page');
    else enlace.removeAttribute('aria-current');
  }

  $('#vista-' + nombre + ' h2').focus();
  VISTAS[nombre].cargar();
}

// ---------- Eventos ----------

document.addEventListener('DOMContentLoaded', () => {
  $('#susc-inicio').value = hoyLocal();
  $('#caja-fecha').value = hoyLocal();

  $('#actualizar-zonas').addEventListener('click', cargarZonas);
  $('#actualizar-tiquetes').addEventListener('click', cargarTiquetes);
  $('#actualizar-suscripciones').addEventListener('click', cargarSuscripciones);
  $('#actualizar-usuarios').addEventListener('click', cargarUsuarios);
  $('#actualizar-auditoria').addEventListener('click', cargarAuditoria);

  $('#salida-perdido').addEventListener('change', (e) => {
    $('#grupo-documento').hidden = !e.target.checked;
    $('#salida-documento').required = e.target.checked;
  });

  alEnviar('#form-login', async (f) => {
    const sesion = await api('/sesion/iniciar', enviarJson('POST', {
      nombreUsuario: f.nombreUsuario.value, clave: f.clave.value
    }));
    guardarSesion(sesion);
    f.clave.value = '';
    dibujarMenu();
    avisar(`Bienvenido(a), ${sesion.nombreCompleto}.`, 'ok');
    location.hash = '#/movimientos';
  });

  alEnviar('#form-consulta', async (f) => {
    const documento = encodeURIComponent(f.documento.value.trim());
    $('#consulta-resultado').innerHTML = '<p class="estado">Consultando…</p>';
    try {
      dibujarConsulta(await api('/consulta/' + documento));
    } catch (error) {
      $('#consulta-resultado').innerHTML = '';
      throw error;
    }
  });

  alEnviar('#form-ingreso', async (f) => {
    const tiquete = await api('/tiquetes/ingreso', enviarJson('POST', { placa: f.placa.value, zona: f.zona.value }));
    avisar(`Ingreso registrado. Tiquete ${tiquete.codigo} en ${tiquete.zona}.`, 'ok');
    f.placa.value = '';
    await cargarTiquetes();
  });

  alEnviar('#form-salida', async (f) => {
    const resultado = await api('/tiquetes/salida', enviarJson('POST', {
      placa: f.placa.value, formaPago: f.formaPago.value,
      documentoRetira: f.documentoRetira.value, tiquetePerdido: f.tiquetePerdido.checked
    }));
    const detalle = resultado.sinRegistroDeIngreso ? ' (sin registro de ingreso)' : '';
    avisar(`Salida registrada${detalle}. Valor a cobrar: ${formatoMoneda.format(resultado.valor)}.`, 'ok');
    f.placa.value = '';
    f.documentoRetira.value = '';
    await cargarTiquetes();
  });

  alEnviar('#form-novedad', async (f) => {
    await api('/novedades', enviarJson('POST', { placa: f.placa.value, detalle: f.detalle.value }));
    avisar('Novedad registrada.', 'ok');
    f.placa.value = '';
    f.detalle.value = '';
  });

  alEnviar('#form-suscripcion', async (f) => {
    const s = await api('/suscripciones', enviarJson('POST', {
      documentoTitular: f.documentoTitular.value, zona: f.zona.value, fechaInicio: f.fechaInicio.value
    }));
    avisar(`Suscripción registrada para ${s.nombreTitular} hasta el ${soloFecha(s.fechaFin)}.`, 'ok');
    f.documentoTitular.value = '';
    await cargarSuscripciones();
  });

  $('#tabla-suscripciones tbody').addEventListener('click', async (e) => {
    const boton = e.target.closest('button[data-accion]');
    if (!boton) return;
    const { accion, documento } = boton.dataset;
    if (accion === 'cancelar' && !confirm('¿Cancelar la suscripción? Esta acción libera el cupo reservado.')) return;
    boton.disabled = true;
    try {
      await api(`/suscripciones/${encodeURIComponent(documento)}/${accion}`, { method: 'PUT' });
      avisar('Suscripción actualizada.', 'ok');
      await cargarSuscripciones();
    } catch (error) {
      avisar(error.message, 'error');
      boton.disabled = false;
    }
  });

  alEnviar('#form-usuario', async (f) => {
    const u = await api('/usuarios', enviarJson('POST', {
      documento: f.documento.value, nombre: f.nombre.value,
      telefono: f.telefono.value, tipoUsuario: f.tipoUsuario.value
    }));
    avisar(`Usuario ${u.nombre} registrado como ${u.tipoUsuario}.`, 'ok');
    f.reset();
    await cargarUsuarios();
  });

  alEnviar('#form-vehiculo', async (f) => {
    const v = await api('/vehiculos', enviarJson('POST', {
      placa: f.placa.value, tipoVehiculo: f.tipoVehiculo.value,
      documentoPropietario: f.documentoPropietario.value
    }));
    avisar(`Vehículo ${v.placa} registrado a nombre de ${v.nombrePropietario}.`, 'ok');
    f.placa.value = '';
    await cargarUsuarios();
  });

  alEnviar('#form-caja', async (f) => {
    const cierre = await api('/cajas/cierre', enviarJson('POST', {
      cajero: f.cajero.value, fecha: f.fecha.value, turno: f.turno.value,
      valorDeclarado: Number(f.valorDeclarado.value)
    }));
    const texto = cierre.diferencia === 0 ? 'La caja cuadra.'
      : (cierre.diferencia > 0 ? 'Sobra dinero: ' : 'Falta dinero: ') + formatoMoneda.format(Math.abs(cierre.diferencia));
    $('#caja-resultado').innerHTML = `<div class="resultado"><h3>Caja cerrada</h3><dl>
      <dt>Cajero</dt><dd>${esc(cierre.cajero)}</dd>
      <dt>Turno</dt><dd>${esc(NOMBRES_TURNO[cierre.turno] || cierre.turno)} del ${soloFecha(cierre.fecha)}</dd>
      <dt>Esperado</dt><dd>${dinero(cierre.valorEsperado)}</dd>
      <dt>Declarado</dt><dd>${dinero(cierre.valorDeclarado)}</dd>
      <dt>Resultado</dt><dd>${esc(texto)}</dd></dl></div>`;
    avisar('Caja cerrada.', 'ok');
  });

  alEnviar('#form-anular', async (f) => {
    const t = await api(`/tiquetes/${encodeURIComponent(f.codigo.value.trim())}/anular`,
      enviarJson('PUT', { motivo: f.motivo.value }));
    avisar(`Tiquete ${t.codigo} anulado.`, 'ok');
    f.reset();
    await cargarAuditoria();
  });

  alEnviar('#form-manual', async (f) => {
    const t = await api('/tiquetes/ingreso-manual', enviarJson('POST', {
      placa: f.placa.value, zona: f.zona.value, operario: f.operario.value, horaIngreso: f.horaIngreso.value
    }));
    avisar(`Carga manual registrada. Tiquete ${t.codigo}.`, 'ok');
    f.placa.value = '';
    await cargarAuditoria();
  });

  alEnviar('#form-restriccion', async (f) => {
    await api('/restricciones', enviarJson('POST', { placa: f.placa.value, motivo: f.motivo.value }));
    avisar('Placa agregada a la lista de restricción.', 'ok');
    f.reset();
    await Promise.all([cargarRestricciones(), cargarAuditoria()]);
  });

  $('#restricciones-contenedor').addEventListener('click', async (e) => {
    const boton = e.target.closest('button[data-resolver]');
    if (!boton) return;
    boton.disabled = true;
    try {
      await api(`/restricciones/${encodeURIComponent(boton.dataset.resolver)}/resolver`, { method: 'PUT' });
      avisar('Restricción resuelta.', 'ok');
      await Promise.all([cargarRestricciones(), cargarAuditoria()]);
    } catch (error) {
      avisar(error.message, 'error');
      boton.disabled = false;
    }
  });

  $('#revisar-abandonados').addEventListener('click', async (e) => {
    e.target.disabled = true;
    try {
      const r = await api('/tiquetes/abandonados/revisar', { method: 'POST' });
      avisar(r.marcados === 0 ? 'No hay vehículos con más de 72 horas adentro.'
        : `${r.marcados} vehículo(s) marcado(s) como abandonado(s).`, 'ok');
      await cargarAuditoria();
    } catch (error) {
      avisar(error.message, 'error');
    } finally {
      e.target.disabled = false;
    }
  });

  window.addEventListener('hashchange', mostrarVista);
  dibujarMenu();
  mostrarVista();
});
