using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Excepciones;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Datos.Repositorios
{
    public class RepositorioTiquetes : RepositorioSqlite, IRepositorioTiquetes
    {
        public RepositorioTiquetes(ConexionSqlite conexion) : base(conexion) { }

        public List<Tiquete> ObtenerTodos(IReadOnlyDictionary<string, Vehiculo> vehiculosPorPlaca,
            IReadOnlyDictionary<string, Zona> zonasPorNombre)
        {
            return Consultar(conexion =>
            {
                List<Tiquete> tiquetes = new List<Tiquete>();

                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
SELECT CodigoId, Placa, ZonaNombre, HoraIngreso, HoraSalida, ValorCalculado, FormaPago,
       Estado, OperarioIngreso, CajeroSalida, DocumentoRetira, MotivoAnulacion
FROM Tiquetes ORDER BY HoraIngreso, CodigoId";

                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            if (!vehiculosPorPlaca.TryGetValue(lector.GetString(1), out Vehiculo? vehiculo)
                                || !zonasPorNombre.TryGetValue(lector.GetString(2), out Zona? zona))
                                throw new PersistenciaException("Hay un tiquete guardado con vehículo o zona inválidos: " + lector.GetString(0));

                            DateTime? horaSalida = lector.IsDBNull(4) ? null : FechaDeTexto(lector.GetString(4));

                            tiquetes.Add(Tiquete.Restaurar(
                                lector.GetString(0),
                                FechaDeTexto(lector.GetString(3)),
                                horaSalida,
                                (decimal)lector.GetDouble(5),
                                lector.GetString(6),
                                Enum.Parse<EstadoTiquete>(lector.GetString(7)),
                                lector.GetString(8),
                                lector.GetString(9),
                                lector.GetString(10),
                                lector.GetString(11),
                                vehiculo,
                                zona));
                        }
                    }
                }

                return tiquetes;
            });
        }

        public void Guardar(Tiquete tiquete)
        {
            Ejecutar(conexion =>
            {
                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
INSERT INTO Tiquetes (CodigoId, Placa, ZonaNombre, HoraIngreso, HoraSalida, ValorCalculado,
                      FormaPago, Estado, OperarioIngreso, CajeroSalida, DocumentoRetira, MotivoAnulacion)
VALUES ($codigo, $placa, $zona, $ingreso, $salida, $valor,
        $pago, $estado, $operario, $cajero, $documento, $motivo)
ON CONFLICT(CodigoId) DO UPDATE SET
    HoraSalida = $salida, ValorCalculado = $valor, FormaPago = $pago, Estado = $estado,
    CajeroSalida = $cajero, DocumentoRetira = $documento, MotivoAnulacion = $motivo";
                    comando.Parameters.AddWithValue("$codigo", tiquete.CodigoId);
                    comando.Parameters.AddWithValue("$placa", tiquete.Vehiculo.Placa);
                    comando.Parameters.AddWithValue("$zona", tiquete.Zona.Nombre);
                    comando.Parameters.AddWithValue("$ingreso", TextoDeFecha(tiquete.HoraIngreso));
                    comando.Parameters.AddWithValue("$salida",
                        tiquete.HoraSalida.HasValue
                            ? TextoDeFecha(tiquete.HoraSalida.Value)
                            : (object)DBNull.Value);
                    comando.Parameters.AddWithValue("$valor", (double)tiquete.ValorCalculado);
                    comando.Parameters.AddWithValue("$pago", tiquete.FormaPago ?? "");
                    comando.Parameters.AddWithValue("$estado", tiquete.Estado.ToString());
                    comando.Parameters.AddWithValue("$operario", tiquete.OperarioIngreso);
                    comando.Parameters.AddWithValue("$cajero", tiquete.CajeroSalida);
                    comando.Parameters.AddWithValue("$documento", tiquete.DocumentoRetira);
                    comando.Parameters.AddWithValue("$motivo", tiquete.MotivoAnulacion);
                    comando.ExecuteNonQuery();
                }
            });
        }

        // Último número usado en los códigos T-00001, T-00002... para que el Singleton continúe desde ahí.
        public long UltimoConsecutivo()
        {
            return Consultar(conexion =>
            {
                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText =
                        "SELECT COALESCE(MAX(CAST(SUBSTR(CodigoId, 3) AS INTEGER)), 0) FROM Tiquetes";
                    object? resultado = comando.ExecuteScalar();
                    return resultado == null || resultado == DBNull.Value ? 0L : Convert.ToInt64(resultado);
                }
            });
        }
    }
}
