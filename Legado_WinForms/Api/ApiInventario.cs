using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Trabajo_Janier
{
    public sealed record InsumoInventario(
        int Id,
        string Nombre,
        string PresentacionTipo,
        string UnidadUso,
        decimal FactorConversionUso,
        decimal StockPresentacion,
        decimal StockUso,
        decimal StockReservado,
        decimal StockDisponible,
        decimal StockMinimo,
        string Estado,
        string TipoInsumo,
        int AlmacenId,
        int? ProveedorId,
        int CategoriaId,
        decimal ValorInventario,
        decimal? VidaUtilHoras,
        decimal? HorasUsadas);

    public sealed record AlmacenInventario(int Id, string Nombre, string? Ubicacion);

    public sealed record CatalogoInventario(int Id, string Nombre);

    public sealed record MovimientoInventario(
        int Id,
        int InsumoId,
        string Tipo,
        decimal CantidadPresentacion,
        decimal CantidadUso,
        decimal CostoTotal,
        string? Descripcion,
        int UsuarioId,
        int? AlmacenOrigenId,
        int? AlmacenDestinoId,
        DateTime? Fecha);

    public sealed record UsuarioInventario(int Id, string Nombre, string? Apellido);

    public static class ApiInventario
    {
        private static readonly HttpClient Cliente = new()
        {
            BaseAddress = new Uri(ApiAuth.UrlBase),
            Timeout = TimeSpan.FromSeconds(60)
        };

        private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web);

        private static int? miUsuarioId;

        private static HttpRequestMessage CrearSolicitud(HttpMethod metodo, string ruta, object? cuerpo = null)
        {
            var solicitud = new HttpRequestMessage(metodo, ruta);
            if (cuerpo != null)
            {
                solicitud.Content = JsonContent.Create(cuerpo);
            }
            solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Sesion.Token);
            return solicitud;
        }

        public static Task<List<InsumoInventario>> InsumosAsync() => ListarAsync<InsumoInventario>("inventario/insumos");

        public static Task<List<AlmacenInventario>> AlmacenesAsync() => ListarAsync<AlmacenInventario>("inventario/almacenes");

        public static Task<List<CatalogoInventario>> CategoriasAsync() => ListarAsync<CatalogoInventario>("inventario/categorias");

        public static Task<List<CatalogoInventario>> ProveedoresAsync() => ListarAsync<CatalogoInventario>("inventario/proveedores");

        public static Task<List<MovimientoInventario>> MovimientosAsync() => ListarAsync<MovimientoInventario>("inventario/movimientos");

        public static async Task<ResultadoOperacion> RegistrarMovimientoAsync(object movimiento)
        {
            using var solicitud = CrearSolicitud(HttpMethod.Post, "inventario/movimientos", movimiento);
            using var respuesta = await Cliente.SendAsync(solicitud);
            if (respuesta.IsSuccessStatusCode)
            {
                return new ResultadoOperacion(true, string.Empty);
            }
            return new ResultadoOperacion(false, LeerMensaje(await respuesta.Content.ReadAsStringAsync()));
        }

        public static async Task<int> MiUsuarioIdAsync()
        {
            if (miUsuarioId.HasValue)
            {
                return miUsuarioId.Value;
            }

            var perfil = await ApiPerfil.ObtenerAsync();
            miUsuarioId = perfil.Id;
            return perfil.Id;
        }

        public static async Task<Dictionary<int, string>> NombresUsuariosAsync()
        {
            var nombres = new Dictionary<int, string>();

            try
            {
                foreach (var usuario in await ListarAsync<UsuarioInventario>("usuarios"))
                {
                    nombres[usuario.Id] = $"{usuario.Nombre} {usuario.Apellido}".Trim();
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException or TaskCanceledException or JsonException)
            {
            }

            try
            {
                nombres[await MiUsuarioIdAsync()] = Sesion.Nombre;
            }
            catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException or TaskCanceledException or JsonException)
            {
            }

            return nombres;
        }

        private static async Task<List<T>> ListarAsync<T>(string ruta)
        {
            using var solicitud = CrearSolicitud(HttpMethod.Get, ruta);
            using var respuesta = await Cliente.SendAsync(solicitud);
            string texto = await respuesta.Content.ReadAsStringAsync();

            if (!respuesta.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(LeerMensaje(texto));
            }

            return JsonSerializer.Deserialize<List<T>>(texto, Opciones) ?? new List<T>();
        }

        private static string LeerMensaje(string texto)
        {
            try
            {
                using var json = JsonDocument.Parse(texto);
                if (!json.RootElement.TryGetProperty("message", out var mensaje))
                {
                    return "No fue posible completar la solicitud.";
                }

                if (mensaje.ValueKind == JsonValueKind.Array && mensaje.GetArrayLength() > 0)
                {
                    return mensaje[0].GetString() ?? "Datos no válidos.";
                }

                return mensaje.GetString() ?? "No fue posible completar la solicitud.";
            }
            catch (JsonException)
            {
                return "El servidor no pudo procesar la solicitud.";
            }
        }
    }
}