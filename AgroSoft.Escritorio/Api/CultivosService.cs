using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class Cultivo
    {
        public int Id { get; set; }
        public string NombreCultivo { get; set; } = string.Empty;
        public string TipoCultivo { get; set; } = string.Empty;
        public int LoteId { get; set; }
        public int? SubLoteId { get; set; }
        public string? FechaSiembra { get; set; }
        public string? FechaFinalizacion { get; set; }
        public double CostoTotal { get; set; }
        public string Estado { get; set; } = "activo";
        public double? AreaM2 { get; set; }
        public double? CostoEstimado { get; set; }
    }

    public class Cosecha
    {
        public int Id { get; set; }
        public int ProductoAgroId { get; set; }
        public int CultivoId { get; set; }
        public int LoteId { get; set; }
        public int? SubLoteId { get; set; }
        public string Calidad { get; set; } = string.Empty;
        public double CantidadKg { get; set; }
        public double StockDisponibleKg { get; set; }
        public double PrecioSugeridoKg { get; set; }
        public string? Destino { get; set; }
        public string? Responsable { get; set; }
        public string? Observaciones { get; set; }
        public string? FechaCosecha { get; set; }
        public double? Cantidad { get; set; }
        public string? Unidad { get; set; }
    }

    public class ProductoAgro
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public class ActividadCultivo
    {
        public int Id { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string? Subtipo { get; set; }
        public string? Fecha { get; set; }
        public string Estado { get; set; } = string.Empty;
    }

    public static class PermisosCultivo
    {
        public const string Gestionar = "cultivos.gestionar";
    }

    public static class CultivosService
    {
        public static Task<RespuestaApi<List<Cultivo>>> ListarPorLoteAsync(int loteId) =>
            ApiCliente.GetAsync<List<Cultivo>>($"cultivos?loteId={loteId}");

        public static Task<RespuestaApi<Cultivo>> ObtenerAsync(int id) =>
            ApiCliente.GetAsync<Cultivo>($"cultivos/{id}");

        public static async Task<List<Cultivo>> ListarDeLotesAsync(IEnumerable<int> loteIds)
        {
            var respuestas = await Task.WhenAll(loteIds.Select(ListarPorLoteAsync));
            return respuestas.SelectMany(r => r.Dato ?? new List<Cultivo>()).ToList();
        }

        public static Task<RespuestaApi<Cultivo>> CrearAsync(string nombreCultivo, string tipoCultivo, int loteId, int? subLoteId,
            string fechaSiembra, string? fechaFinalizacion, double? costoEstimado) =>
            ApiCliente.PostAsync<Cultivo>("cultivos", new
            {
                nombreCultivo,
                tipoCultivo,
                loteId,
                subLoteId,
                fechaSiembra,
                fechaFinalizacion,
                costoEstimado,
            });

        public static Task<RespuestaApi<Cultivo>> ActualizarAsync(int id, Dictionary<string, object> cambios) =>
            ApiCliente.PatchAsync<Cultivo>($"cultivos/{id}", cambios);

        public static Task<RespuestaApi<List<Cosecha>>> CosechasAsync() =>
            ApiCliente.GetAsync<List<Cosecha>>("loteProduccion");

        public static Task<RespuestaApi<List<Cosecha>>> CosechasDeCultivoAsync(int cultivoId) =>
            ApiCliente.GetAsync<List<Cosecha>>($"loteProduccion?cultivoId={cultivoId}");

        public static Task<RespuestaApi<Cosecha>> RegistrarCosechaAsync(object datos) =>
            ApiCliente.PostAsync<Cosecha>("loteProduccion", datos);

        public static Task<RespuestaApi<List<ProductoAgro>>> ProductosAsync() =>
            ApiCliente.GetAsync<List<ProductoAgro>>("productos-agro");

        public static Task<RespuestaApi<List<ActividadCultivo>>> ActividadesAsync(int cultivoId) =>
            ApiCliente.GetAsync<List<ActividadCultivo>>($"actividades/cultivo/{cultivoId}");
    }
}
