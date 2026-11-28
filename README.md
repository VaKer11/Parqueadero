# Parqueadero con Zonas y Suscripciones

Proyecto final · Programación Orientada a Objetos · IF2002 · Grupo 604 · Dominio 08

Sistema para controlar el cupo de un parqueadero por zona y tipo de vehículo, calcular tarifas, gestionar suscripciones, auditar operaciones y generar reportes. Back en C#/.NET con API REST y SQLite, front web y roles (operario, cajero, administrador).

## Requisitos

- [.NET SDK 8.0](https://dotnet.microsoft.com/download) o superior.
- Un navegador web.
- Conexión a internet la primera vez (para descargar los paquetes de NuGet).

No necesita instalar nada más: la base de datos SQLite se crea sola.

## Cómo ejecutar

Abra en VS Code **la carpeta que contiene directamente `Parqueadero.sln`**. No abra la carpeta contenedora que tenga otra carpeta `Proyecto` dentro.

En Windows PowerShell, desde esa carpeta raíz:

```powershell
dotnet --list-sdks
dotnet restore .\Parqueadero.sln
dotnet build .\Parqueadero.sln
dotnet run --project .\src\Parqueadero.Api\Parqueadero.Api.csproj
```

Debe tener instalado el SDK de .NET 8. Si `dotnet --list-sdks` no muestra una versión 8.x, instale el SDK desde https://dotnet.microsoft.com/download/dotnet/8.0.

Abra el navegador en **http://localhost:5080**. En la primera ejecución se cargan datos de ejemplo (4 zonas, 3 usuarios, 6 vehículos y 2 suscripciones) y tres cuentas de demostración. Para detener la API, pulse `Ctrl + C`.

**Cuentas de demostración** (para entrar con un rol del personal):

| Usuario | Clave | Rol |
|---|---|---|
| `admin` | `Admin123*` | Administrador (todo) |
| `operario1` | `Operario123*` | Operario (ingresos, usuarios y vehículos) |
| `cajero1` | `Cajero123*` | Cajero (salidas y caja) |

Sin iniciar sesión se puede consultar la ocupación, las tarifas y la propia suscripción (con el documento).

Placas de ejemplo para probar: `XYZ123` (automóvil), `ABC12D` (moto), `CAM123` (camioneta), `MEN001` (mensualista), `RES001` y `RES002` (residente). Documentos de ejemplo: `900111` (mensualista) y `900222` (residente).

**Reiniciar los datos:** detenga la API y, solo si desea borrar la información local y volver a cargar los datos de demostración, elimine la carpeta `src/Parqueadero.Api/datos`. Esta acción elimina los registros guardados en esa base de datos.

## Cómo ejecutar las pruebas

En PowerShell, desde la carpeta raíz:

```powershell
dotnet run --project .\tests\Parqueadero.Pruebas\Parqueadero.Pruebas.csproj
```

## Estructura

```
Parqueadero.sln
src/
  Parqueadero.Negocio/   Capa de negocio: modelos, reglas, excepciones, servicio y contratos
  Parqueadero.Datos/     Capa de datos: repositorios SQLite
  Parqueadero.Api/       Capa de presentación: API REST, DTOs y front web (wwwroot)
tests/
  Parqueadero.Pruebas/   Pruebas del dominio, la persistencia y el inicio de sesión
docs/
  DOCUMENTACION_TECNICA.md   Arquitectura, diagrama de clases, casos de uso, endpoints, patrón
  MANUAL_DE_USUARIO.md       Manual con las pantallas
```

## Documentación

- [Documentación técnica](docs/DOCUMENTACION_TECNICA.md)
- [Manual de usuario](docs/MANUAL_DE_USUARIO.md)
