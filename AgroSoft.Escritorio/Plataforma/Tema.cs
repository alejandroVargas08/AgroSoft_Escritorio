using System;
using System.IO;
using System.Text.Json;
using AgroSoft.Escritorio.Api;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;

namespace AgroSoft.Escritorio.Plataforma;

/// <summary>
/// Apariencia de la app, igual que en la web: modo claro / nocturno y menú
/// completo o solo iconos. Se guarda en %APPDATA%/AgroSoft/apariencia.json.
///
/// Las vistas se arman en código con colores hex ("#FFFFFF", "#1A2E1A"...).
/// En vez de tocar cada vista, los helpers de UiDron pasan esos colores por
/// <see cref="Fondo"/> y <see cref="Tinta"/>, que de noche los convierten:
/// los fondos claros pasan a superficies oscuras (o a un velo del color, para
/// que los difuminados sigan siendo difuminados) y los textos oscuros se aclaran.
/// </summary>
public static class Tema
{
    private static string Archivo => Path.Combine(Preferencias.Carpeta, "apariencia.json");

    public static bool Oscuro { get; private set; }
    public static bool MenuCompacto { get; private set; }

    /// <summary>Avisa a la ventana principal para que vuelva a dibujar la vista abierta.</summary>
    public static event Action? Cambio;

    // Superficies del modo nocturno, las mismas de la web
    public const string FondoOscuro = "#0F1511";
    public const string TarjetaOscura = "#172019";
    public const string MutedOscuro = "#212C23";
    public const string TextoClaro = "#E3ECE4";
    public const string MutedClaro = "#9DB09E";

    private record Guardado(bool oscuro, bool menuCompacto);

    public static void Cargar()
    {
        try
        {
            if (File.Exists(Archivo))
            {
                var g = JsonSerializer.Deserialize<Guardado>(File.ReadAllText(Archivo));
                if (g != null)
                {
                    Oscuro = g.oscuro;
                    MenuCompacto = g.menuCompacto;
                }
            }
        }
        catch (Exception)
        {
            // Si el archivo está dañado se arranca en claro
        }
        Aplicar();
    }

    public static void AlternarModo()
    {
        Oscuro = !Oscuro;
        Guardar();
        Aplicar();
        Cambio?.Invoke();
    }

    public static void AlternarMenu()
    {
        MenuCompacto = !MenuCompacto;
        Guardar();
    }

    private static void Guardar()
    {
        try
        {
            Directory.CreateDirectory(Preferencias.Carpeta);
            File.WriteAllText(Archivo, JsonSerializer.Serialize(new Guardado(Oscuro, MenuCompacto)));
        }
        catch (Exception)
        {
        }
    }

    private static void Aplicar()
    {
        if (Application.Current is { } app) app.RequestedThemeVariant = Oscuro ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    // ── Conversión de colores ────────────────────────────────────────────

    /// <summary>Color de fondo: los claros se vuelven superficies oscuras o velos del color.</summary>
    public static string Fondo(string hex)
    {
        if (!Oscuro || !Leer(hex, out var a, out var r, out var g, out var b)) return hex;
        var luz = Luz(r, g, b);
        if (luz < 0.80) return hex; // los fondos medios y oscuros (botones sólidos, velos de color) se quedan
        var saturacion = Max(r, g, b) - Min(r, g, b);
        string oscuro;
        if (saturacion < 18)
        {
            // Blancos y grises claros: tarjeta o fondo apagado
            oscuro = luz > 0.97 ? TarjetaOscura : MutedOscuro;
        }
        else
        {
            // Pastel (#FEE2E2, #DBEAFE...): un velo oscuro del mismo color
            var (cr, cg, cb) = ColorPuro(r, g, b);
            oscuro = Mezcla(TarjetaOscura, cr, cg, cb, 0.22);
        }
        // Un claro con transparencia (#4DE8F0E6) conserva su transparencia, ya en oscuro
        return a < 255 ? $"#{a:X2}{oscuro.TrimStart('#')}" : oscuro;
    }

    /// <summary>Color de texto o icono: los oscuros se aclaran; el blanco se queda.</summary>
    public static string Tinta(string hex)
    {
        if (!Oscuro || !Leer(hex, out var a, out var r, out var g, out var b)) return hex;
        var luz = Luz(r, g, b);
        var saturacion = Max(r, g, b) - Min(r, g, b);
        if (luz > 0.6) return hex; // blanco y claros: ya se leen sobre oscuro
        if (saturacion < 40)
        {
            // Grises y verdes casi neutros: texto principal o secundario
            return luz < 0.3 ? TextoClaro : MutedClaro;
        }
        // Colores (rojo, azul, verde, naranja...): una versión más clara
        return Aclarar(r, g, b, luz < 0.35 ? 0.5 : 0.3, a);
    }

    public static IBrush PincelFondo(string hex) => new SolidColorBrush(Color.Parse(Fondo(hex)));
    public static IBrush PincelTinta(string hex) => new SolidColorBrush(Color.Parse(Tinta(hex)));

    private static bool Leer(string hex, out int a, out int r, out int g, out int b)
    {
        a = 255; r = g = b = 0;
        if (string.IsNullOrEmpty(hex) || hex[0] != '#') return false;
        try
        {
            var c = Color.Parse(hex);
            a = c.A; r = c.R; g = c.G; b = c.B;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static double Luz(int r, int g, int b) => (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
    private static int Max(int a, int b, int c) => Math.Max(a, Math.Max(b, c));
    private static int Min(int a, int b, int c) => Math.Min(a, Math.Min(b, c));

    private static (int, int, int) ColorPuro(int r, int g, int b)
    {
        var dr = 255 - r; var dg = 255 - g; var db = 255 - b;
        var m = Math.Max(1, Max(dr, dg, db));
        return (255 - dr * 255 / m, 255 - dg * 255 / m, 255 - db * 255 / m);
    }

    private static string Mezcla(string baseHex, int r, int g, int b, double peso)
    {
        var c = Color.Parse(baseHex);
        int M(int x, int y) => (int)Math.Round(x * (1 - peso) + y * peso);
        return $"#{M(c.R, r):X2}{M(c.G, g):X2}{M(c.B, b):X2}";
    }

    private static string Aclarar(int r, int g, int b, double peso, int a)
    {
        int M(int x) => (int)Math.Round(x * (1 - peso) + 255 * peso);
        return a < 255 ? $"#{a:X2}{M(r):X2}{M(g):X2}{M(b):X2}" : $"#{M(r):X2}{M(g):X2}{M(b):X2}";
    }
}
