using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class ConversacionIA
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string CreadoEn { get; set; } = string.Empty;
        public string ActualizadoEn { get; set; } = string.Empty;
    }

    public class MensajeIA
    {
        public long Id { get; set; }
        public string Rol { get; set; } = "user";
        public string Contenido { get; set; } = string.Empty;
        public bool TieneImagenes { get; set; }
        public int CantidadImagenes { get; set; }
        public string CreadoEn { get; set; } = string.Empty;
    }

    public class RespuestaIA
    {
        public string Respuesta { get; set; } = string.Empty;
        public bool Guardado { get; set; }
    }

    public static class AgroBotService
    {
        public static Task<RespuestaApi<List<ConversacionIA>>> ConversacionesAsync(int usuarioId) =>
            ApiCliente.GetAsync<List<ConversacionIA>>($"ia/conversaciones/usuario/{usuarioId}");

        public static Task<RespuestaApi<ConversacionIA>> CrearAsync(int usuarioId, string titulo) =>
            ApiCliente.PostAsync<ConversacionIA>("ia/conversaciones", new { usuarioId, titulo });

        public static Task<RespuestaApi<List<MensajeIA>>> MensajesAsync(int conversacionId) =>
            ApiCliente.GetAsync<List<MensajeIA>>($"ia/conversaciones/{conversacionId}/mensajes");

        public static Task<RespuestaApi<RespuestaIA>> EnviarAsync(int conversacionId, string mensaje) =>
            ApiCliente.PostAsync<RespuestaIA>($"agrobot/conversaciones/{conversacionId}/chat", new { mensaje });

        public static Task<RespuestaApi<RespuestaIA>> AnalizarAsync(int conversacionId, List<string> imagenes, string prompt) =>
            ApiCliente.PostAsync<RespuestaIA>($"ia/conversaciones/{conversacionId}/analizar-imagen", new { imagenes, prompt });

        public static Task<RespuestaApi<object>> EliminarAsync(int conversacionId) =>
            ApiCliente.DeleteAsync<object>($"ia/conversaciones/{conversacionId}");
    }
}
