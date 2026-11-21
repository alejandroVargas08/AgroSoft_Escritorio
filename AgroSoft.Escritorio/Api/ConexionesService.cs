using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class TipoSensor
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Unidad { get; set; } = string.Empty;
        public int Decimales { get; set; }
        public string? Descripcion { get; set; }
        public int TtlMinutos { get; set; }
    }

    public class LecturaSensor
    {
        public int Id { get; set; }
        public int SensorId { get; set; }
        public string Valor { get; set; } = string.Empty;
        public string FechaLectura { get; set; } = string.Empty;
        public string Unidad { get; set; } = string.Empty;
        public string? Observaciones { get; set; }

        public double? Numero => double.TryParse(Valor, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
    }

    public class AlertaSensor
    {
        public int Id { get; set; }
        public int SensorId { get; set; }
        public double Valor { get; set; }
        public double Umbral { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string FechaAlerta { get; set; } = string.Empty;
    }

    public static class PermisosSensores
    {
        public const string Gestionar = "sensores.gestionar";
    }

    public static class ConexionesService
    {
        public static Task<RespuestaApi<List<TipoSensor>>> TiposAsync() =>
            ApiCliente.GetAsync<List<TipoSensor>>("tipos-sensores");

        public static Task<RespuestaApi<List<LecturaSensor>>> LecturasAsync(int sensorId) =>
            ApiCliente.GetAsync<List<LecturaSensor>>($"sensor-lecturas/sensor/{sensorId}");

        public static Task<RespuestaApi<List<AlertaSensor>>> AlertasAsync(int sensorId) =>
            ApiCliente.GetAsync<List<AlertaSensor>>($"sensor-alertas/sensor/{sensorId}");

        public static Task<RespuestaApi<SensorDto>> CrearSensorAsync(object datos) =>
            ApiCliente.PostAsync<SensorDto>("sensores", datos);

        public static Task<RespuestaApi<TipoSensor>> CrearTipoAsync(string nombre, string unidad, int decimales, int ttlMinutos, string? descripcion) =>
            ApiCliente.PostAsync<TipoSensor>("tipos-sensores", new { nombre, unidad, decimales, ttlMinutos, descripcion });

        public static Task<RespuestaApi<object>> EliminarSensorAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"sensores/{id}");
    }
}
