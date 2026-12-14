using System;
using System.Collections.Generic;
using AgroSoft.Escritorio.Vistas.Comun;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Cultivos;

public class VentanaModal : Window
{
    protected readonly StackPanel Cuerpo = new() { Spacing = 12 };
    protected readonly TextBlock LblError = UiDron.T(string.Empty, 14, "#DC2626");

    public VentanaModal(string titulo)
    {
        Title = titulo;
        Width = 512;
        SizeToContent = SizeToContent.Height;
        MaxHeight = 760;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiDron.C("#FFFFFF");

        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        cabecera.Children.Add(UiDron.T(titulo, 16, UiDron.Texto, FontWeight.SemiBold));
        var cerrar = UiDron.Btn(string.Empty, "ghost", Ico.X, true, Close);
        cerrar.Padding = new Thickness(4);
        Grid.SetColumn(cerrar, 1);
        cabecera.Children.Add(cerrar);

        LblError.IsVisible = false;
        var contenido = new StackPanel();
        contenido.Children.Add(LblError);
        contenido.Children.Add(Cuerpo);
        LblError.Margin = new Thickness(0, 0, 0, 12);

        var dock = new DockPanel();
        var borde = new Border
        {
            Padding = new Thickness(16),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = cabecera,
        };
        DockPanel.SetDock(borde, Dock.Top);
        dock.Children.Add(borde);
        dock.Children.Add(new ScrollViewer { Content = new Border { Padding = new Thickness(16), Child = contenido } });
        Content = dock;
        ModalSuperpuesto.Preparar(this);
    }

    protected void MostrarError(string? mensaje)
    {
        LblError.Text = mensaje ?? string.Empty;
        LblError.IsVisible = !string.IsNullOrWhiteSpace(mensaje);
    }

    public static StackPanel Campo(string etiqueta, Control control, bool requerido = false)
    {
        var panel = new StackPanel { Spacing = 4 };
        var titulo = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        titulo.Children.Add(UiDron.T(etiqueta, 14, UiDron.Texto, FontWeight.SemiBold, false));
        if (requerido) titulo.Children.Add(UiDron.T("*", 14, "#EF4444", FontWeight.SemiBold, false));
        panel.Children.Add(titulo);
        panel.Children.Add(control);
        return panel;
    }

    public static TextBox Texto(string placeholder = "", string? valor = null, bool multilinea = false)
    {
        var caja = new TextBox { PlaceholderText = placeholder, Text = valor ?? string.Empty };
        caja.Classes.Add("formulario");
        if (multilinea)
        {
            caja.Classes.Add("multilinea");
            caja.AcceptsReturn = true;
            caja.TextWrapping = TextWrapping.Wrap;
        }
        return caja;
    }

    public static ComboBox Opciones(IEnumerable<(string Texto, object? Valor)> opciones, object? seleccion = null)
    {
        var combo = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        combo.Classes.Add("formulario");
        var indice = 0;
        var elegido = 0;
        foreach (var (texto, valor) in opciones)
        {
            combo.Items.Add(new ComboBoxItem { Content = texto, Tag = valor });
            if (Equals(valor, seleccion)) elegido = indice;
            indice++;
        }
        combo.SelectedIndex = combo.ItemCount > 0 ? elegido : -1;
        return combo;
    }

    public static object? Valor(ComboBox combo) => (combo.SelectedItem as ComboBoxItem)?.Tag;

    public static CalendarDatePicker Fecha(DateTime? valor = null)
    {
        var selector = new CalendarDatePicker
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            SelectedDateFormat = CalendarDatePickerFormat.Custom,
            CustomDateFormatString = "dd/MM/yyyy",
            SelectedDate = valor,
        };
        selector.Classes.Add("formulario");
        return selector;
    }

    public static Grid DosColumnas(Control izquierda, Control derecha)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,*") };
        grid.Children.Add(izquierda);
        Grid.SetColumn(derecha, 2);
        grid.Children.Add(derecha);
        return grid;
    }

    public static Grid Botones(Button principal, Button secundario)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,Auto"), Margin = new Thickness(0, 8, 0, 0) };
        principal.HorizontalAlignment = HorizontalAlignment.Stretch;
        grid.Children.Add(principal);
        Grid.SetColumn(secundario, 2);
        grid.Children.Add(secundario);
        return grid;
    }

    public static void TextoBoton(Button boton, string texto)
    {
        if (boton.Content is StackPanel panel)
        {
            foreach (var hijo in panel.Children)
            {
                if (hijo is TextBlock t)
                {
                    t.Text = texto;
                    return;
                }
            }
        }
    }

    public static double? Numero(string? texto) =>
        double.TryParse((texto ?? string.Empty).Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : null;
}
