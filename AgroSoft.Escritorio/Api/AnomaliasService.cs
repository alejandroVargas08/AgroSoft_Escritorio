using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    /// <summary>
    /// Una anomalía es una alerta de sensor: una lectura que salió del rango
    /// operativo. El backend la deja "activa" hasta que el sensor vuelve al
    /// rango ("normalizada") o alguien la descarta ("descartada").
    /// </summary>
    public class Anomalia
    {
        public int Id { get; set; }
        public int SensorId { get; set; }
        public double Valor { get; set; }
        public double Umbral { get; set; }
        public string Tipo { get; set; } = string.Empty;          // MAXIMO | MINIMO
        public string FechaAlerta { get; set; } = string.Empty;
        public int? LoteId { get; set; }
        public int? SubLoteId { get; set; }
        public string? ResueltaEn { get; set; }
        public double? ValorNormalizado { get; set; }
        public string Estado { get; set; } = "activa";           // activa | normalizada | descartada

        public bool Activa => Estado == "activa";
        public bool PorEncima => Tipo == "MAXIMO";
    }

    public static class AnomaliasService
    {
        public static Task<RespuestaApi<List<Anomalia>>> ListarAsync(string? estado = null) =>
            ApiCliente.GetAsync<List<Anomalia>>(estado == null ? "sensor-alertas" : $"sensor-alertas?estado={estado}");

        public static Task<RespuestaApi<object>> DescartarAsync(int id) =>
            ApiCliente.PatchAsync<object>($"sensor-alertas/{id}/descartar", new { });
    }
}
