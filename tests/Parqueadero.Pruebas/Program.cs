using ParqueaderoZonasSuscripciones.Pruebas;

// Ejecutar con:  dotnet run --project tests/Parqueadero.Pruebas
PruebasDominio.Ejecutar();
PruebasPersistencia.Ejecutar();

if (PruebasDominio.Fallidas + PruebasPersistencia.Fallidas > 0)
    Environment.ExitCode = 1;
