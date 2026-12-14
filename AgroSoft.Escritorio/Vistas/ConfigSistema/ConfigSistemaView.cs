using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.ConfigSistema;

public static class UiConfigSistema
{
    private static readonly CultureInfo Colombia = new("es-CO");

    public static string FechaHora(string? valor) =>
        DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var f)
            ? f.ToLocalTime().ToString("dd MMM yyyy, h:mm tt", Colombia)
            : "—";

    public static Border Estado(bool activo) => activo
        ? UiDron.Badge("Activa", "#569058", "#FFFFFF")
        : UiDron.Badge("Inactiva", UiDron.MutedFondo, UiDron.Muted);

    public static Border Si(bool valor, string si, string no) => valor
        ? UiDron.Badge(si, "#DBEAFE", "#1D4ED8")
        : UiDron.Badge(no, UiDron.MutedFondo, UiDron.Muted);

    public static Control Dato(string etiqueta, string valor)
    {
        var panel = new StackPanel { Spacing = 0 };
        var v = UiDron.T(valor, 13, UiDron.Texto, FontWeight.SemiBold);
        v.TextTrimming = TextTrimming.CharacterEllipsis;
        panel.Children.Add(v);
        panel.Children.Add(UiDron.T(etiqueta, 11, UiDron.Muted));
        return panel;
    }
}

public class ConfigSistemaView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 0 };

    private List<ConfigGlobalIot> configuraciones = new();
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public ConfigSistemaView()
    {
        Content = raiz;
        DetachedFromVisualTree += (_, _) => visible = false;
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var r = await ConfigSistemaService.ListarAsync();
        configuraciones = (r.Dato ?? new List<ConfigGlobalIot>()).OrderBy(c => c.Id).ToList();
        error = r.Ok ? null : string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo cargar la configuración del sistema." : r.Mensaje;
        cargando = false;
        if (!visible) return;
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task AbrirAsync(ConfigGlobalIot? config)
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new ConfigGlobalWindow(config).ShowDialog<bool>(ventana);
        if (guardado) await CargarAsync();
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var acciones = new Control[] { UiDron.Btn("Nueva conexión", "primary", Ico.Mas, clic: () => _ = AbrirAsync(null)) };
        var cabecera = UiDron.Cabecera("Config. Sistema", "Configuración global del sistema", null, acciones);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        var resumen = UiDron.Rejilla(3, 12, new Control[]
        {
            UiDron.StatCard(Ico.Info, "Conexiones al broker", UiDron.T(configuraciones.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.CheckCirculo, "Activas", UiDron.T(configuraciones.Count(c => c.Activo).ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
            UiDron.StatCard(Ico.Info, "Con auto-descubrimiento", UiDron.T(configuraciones.Count(c => c.AutoDiscover).ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
        });
        resumen.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(resumen);

        var titulo = UiDron.T("Broker MQTT de sensores", 16, UiDron.Texto, FontWeight.SemiBold);
        titulo.Margin = new Thickness(0, 0, 0, 4);
        raiz.Children.Add(titulo);
        var nota = UiDron.T("Datos de conexión que usa el sistema para recibir las lecturas de los sensores. La contraseña nunca se muestra.", 12, UiDron.Muted);
        nota.Margin = new Thickness(0, 0, 0, 16);
        raiz.Children.Add(nota);

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }
        if (cargando)
        {
            var t = UiDron.T("Cargando configuración...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        if (!cargando && configuraciones.Count == 0 && error == null)
        {
            raiz.Children.Add(UiCultivo.Vacio(Ico.Info, "Sin conexiones configuradas", "Agrega los datos del broker MQTT con el botón Nueva conexión."));
            return;
        }

        raiz.Children.Add(UiDron.Rejilla(2, 12, configuraciones.Select(Tarjeta)));
    }

    private Control Tarjeta(ConfigGlobalIot config)
    {
        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 12) };
        var titulo = UiDron.T(config.Nombre, 15, UiDron.Texto, FontWeight.SemiBold);
        titulo.TextTrimming = TextTrimming.CharacterEllipsis;
        arriba.Children.Add(titulo);
        var estado = UiConfigSistema.Estado(config.Activo);
        estado.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(estado, 1);
        arriba.Children.Add(estado);

        var datos = UiDron.Rejilla(2, 12, new Control[]
        {
            UiConfigSistema.Dato("Agente (host)", config.Agente),
            UiConfigSistema.Dato("Puerto", config.Puerto.ToString()),
            UiConfigSistema.Dato("Protocolo", config.Protocolo),
            UiConfigSistema.Dato("Usuario", config.NombreUsuario),
            UiConfigSistema.Dato("Contraseña", "••••••••"),
            UiConfigSistema.Dato("Prefijo de tema", string.IsNullOrWhiteSpace(config.PrefijoTema) ? "—" : config.PrefijoTema),
        });
        datos.Margin = new Thickness(0, 0, 0, 12);

        var insignias = new WrapPanel { ItemSpacing = 6, LineSpacing = 6, Margin = new Thickness(0, 0, 0, 8) };
        insignias.Children.Add(UiConfigSistema.Si(config.AutoDiscover, "Auto-descubrimiento", "Sin auto-descubrimiento"));
        insignias.Children.Add(UiConfigSistema.Si(config.SensoresPredeterminadosInicializados, "Sensores iniciales creados", "Sensores iniciales pendientes"));

        var panel = new StackPanel();
        panel.Children.Add(arriba);
        panel.Children.Add(datos);
        panel.Children.Add(insignias);
        panel.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 8, 0, 0),
            Child = UiDron.T($"Actualizada: {UiConfigSistema.FechaHora(config.ActualizadoEn ?? config.CreadoEn)}", 11, UiDron.Muted),
        });

        var tarjeta = new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            Child = panel,
        };
        tarjeta.PointerEntered += (_, _) => tarjeta.BoxShadow = BoxShadows.Parse("0 4 6 -1 #1A000000");
        tarjeta.PointerExited += (_, _) => tarjeta.BoxShadow = default;
        return UiCultivo.Clic(tarjeta, () => _ = AbrirAsync(config));
    }
}
