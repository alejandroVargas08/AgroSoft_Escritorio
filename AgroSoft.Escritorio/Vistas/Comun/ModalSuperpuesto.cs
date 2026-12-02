using System;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Comun;

public static class ModalSuperpuesto
{
    private const double AnchoPorDefecto = 512;
    private const double Margen = 24;

    public static void Preparar(Window ventana, bool conCabecera = false)
    {
        ventana.WindowDecorations = WindowDecorations.None;
        ventana.TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        ventana.ShowInTaskbar = false;
        ventana.CanResize = false;
        ventana.WindowStartupLocation = WindowStartupLocation.Manual;
        ventana.Opacity = 0;

        var montado = false;
        ventana.Opened += (_, _) =>
        {
            if (montado) return;
            montado = true;
            Montar(ventana, conCabecera);
        };
        ventana.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            ventana.Close();
        };
    }

    private static void Montar(Window ventana, bool conCabecera)
    {
        var ancho = double.IsNaN(ventana.Width) || ventana.Width <= 0 ? AnchoPorDefecto : ventana.Width;
        var altoFijo = ventana.SizeToContent is SizeToContent.Height or SizeToContent.WidthAndHeight || double.IsNaN(ventana.Height)
            ? double.NaN
            : ventana.Height;
        var fondoTarjeta = ventana.Background is ISolidColorBrush { Color.A: > 0 } propio ? propio : Brushes.White;

        var contenido = ventana.Content as Control;
        ventana.Content = null;

        Control cuerpo = contenido ?? new Panel();
        if (conCabecera) cuerpo = ConCabecera(ventana, cuerpo);

        var tarjeta = new Border
        {
            Background = fondoTarjeta,
            CornerRadius = new CornerRadius(16),
            ClipToBounds = true,
            BoxShadow = BoxShadows.Parse("0 25 50 -12 #40000000"),
            Width = ancho,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(Margen),
            Child = cuerpo,
        };
        if (!double.IsNaN(altoFijo)) tarjeta.Height = altoFijo;

        var fondo = new Border { Background = new SolidColorBrush(Color.Parse("#66000000")) };
        fondo.PointerPressed += (_, e) =>
        {
            if (e.Source == fondo) ventana.Close();
        };

        var capa = new Grid();
        capa.Children.Add(fondo);
        capa.Children.Add(tarjeta);

        ventana.SizeToContent = SizeToContent.Manual;
        ventana.MinWidth = 0;
        ventana.MinHeight = 0;
        ventana.MaxWidth = double.PositiveInfinity;
        ventana.MaxHeight = double.PositiveInfinity;
        ventana.Background = Brushes.Transparent;
        ventana.Content = capa;

        if (ventana.Owner is Window duena && duena.Bounds.Width > 0)
        {
            ventana.Position = duena.PointToScreen(new Point(0, 0));
            ventana.Width = duena.Bounds.Width;
            ventana.Height = duena.Bounds.Height;
        }
        else
        {
            var pantalla = ventana.Screens.ScreenFromWindow(ventana) ?? ventana.Screens.Primary;
            if (pantalla != null)
            {
                var escala = pantalla.Scaling;
                var area = pantalla.WorkingArea;
                ventana.Position = area.Position;
                ventana.Width = area.Width / escala;
                ventana.Height = area.Height / escala;
            }
        }

        tarjeta.MaxHeight = Math.Max(ventana.Height - Margen * 2, 200);
        tarjeta.MaxWidth = Math.Max(ventana.Width - Margen * 2, 200);
        ventana.Opacity = 1;
        ventana.Activate();
    }

    private static Control ConCabecera(Window ventana, Control cuerpo)
    {
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        cabecera.Children.Add(UiDron.T(ventana.Title ?? string.Empty, 16, UiDron.Texto, FontWeight.SemiBold));
        var cerrar = UiDron.Btn(string.Empty, "ghost", Ico.X, true, ventana.Close);
        cerrar.Padding = new Thickness(4);
        Grid.SetColumn(cerrar, 1);
        cabecera.Children.Add(cerrar);

        var borde = new Border
        {
            Padding = new Thickness(16),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = cabecera,
        };
        DockPanel.SetDock(borde, Dock.Top);

        var dock = new DockPanel();
        dock.Children.Add(borde);
        dock.Children.Add(cuerpo);
        return dock;
    }
}
