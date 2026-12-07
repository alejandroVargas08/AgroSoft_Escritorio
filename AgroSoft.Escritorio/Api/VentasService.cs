using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class Venta
    {
        public int Id { get; set; }
        public string Estado { get; set; } = string.Empty;
    }

    public class VentaDetalle
    {
        public int Id { get; set; }
        public int VentaId { get; set; }
        public int? CultivoId { get; set; }
        public double CantidadKg { get; set; }
        public double PrecioUnitarioKg { get; set; }
    }

    public static class PermisosFinanzas
    {
        public const string Ver = "finanzas.ver";
    }

    public static class VentasService
    {
        public static Task<RespuestaApi<List<Venta>>> ListarAsync() =>
            ApiCliente.GetAsync<List<Venta>>("ventas");

        public static Task<RespuestaApi<List<VentaDetalle>>> DetallesAsync() =>
            ApiCliente.GetAsync<List<VentaDetalle>>("ventas-detalles");
    }
}
