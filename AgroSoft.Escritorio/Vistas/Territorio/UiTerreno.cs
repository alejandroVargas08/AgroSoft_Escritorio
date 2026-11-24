using System.Globalization;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Territorio;

public static class IcoTerreno
{
    public const string Mapa = "Map";
    public const string Deshacer = "Undo2";
    public const string Reiniciar = "RotateCcw";
    public const string Guardar = "Save";
}

public static class UiTerreno
{
    public static readonly string[] Paleta = { "#2D7A3E", "#F59E0B", "#10B981", "#3B82F6", "#8B5CF6" };

    private static readonly CultureInfo Colombia = new("es-CO");

    public static string Ha(double valor) => valor.ToString("#,##0.##", Colombia);

    public static string M2(double valor) => valor.ToString("#,##0", Colombia);

    public static Border Estado(string estado) => estado switch
    {
        "activo" => UiDron.Badge("Activo", "#569058", "#FFFFFF"),
        "inactivo" => UiDron.Badge("Inactivo", UiDron.MutedFondo, UiDron.Muted),
        "en_preparacion" => UiDron.Badge("En preparación", "#FFF3E0", "#F16C07"),
        _ => UiDron.Badge(estado, UiDron.MutedFondo, UiDron.Muted),
    };

    public static Border Encabezado(Control contenido) => new()
    {
        Background = UiDron.C(UiDron.MutedFondo),
        Padding = new Thickness(12),
        Child = contenido,
    };

    public static Border CardSinRelleno(Control contenido)
    {
        var tarjeta = UiDron.Card(contenido, new Thickness(0));
        tarjeta.ClipToBounds = true;
        return tarjeta;
    }

    public static StackPanel Campo(string etiqueta, Control control)
    {
        var panel = new StackPanel { Spacing = 4 };
        var t = new TextBlock { Text = etiqueta };
        t.Classes.Add("etiquetaForm");
        panel.Children.Add(t);
        panel.Children.Add(control);
        return panel;
    }

    public static TextBox Texto(string placeholder = "")
    {
        var caja = new TextBox { PlaceholderText = placeholder };
        caja.Classes.Add("formulario");
        return caja;
    }

    public static ComboBox Combo()
    {
        var combo = new ComboBox { HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
        combo.Classes.Add("formulario");
        return combo;
    }

    public static ComboBoxItem Opcion(string texto, object? valor) => new() { Content = texto, Tag = valor };

    public static Border SoloLectura(string texto) => new()
    {
        Background = UiDron.C(UiDron.MutedFondo),
        BorderBrush = UiDron.C(UiDron.Borde),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(12, 0),
        Height = 40,
        Child = UiDron.T(texto, 14),
    };

    public static void Soltar(Control control)
    {
        switch (control.Parent)
        {
            case Panel panel:
                panel.Children.Remove(control);
                break;
            case Border borde:
                borde.Child = null;
                break;
            case ContentControl contenido:
                contenido.Content = null;
                break;
            case Decorator decorador:
                decorador.Child = null;
                break;
        }
    }

    public static IBrush Tinte(string hex, string alfa) => UiDron.C("#" + alfa + hex.TrimStart('#'));
}
