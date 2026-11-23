using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class ConfigGlobalIot
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Agente { get; set; } = string.Empty;
        public int Puerto { get; set; }
        public string Protocolo { get; set; } = string.Empty;
        public string NombreUsuario { get; set; } = string.Empty;
        public string PrefijoTema { get; set; } = string.Empty;
        public string? TemasPredeterminados { get; set; }
        public string? TemasPersonalizados { get; set; }
        public int? LoteId { get; set; }
        public int? SubLoteId { get; set; }
        public bool Activo { get; set; }
        public bool SensoresPredeterminadosInicializados { get; set; }
        public bool AutoDiscover { get; set; }
        public string? CreadoEn { get; set; }
        public string? ActualizadoEn { get; set; }
    }

    public static class ConfigSistemaService
    {
        public static Task<RespuestaApi<List<ConfigGlobalIot>>> ListarAsync() =>
            ApiCliente.GetAsync<List<ConfigGlobalIot>>("iot-global-config");

        public static Task<RespuestaApi<ConfigGlobalIot>> CrearAsync(object datos) =>
            ApiCliente.PostAsync<ConfigGlobalIot>("iot-global-config", datos);

        public static Task<RespuestaApi<ConfigGlobalIot>> ActualizarAsync(int id, object datos) =>
            ApiCliente.PatchAsync<ConfigGlobalIot>($"iot-global-config/{id}", datos);

        public static Task<RespuestaApi<object>> EliminarAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"iot-global-config/{id}");
    }
}
