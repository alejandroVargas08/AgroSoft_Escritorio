using System;
using System.Globalization;
using System.Linq;
using System.Text;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Fichas;

public static class UiFicha
{
    public static string Normalizar(string? texto)
    {
        var d = (texto ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(d.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }

    public static string Porcentaje(double fraccion) => $"{(int)Math.Round(Math.Clamp(fraccion, 0, 1) * 100)}%";

    public static string Fechas(FichaFormacion ficha) =>
        $"{UiCultivo.Fecha(ficha.FechaInicio)} – {UiCultivo.Fecha(ficha.FechaFin)}";

    public static Border Estado(string estado) =>
        string.Equals(estado, "activo", StringComparison.OrdinalIgnoreCase)
            ? UiDron.Badge("Activa", "#569058", "#FFFFFF")
            : UiDron.Badge(string.IsNullOrWhiteSpace(estado) ? "Sin datos" : estado, UiDron.MutedFondo, UiDron.Muted);

    public static Control Progreso(double fraccion, string color = "#569058")
    {
        var f = Math.Clamp(fraccion, 0, 1);
        var grid = new Grid
        {
            Height = 8,
            ColumnDefinitions = new ColumnDefinitions
            {
                new ColumnDefinition(f, GridUnitType.Star),
                new ColumnDefinition(1 - f, GridUnitType.Star),
            },
        };
        var pista = new Border { Background = UiDron.C("#E5E7EB"), CornerRadius = new CornerRadius(4) };
        Grid.SetColumnSpan(pista, 2);
        grid.Children.Add(pista);
        grid.Children.Add(new Border { Background = UiDron.C(color), CornerRadius = new CornerRadius(4) });
        return grid;
    }

    public static Control Mini(string etiqueta, string valor, string color = UiDron.Texto)
    {
        var panel = new StackPanel { Spacing = 0, HorizontalAlignment = HorizontalAlignment.Center };
        var numero = UiDron.T(valor, 16, color, FontWeight.Bold);
        numero.HorizontalAlignment = HorizontalAlignment.Center;
        var texto = UiDron.T(etiqueta, 11, UiDron.Muted);
        texto.HorizontalAlignment = HorizontalAlignment.Center;
        panel.Children.Add(numero);
        panel.Children.Add(texto);
        return panel;
    }

    public static Border Fila(Control contenido, Action? clic)
    {
        var borde = new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12),
            Child = contenido,
        };
        if (clic != null)
        {
            borde.PointerEntered += (_, _) => borde.Background = UiDron.C("#F9FAFB");
            borde.PointerExited += (_, _) => borde.Background = UiDron.C("#FFFFFF");
            return (Border)UiCultivo.Clic(borde, clic);
        }
        return borde;
    }
}
