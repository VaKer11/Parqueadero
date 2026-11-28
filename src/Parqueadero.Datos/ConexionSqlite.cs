using Microsoft.Data.Sqlite;
using ParqueaderoZonasSuscripciones.Excepciones;

namespace ParqueaderoZonasSuscripciones.Datos
{
    // Fábrica de conexiones a SQLite y creación del esquema.
    // Cada operación abre su propia conexión y la cierra al terminar (ver RepositorioSqlite).
    public class ConexionSqlite
    {
        private readonly string _cadenaConexion;

        public ConexionSqlite(string rutaBaseDeDatos)
        {
            if (string.IsNullOrWhiteSpace(rutaBaseDeDatos))
                throw new ArgumentException("La ruta de la base de datos no puede estar vacía.");

            SqliteConnectionStringBuilder constructor = new SqliteConnectionStringBuilder();
            constructor.DataSource = rutaBaseDeDatos;
            _cadenaConexion = constructor.ToString();
        }

        public SqliteConnection Abrir()
        {
            SqliteConnection conexion = new SqliteConnection(_cadenaConexion);

            try
            {
                conexion.Open();
                return conexion;
            }
            catch (SqliteException ex)
            {
                conexion.Dispose();
                throw new PersistenciaException("No se pudo abrir la base de datos: " + ex.Message, ex);
            }
        }

        public void CrearEsquema()
        {
            const string sql = @"
CREATE TABLE IF NOT EXISTS Zonas (
    Nombre            TEXT PRIMARY KEY,
    Nivel             INTEGER NOT NULL,
    Capacidad         REAL    NOT NULL,
    RestriccionAltura INTEGER NOT NULL,
    EsZonaMotos       INTEGER NOT NULL
);
CREATE TABLE IF NOT EXISTS Usuarios (
    Documento TEXT PRIMARY KEY,
    Nombre    TEXT NOT NULL,
    Telefono  TEXT NOT NULL,
    Tipo      TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Vehiculos (
    Placa                  TEXT PRIMARY KEY,
    Tipo                   TEXT NOT NULL,
    DocumentoPropietario   TEXT NOT NULL REFERENCES Usuarios(Documento),
    TieneCondicionEspecial INTEGER NOT NULL
);
CREATE TABLE IF NOT EXISTS Suscripciones (
    DocumentoTitular TEXT PRIMARY KEY REFERENCES Usuarios(Documento),
    ZonaNombre       TEXT NOT NULL REFERENCES Zonas(Nombre),
    FechaInicio      TEXT NOT NULL,
    FechaFin         TEXT NOT NULL,
    CupoGarantizado  INTEGER NOT NULL,
    EstadoForzado    TEXT NULL
);
CREATE TABLE IF NOT EXISTS Tiquetes (
    CodigoId        TEXT PRIMARY KEY,
    Placa           TEXT NOT NULL REFERENCES Vehiculos(Placa),
    ZonaNombre      TEXT NOT NULL REFERENCES Zonas(Nombre),
    HoraIngreso     TEXT NOT NULL,
    HoraSalida      TEXT NULL,
    ValorCalculado  REAL NOT NULL,
    FormaPago       TEXT NOT NULL,
    Estado          TEXT NOT NULL,
    OperarioIngreso TEXT NOT NULL,
    CajeroSalida    TEXT NOT NULL,
    DocumentoRetira TEXT NOT NULL,
    MotivoAnulacion TEXT NOT NULL DEFAULT ''
);
CREATE TABLE IF NOT EXISTS Restricciones (
    Id              TEXT PRIMARY KEY,
    Placa           TEXT NOT NULL,
    Motivo          TEXT NOT NULL,
    FechaRegistro   TEXT NOT NULL,
    Resuelta        INTEGER NOT NULL,
    FechaResolucion TEXT NULL
);
CREATE TABLE IF NOT EXISTS SalidasSinRegistro (
    Id              TEXT PRIMARY KEY,
    Fecha           TEXT NOT NULL,
    Placa           TEXT NOT NULL,
    TipoVehiculo    TEXT NOT NULL,
    Valor           REAL NOT NULL,
    Cajero          TEXT NOT NULL,
    DocumentoRetira TEXT NOT NULL,
    FormaPago       TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Rechazos (
    Id           TEXT PRIMARY KEY,
    Fecha        TEXT NOT NULL,
    Placa        TEXT NOT NULL,
    TipoVehiculo TEXT NOT NULL,
    Zona         TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS CierresCaja (
    Id             TEXT PRIMARY KEY,
    Cajero         TEXT NOT NULL,
    Fecha          TEXT NOT NULL,
    Turno          TEXT NOT NULL,
    ValorEsperado  REAL NOT NULL,
    ValorDeclarado REAL NOT NULL,
    FechaCierre    TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Auditoria (
    Id      TEXT PRIMARY KEY,
    Fecha   TEXT NOT NULL,
    Actor   TEXT NOT NULL,
    Accion  TEXT NOT NULL,
    Detalle TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Personal (
    NombreUsuario  TEXT PRIMARY KEY,
    NombreCompleto TEXT NOT NULL,
    Rol            TEXT NOT NULL,
    ClaveHash      TEXT NOT NULL,
    Sal            TEXT NOT NULL
);";

            SqliteConnection? conexion = null;

            try
            {
                conexion = Abrir();
                using (SqliteCommand comando = conexion.CreateCommand())
                {
                    comando.CommandText = sql;
                    comando.ExecuteNonQuery();
                }

                // Bases creadas con una versión anterior no tienen la columna MotivoAnulacion.
                using (SqliteCommand consulta = conexion.CreateCommand())
                {
                    consulta.CommandText =
                        "SELECT COUNT(*) FROM pragma_table_info('Tiquetes') WHERE name = 'MotivoAnulacion'";
                    long existe = Convert.ToInt64(consulta.ExecuteScalar());

                    if (existe == 0)
                    {
                        using (SqliteCommand alterar = conexion.CreateCommand())
                        {
                            alterar.CommandText =
                                "ALTER TABLE Tiquetes ADD COLUMN MotivoAnulacion TEXT NOT NULL DEFAULT ''";
                            alterar.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (SqliteException ex)
            {
                throw new PersistenciaException("No se pudo crear el esquema de la base de datos: " + ex.Message, ex);
            }
            finally
            {
                conexion?.Dispose();
            }
        }
    }
}
