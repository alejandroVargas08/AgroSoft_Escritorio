using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public static class UnidadesService
    {
        public static Task<RespuestaApi<object>> CambiarEstadoLoteAsync(int id, string estado) =>
            ApiCliente.PatchAsync<object>($"territorio/lotes/{id}/estado", new { nuevoEstado = estado });

        public static Task<RespuestaApi<object>> CambiarEstadoSubloteAsync(int id, string estado) =>
            ApiCliente.PatchAsync<object>($"territorio/sublotes/{id}/estado", new { nuevoEstado = estado });

        public static Task<RespuestaApi<object>> AsignarProgramaAsync(int loteId, int? programaId) =>
            ApiCliente.PatchAsync<object>($"territorio/lotes/{loteId}/programa", new { programaFormacionId = programaId });

        public static Task<RespuestaApi<object>> EliminarLoteAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"territorio/lotes/{id}");

        public static Task<RespuestaApi<object>> EliminarSubloteAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"territorio/sublotes/{id}");
    }
}
