using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public static class NotificacionesService
    {
        public static Task<RespuestaApi<List<Notificacion>>> ListarAsync(int usuarioId) =>
            ApiCliente.GetAsync<List<Notificacion>>($"notificaciones/{usuarioId}");

        public static Task<RespuestaApi<object>> MarcarLeidaAsync(int id) =>
            ApiCliente.PatchAsync<object>($"notificaciones/{id}/leida", null);

        public static Task<RespuestaApi<object>> EliminarAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"notificaciones/{id}");
    }
}
