using System.Globalization;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Territorio;

public static class IcoTerreno
{
    public const string Mapa = "M14.106 5.553 A2 2 0 0 0 15.894 5.553 L19.553 3.723 A1 1 0 0 1 21 4.618 V17.382 A1 1 0 0 1 20.447 18.276 L15.894 20.553 A2 2 0 0 1 14.106 20.553 L9.894 18.447 A2 2 0 0 0 8.106 18.447 L4.447 20.277 A1 1 0 0 1 3 19.381 V6.618 A1 1 0 0 1 3.553 5.724 L8.106 3.447 A2 2 0 0 1 9.894 3.447 Z M15 5.764 V20.764 M9 3.236 V18.236";
    public const string Deshacer = "M9 14 L4 9 L9 4 M4 9 H14.5 A5.5 5.5 0 0 1 20 14.5 A5.5 5.5 0 0 1 14.5 20 H11";
    public const string Reiniciar = "M3 12 A9 9 0 1 0 12 3 A9.75 9.75 0 0 0 5.26 5.74 L3 8 M3 3 V8 H8";
    public const string Guardar = "M15.2 3 A2 2 0 0 1 16.6 3.6 L20.4 7.4 A2 2 0 0 1 21 8.8 V19 A2 2 0 0 1 19 21 H5 A2 2 0 0 1 3 19 V5 A2 2 0 0 1 5 3 Z M17 21 V14 A1 1 0 0 0 16 13 H8 A1 1 0 0 0 7 14 V21 M7 3 V7 A1 1 0 0 0 8 8 H15";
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
