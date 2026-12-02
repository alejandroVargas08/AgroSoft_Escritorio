using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Biometria;

public enum TipoResultadoBiometria { Capturado, Reconocido, Cancelado, Error }

public class ResultadoBiometria
{
    public TipoResultadoBiometria Tipo { get; init; }
    public string[] Fotos { get; init; } = Array.Empty<string>();
    public string Mensaje { get; init; } = string.Empty;

    /// <summary>Clase que reconoció el modelo de Teachable Machine (el correo del integrante o "Nadie").</summary>
    public string Clase { get; init; } = string.Empty;

    /// <summary>Seguridad del modelo, de 0 a 1.</summary>
    public double Confianza { get; init; }
}

public static class ServidorBiometria
{
    private static readonly string Carpeta = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "wwwroot", "biometria"));

    public static async Task<ResultadoBiometria> CapturarAsync(string modo, string accion, Func<Uri, bool> mostrar, CancellationToken cancelar, string? modelo = null)
    {
        if (!File.Exists(Path.Combine(Carpeta, "index.html")))
        {
            return Error("No se encontró la página de captura (wwwroot/biometria/index.html).");
        }

        var raiz = $"http://localhost:{PuertoLibre()}/";
        using var servidor = new HttpListener();
        servidor.Prefixes.Add(raiz);
        try
        {
            servidor.Start();
        }
        catch (HttpListenerException)
        {
            return Error("No se pudo iniciar el servidor local de captura.");
        }

        var resultado = new TaskCompletionSource<ResultadoBiometria>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registro = cancelar.Register(() => resultado.TrySetResult(new ResultadoBiometria { Tipo = TipoResultadoBiometria.Cancelado }));
        var atencion = AtenderAsync(servidor, resultado);

        var extra = string.IsNullOrWhiteSpace(modelo) ? string.Empty : $"&modelo={Uri.EscapeDataString(modelo)}";
        if (!mostrar(new Uri($"{raiz}index.html?modo={modo}&accion={accion}{extra}")))
        {
            resultado.TrySetResult(Error("No se pudo abrir la cámara."));
        }

        var final = await resultado.Task;
        servidor.Stop();
        try
        {
            await atencion;
        }
        catch (Exception)
        {
        }
        return final;
    }

    private static async Task AtenderAsync(HttpListener servidor, TaskCompletionSource<ResultadoBiometria> resultado)
    {
        while (servidor.IsListening && !resultado.Task.IsCompleted)
        {
            HttpListenerContext contexto;
            try
            {
                contexto = await servidor.GetContextAsync();
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }

            try
            {
                var ruta = contexto.Request.Url?.AbsolutePath ?? "/";
                if (contexto.Request.HttpMethod == "POST" && ruta == "/resultado")
                {
                    using var lector = new StreamReader(contexto.Request.InputStream, Encoding.UTF8);
                    var texto = await lector.ReadToEndAsync();
                    await ResponderAsync(contexto.Response, 200, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("ok"));
                    resultado.TrySetResult(Interpretar(texto));
                }
                else
                {
                    await ServirArchivoAsync(contexto.Response, ruta);
                }
            }
            catch (Exception ex) when (ex is IOException or HttpListenerException or ObjectDisposedException)
            {
            }
        }
    }

    private static async Task ServirArchivoAsync(HttpListenerResponse respuesta, string ruta)
    {
        var relativa = ruta == "/" ? "index.html" : Uri.UnescapeDataString(ruta.TrimStart('/'));
        var archivo = Path.GetFullPath(Path.Combine(Carpeta, relativa));
        if (!archivo.StartsWith(Carpeta, StringComparison.Ordinal) || !File.Exists(archivo))
        {
            await ResponderAsync(respuesta, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("No encontrado"));
            return;
        }
        await ResponderAsync(respuesta, 200, TipoContenido(archivo), await File.ReadAllBytesAsync(archivo));
    }

    private static async Task ResponderAsync(HttpListenerResponse respuesta, int estado, string tipo, byte[] datos)
    {
        respuesta.StatusCode = estado;
        respuesta.ContentType = tipo;
        respuesta.Headers["Cache-Control"] = "no-store";
        respuesta.ContentLength64 = datos.Length;
        await respuesta.OutputStream.WriteAsync(datos);
        respuesta.Close();
    }

    private static string TipoContenido(string archivo) => Path.GetExtension(archivo).ToLowerInvariant() switch
    {
        ".html" => "text/html; charset=utf-8",
        ".js" => "application/javascript; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        ".json" => "application/json; charset=utf-8",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        _ => "application/octet-stream",
    };

    private static ResultadoBiometria Interpretar(string texto)
    {
        try
        {
            using var json = JsonDocument.Parse(texto);
            var raiz = json.RootElement;
            var tipo = raiz.TryGetProperty("tipo", out var t) ? t.GetString() : null;
            if (tipo == "capturado" && raiz.TryGetProperty("fotos", out var fotos) && fotos.ValueKind == JsonValueKind.Array)
            {
                return new ResultadoBiometria
                {
                    Tipo = TipoResultadoBiometria.Capturado,
                    Fotos = fotos.EnumerateArray().Select(f => f.GetString() ?? string.Empty).Where(f => f.Length > 0).ToArray(),
                };
            }
            if (tipo == "reconocido")
            {
                return new ResultadoBiometria
                {
                    Tipo = TipoResultadoBiometria.Reconocido,
                    Clase = raiz.TryGetProperty("clase", out var c) ? c.GetString() ?? string.Empty : string.Empty,
                    Confianza = raiz.TryGetProperty("confianza", out var n) && n.TryGetDouble(out var v) ? v : 0,
                };
            }
            if (tipo == "error")
            {
                return Error(raiz.TryGetProperty("mensaje", out var m) ? m.GetString() ?? "Ocurrió un error." : "Ocurrió un error.");
            }
            return new ResultadoBiometria { Tipo = TipoResultadoBiometria.Cancelado };
        }
        catch (JsonException)
        {
            return Error("La página de captura devolvió datos no válidos.");
        }
    }

    private static int PuertoLibre()
    {
        var escucha = new TcpListener(IPAddress.Loopback, 0);
        escucha.Start();
        var puerto = ((IPEndPoint)escucha.LocalEndpoint).Port;
        escucha.Stop();
        return puerto;
    }

    private static ResultadoBiometria Error(string mensaje) => new() { Tipo = TipoResultadoBiometria.Error, Mensaje = mensaje };
}
