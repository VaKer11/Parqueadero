using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Datos.Repositorios
{
    public class RepositorioSalidasSinRegistro : RepositorioSqlite, IRepositorioSalidasSinRegistro
    {
        public RepositorioSalidasSinRegistro(ConexionSqlite conexion) : base(conexion) { }

        public List<SalidaSinRegistro> ObtenerTodas()
        {
            return Consultar(conexion =>
            {
                List<SalidaSinRegistro> salidas = new List<SalidaSinRegistro>();

                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
SELECT Id, Fecha, Placa, TipoVehiculo, Valor, Cajero, DocumentoRetira, FormaPago
FROM SalidasSinRegistro ORDER BY Fecha";

                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            salidas.Add(new SalidaSinRegistro(lector.GetString(2),
                                Enum.Parse<TipoVehiculo>(lector.GetString(3)), (decimal)lector.GetDouble(4),
                                lector.GetString(5), lector.GetString(6), lector.GetString(7),
                                FechaDeTexto(lector.GetString(1)), lector.GetString(0)));
                        }
                    }
                }

                return salidas;
            });
        }

        public void Guardar(SalidaSinRegistro salida)
        {
            Ejecutar(conexion =>
            {
                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
INSERT INTO SalidasSinRegistro (Id, Fecha, Placa, TipoVehiculo, Valor, Cajero, DocumentoRetira, FormaPago)
VALUES ($id, $fecha, $placa, $tipo, $valor, $cajero, $documento, $pago)
ON CONFLICT(Id) DO NOTHING";
                    comando.Parameters.AddWithValue("$id", salida.Id);
                    comando.Parameters.AddWithValue("$fecha", TextoDeFecha(salida.Fecha));
                    comando.Parameters.AddWithValue("$placa", salida.Placa);
                    comando.Parameters.AddWithValue("$tipo", salida.TipoVehiculo.ToString());
                    comando.Parameters.AddWithValue("$valor", (double)salida.Valor);
                    comando.Parameters.AddWithValue("$cajero", salida.Cajero);
                    comando.Parameters.AddWithValue("$documento", salida.DocumentoRetira);
                    comando.Parameters.AddWithValue("$pago", salida.FormaPago);
                    comando.ExecuteNonQuery();
                }
            });
        }
    }
}
