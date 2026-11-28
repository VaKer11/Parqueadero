using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using ParqueaderoZonasSuscripciones.Api.Dtos;
using ParqueaderoZonasSuscripciones.Api.Middleware;
using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Datos;
using ParqueaderoZonasSuscripciones.Datos.Repositorios;
using ParqueaderoZonasSuscripciones.Servicios;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Controladores. Las enumeraciones viajan como texto ("Mensualista"), no como número.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Los errores de validación de forma también se devuelven como { codigo, mensaje }.
builder.Services.Configure<ApiBehaviorOptions>(o =>
{
    o.InvalidModelStateResponseFactory = contexto =>
    {
        IEnumerable<string> mensajes = contexto.ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Datos inválidos." : e.ErrorMessage);
        return new BadRequestObjectResult(new ErrorDto("DatosInvalidos", string.Join(" ", mensajes)));
    };
});

// Capa de datos: base de datos SQLite en un archivo dentro de la carpeta del proyecto.
string rutaRelativa = builder.Configuration["BaseDeDatos"] ?? "datos/parqueadero.db";
string rutaBaseDeDatos = Path.Combine(builder.Environment.ContentRootPath, rutaRelativa);
Directory.CreateDirectory(Path.GetDirectoryName(rutaBaseDeDatos)!);

builder.Services.AddSingleton(new ConexionSqlite(rutaBaseDeDatos));
builder.Services.AddSingleton<IRepositorioZonas, RepositorioZonas>();
builder.Services.AddSingleton<IRepositorioUsuarios, RepositorioUsuarios>();
builder.Services.AddSingleton<IRepositorioVehiculos, RepositorioVehiculos>();
builder.Services.AddSingleton<IRepositorioSuscripciones, RepositorioSuscripciones>();
builder.Services.AddSingleton<IRepositorioTiquetes, RepositorioTiquetes>();
builder.Services.AddSingleton<IRepositorioRestricciones, RepositorioRestricciones>();
builder.Services.AddSingleton<IRepositorioSalidasSinRegistro, RepositorioSalidasSinRegistro>();
builder.Services.AddSingleton<IRepositorioRechazos, RepositorioRechazos>();
builder.Services.AddSingleton<IRepositorioCierresCaja, RepositorioCierresCaja>();
builder.Services.AddSingleton<IRepositorioAuditoria, RepositorioAuditoria>();
builder.Services.AddSingleton<IRepositorioPersonal, RepositorioPersonal>();

// Capa de negocio: un solo servicio con el estado cargado desde la base de datos.
builder.Services.AddSingleton<IParqueaderoServicio, ParqueaderoServicio>();

// Inicio de sesión del personal (operario, cajero, administrador).
builder.Services.AddSingleton<IAutenticacionServicio, AutenticacionServicio>();

WebApplication app = builder.Build();

// El esquema debe existir antes de crear el servicio, porque este carga los datos al construirse.
app.Services.GetRequiredService<ConexionSqlite>().CrearEsquema();

if (builder.Configuration.GetValue<bool>("CargarDatosDePrueba"))
    app.Services.GetRequiredService<IParqueaderoServicio>().CargarDatosDePruebaSiVacio();

if (builder.Configuration.GetValue<bool>("CrearCuentasDePrueba"))
    app.Services.GetRequiredService<IAutenticacionServicio>().CargarCuentasDePruebaSiVacio();

// Al arrancar se revisan los vehículos que ya llevan más de 72 horas adentro.
app.Services.GetRequiredService<IParqueaderoServicio>().RevisarAbandonados("sistema");

app.UseMiddleware<ManejadorExcepcionesMiddleware>();
app.UseDefaultFiles();   // sirve wwwroot/index.html en la raíz
app.UseStaticFiles();
app.MapControllers();

app.Run();
