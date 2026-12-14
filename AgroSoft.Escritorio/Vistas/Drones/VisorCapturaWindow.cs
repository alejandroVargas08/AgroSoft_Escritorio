using System.Globalization;
using AgroSoft.Escritorio.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AgroSoft.Escritorio.Vistas.Comun;

namespace AgroSoft.Escritorio.Vistas.Drones;

public class VisorCapturaWindow : Window
{
    private static readonly string[] Bandas = { "RGB", "G", "R", "RE", "NIR" };

    private readonly int vueloId;
    private readonly Captura captura;
    private readonly ContentControl imagen = new();
    private readonly WrapPanel botones = new() { ItemSpacing = 4, LineSpacing = 4 };
    private string banda;

    public VisorCapturaWindow() : this(0, new Captura())
    {
    }

    public VisorCapturaWindow(int vueloId, Captura captura)
    {
        this.vueloId = vueloId;
        this.captura = captura;
        banda = captura.Archivos.ContainsKey("RGB") ? "RGB" : System.Array.Find(Bandas, b => captura.Archivos.ContainsKey(b)) ?? "RGB";

        Title = $"Captura {captura.NumeroCaptura}";
        Width = 620;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiDron.C("#FFFFFF");

        var panel = new StackPanel { Margin = new Thickness(24), Spacing = 12 };
        panel.Children.Add(UiDron.T($"Captura {captura.NumeroCaptura}", 18, UiDron.Texto, FontWeight.Bold));
        panel.Children.Add(botones);
        panel.Children.Add(new Border { CornerRadius = new CornerRadius(8), ClipToBounds = true, Child = imagen });

        var altitud = captura.AltitudRelativaM is double a ? $"{a.ToString("0.0", CultureInfo.InvariantCulture)} m" : "—";
        var ubicacion = captura.Ubicacion is { } u
            ? $"{u.Latitud.ToString("0.000000", CultureInfo.InvariantCulture)}, {u.Longitud.ToString("0.000000", CultureInfo.InvariantCulture)}"
            : "Sin GPS";
        panel.Children.Add(UiDron.Rejilla(2, 8, new Control[] { UiDron.Dato("Tomada", UiDron.FechaHora(captura.TomadaEn)), UiDron.Dato("Altitud", altitud) }));
        panel.Children.Add(UiDron.Dato("Ubicación", ubicacion));
        if (!captura.Completa)
        {
            panel.Children.Add(UiDron.Aviso($"Faltan las bandas {string.Join(", ", captura.BandasFaltantes)}. Esta captura no entrará en el análisis hasta que se suban.", "aviso"));
        }
        Content = new ScrollViewer { Content = panel, MaxHeight = 820 };
        Pintar();
        ModalSuperpuesto.Preparar(this);
    }

    private void Pintar()
    {
        botones.Children.Clear();
        foreach (var b in Bandas)
        {
            var boton = new Button { Content = b, Tag = b, IsEnabled = captura.Archivos.ContainsKey(b) };
            boton.Classes.Add("chip");
            boton.Classes.Set("activo", b == banda);
            boton.Click += (_, _) =>
            {
                banda = b;
                Pintar();
            };
            botones.Children.Add(boton);
        }
        var b2 = banda;
        imagen.Content = UiDron.Imagen($"visor-{vueloId}-{captura.Id}-{b2}",
            () => ApiCliente.BytesAsync($"vuelos/{vueloId}/capturas/{captura.Id}/imagen?banda={b2}&tamano=completa"),
            400, Stretch.Uniform, "#000000");
    }
}
