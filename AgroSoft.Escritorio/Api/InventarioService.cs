using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class Insumo
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string PresentacionTipo { get; set; } = string.Empty;
        public string UnidadUso { get; set; } = string.Empty;
        public double FactorConversionUso { get; set; } = 1;
        public double StockPresentacion { get; set; }
        public double StockUso { get; set; }
        public double StockReservado { get; set; }
        public double StockDisponible { get; set; }
        public double StockMinimo { get; set; }
        public string Estado { get; set; } = "activo";
        public string TipoInsumo { get; set; } = "consumible";
        public int AlmacenId { get; set; }
        public int ProveedorId { get; set; }
        public int CategoriaId { get; set; }
        public double ValorInventario { get; set; }
        public double? CostoAdquisicion { get; set; }
        public double? ValorResidual { get; set; }
        public double? VidaUtilHoras { get; set; }
        public double? HorasUsadas { get; set; }
        public double? DepreciacionAcumulada { get; set; }

        public bool BajoStock => StockUso <= StockMinimo;
    }

    public class Almacen
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Ubicacion { get; set; }
    }

    public class CategoriaInsumo
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string TipoInsumo { get; set; } = "consumible";
    }

    public class Proveedor
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public class UsuarioMovimiento
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
    }

    public class MovimientoInsumo
    {
        public int Id { get; set; }
        public int InsumoId { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public double CantidadPresentacion { get; set; }
        public double CantidadUso { get; set; }
        public double CostoTotal { get; set; }
        public string? Descripcion { get; set; }
        public int UsuarioId { get; set; }
        public string? Fecha { get; set; }
        public double? StockResultante { get; set; }
        public UsuarioMovimiento? Usuario { get; set; }
    }

    public static class InventarioService
    {
        public static Task<RespuestaApi<List<Insumo>>> InsumosAsync() =>
            ApiCliente.GetAsync<List<Insumo>>("inventario/insumos");

        public static Task<RespuestaApi<List<MovimientoInsumo>>> MovimientosAsync() =>
            ApiCliente.GetAsync<List<MovimientoInsumo>>("inventario/movimientos");

        public static Task<RespuestaApi<List<Almacen>>> AlmacenesAsync() =>
            ApiCliente.GetAsync<List<Almacen>>("inventario/almacenes");

        public static Task<RespuestaApi<List<CategoriaInsumo>>> CategoriasAsync() =>
            ApiCliente.GetAsync<List<CategoriaInsumo>>("inventario/categorias");

        public static Task<RespuestaApi<List<Proveedor>>> ProveedoresAsync() =>
            ApiCliente.GetAsync<List<Proveedor>>("inventario/proveedores");

        public static Task<RespuestaApi<Insumo>> CrearInsumoAsync(object datos) =>
            ApiCliente.PostAsync<Insumo>("inventario/insumos", datos);

        public static Task<RespuestaApi<MovimientoInsumo>> RegistrarMovimientoAsync(int insumoId, string tipo,
            double cantidadUso, double cantidadPresentacion, string? descripcion, int usuarioId) =>
            ApiCliente.PostAsync<MovimientoInsumo>("inventario/movimientos", new
            {
                insumoId,
                tipo,
                cantidadUso,
                cantidadPresentacion,
                descripcion,
                usuarioId,
            });

        public static Task<RespuestaApi<Almacen>> CrearAlmacenAsync(string nombre, string? descripcion, string? ubicacion) =>
            ApiCliente.PostAsync<Almacen>("inventario/almacenes", new { nombre, descripcion, ubicacion });

        public static Task<RespuestaApi<CategoriaInsumo>> CrearCategoriaAsync(string nombre, string? descripcion, string tipoInsumo) =>
            ApiCliente.PostAsync<CategoriaInsumo>("inventario/categorias", new { nombre, descripcion, tipoInsumo });

        public static Task<RespuestaApi<Proveedor>> CrearProveedorAsync(string nombre) =>
            ApiCliente.PostAsync<Proveedor>("inventario/proveedores", new { nombre });
    }
}
