using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.AgroBot;

public class ChatBotFlotante : Panel
{
    private readonly Border boton;
    private readonly Border ventana;
    private readonly Border cuerpo = new();
    private ConversacionChat? chat;
    private int? conversacionId;
    private bool abierto;
    private bool oculto;

    public ChatBotFlotante()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;
        Background = null;

        boton = new Border
        {
            Width = 56,
            Height = 56,
            CornerRadius = new CornerRadius(28),
            Background = UiDron.C(UiDron.Primario),
            BoxShadow = BoxShadows.Parse("0 10 15 -3 #33000000, 0 4 6 -4 #1A000000"),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 24, 24),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = UiDron.I(IcoBot.Bot, "#FFFFFF", 32),
        };
        ToolTip.SetTip(boton, "Abrir AgroBot");
        boton.PointerEntered += (_, _) => boton.Background = UiDron.C("#E62D7A3E");
        boton.PointerExited += (_, _) => boton.Background = UiDron.C(UiDron.Primario);
        boton.PointerReleased += (_, _) => Alternar();

        var cerrar = new Border
        {
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(4),
            Cursor = new Cursor(StandardCursorType.Hand),
            VerticalAlignment = VerticalAlignment.Center,
            Child = UiDron.I(IcoBot.Abajo, "#CCFFFFFF", 20),
        };
        ToolTip.SetTip(cerrar, "Cerrar chat");
        cerrar.PointerEntered += (_, _) =>
        {
            cerrar.Background = UiDron.C("#1AFFFFFF");
            cerrar.Child = UiDron.I(IcoBot.Abajo, "#FFFFFF", 20);
        };
        cerrar.PointerExited += (_, _) =>
        {
            cerrar.Background = Brushes.Transparent;
            cerrar.Child = UiDron.I(IcoBot.Abajo, "#CCFFFFFF", 20);
        };
        cerrar.PointerReleased += (_, _) => Alternar();

        var avatar = new Border
        {
            Width = 40,
            Height = 40,
            CornerRadius = new CornerRadius(20),
            Background = UiDron.C("#26FFFFFF"),
            BorderBrush = UiDron.C("#33FFFFFF"),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 12, 0),
            Child = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = UiDron.I(IcoBot.Bot, "#FFFFFF", 20) },
        };
        var punto = new Border
        {
            Width = 8,
            Height = 8,
            CornerRadius = new CornerRadius(4),
            Background = UiDron.C("#B3FFFFFF"),
            VerticalAlignment = VerticalAlignment.Center,
        };
        Animacion.EnBucle(punto, t => punto.Opacity = 0.75 + 0.25 * System.Math.Cos(System.Math.PI * t));
        var estado = UiDron.Fila(6, punto, UiDron.T("Asistente agrícola con IA", 12, "#B3FFFFFF", FontWeight.Medium));
        estado.Margin = new Thickness(0, 2, 0, 0);
        var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        textos.Children.Add(UiDron.T("AgroBot", 16, "#FFFFFF", FontWeight.Bold));
        textos.Children.Add(estado);

        var filaCabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        filaCabecera.Children.Add(avatar);
        Grid.SetColumn(textos, 1);
        filaCabecera.Children.Add(textos);
        Grid.SetColumn(cerrar, 2);
        filaCabecera.Children.Add(cerrar);

        var cabecera = new Border
        {
            Padding = new Thickness(16, 12),
            BoxShadow = BoxShadows.Parse("0 1 2 0 #0D000000"),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#1A4D2E"), 0),
                    new GradientStop(Color.Parse("#2D7A3E"), 1),
                },
            },
            Child = filaCabecera,
        };

        var dock = new DockPanel();
        DockPanel.SetDock(cabecera, Dock.Top);
        dock.Children.Add(cabecera);
        dock.Children.Add(cuerpo);

        var recorte = new Border
        {
            CornerRadius = new CornerRadius(16),
            ClipToBounds = true,
            Background = UiDron.C("#FFFFFF"),
            Child = dock,
        };

        ventana = new Border
        {
            Width = 384,
            Height = 540,
            CornerRadius = new CornerRadius(16),
            Background = UiDron.C("#FFFFFF"),
            BoxShadow = BoxShadows.Parse("0 25 50 -12 #40000000"),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 24, 96),
            IsVisible = false,
            Child = recorte,
        };

        Children.Add(ventana);
        Children.Add(boton);
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        ventana.Height = System.Math.Max(320, System.Math.Min(540, e.NewSize.Height - 96 - 24));
    }

    public void Ocultar(bool ocultar)
    {
        oculto = ocultar;
        Actualizar();
    }

    private void Alternar()
    {
        abierto = !abierto;
        if (abierto && chat == null)
        {
            var u = SesionActual.Usuario;
            var nombre = u == null ? "Usuario" : u.Nombre.Length > 0 ? u.Nombre : u.NombreCompleto;
            chat = new ConversacionChat(u?.Id ?? 0, nombre, conversacionId, id => conversacionId = id);
            cuerpo.Child = chat;
        }
        Dispatcher.UIThread.Post(Actualizar);
    }

    private void Actualizar()
    {
        boton.IsVisible = !oculto;
        ventana.IsVisible = !oculto && abierto;
    }
}
