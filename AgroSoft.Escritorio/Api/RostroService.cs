using System.Text.Json;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class EstadoReconocimiento
    {
        public int Usuarios { get; set; }
        public int FotosReferencia { get; set; }
        public bool Listo { get; set; }
    }

    public static class RostroService
    {
        public static async Task<bool?> TieneRostroAsync()
        {
            var r = await ApiCliente.GetAsync<JsonElement>("usuarios/mi-rostro");
            if (!r.Ok || r.Dato.ValueKind != JsonValueKind.Object) return null;
            return r.Dato.TryGetProperty("fotos", out var fotos) && fotos.ValueKind == JsonValueKind.True;
        }

        public static Task<RespuestaApi<object>> GuardarRostroAsync(string[] fotos) =>
            ApiCliente.PostAsync<object>("usuarios/mi-rostro", new { fotos });

        public static Task<RespuestaApi<object>> AgregarReferenciaAsync(string[] fotos) =>
            ApiCliente.PostAsync<object>("usuarios/rostros/referencias", new { fotos });

        public static Task<RespuestaApi<EstadoReconocimiento>> EstadoAsync() =>
            ApiCliente.GetAsync<EstadoReconocimiento>("usuarios/rostros/estado");
    }
}
