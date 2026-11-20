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
            BoxShadow = BoxShadows.Parse("0 8 20 0 #40000000"),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 24, 24),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = UiDron.I(IcoBot.Bot, "#FFFFFF", 32),
        };
        ToolTip.SetTip(boton, "Abrir AgroBot");
        boton.PointerEntered += (_, _) => boton.Background = UiDron.C("#256633");
        boton.PointerExited += (_, _) => boton.Background = UiDron.C(UiDron.Primario);
        boton.PointerReleased += (_, _) => Alternar();

        var cerrar = new Border
        {
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(6),
            Cursor = new Cursor(StandardCursorType.Hand),
            VerticalAlignment = VerticalAlignment.Center,
            Child = UiDron.I(IcoBot.Abajo, "#FFFFFF", 18),
        };
        cerrar.PointerEntered += (_, _) => cerrar.Background = UiDron.C("#26FFFFFF");
        cerrar.PointerExited += (_, _) => cerrar.Background = Brushes.Transparent;
        cerrar.PointerReleased += (_, _) => Alternar();

        var avatar = new Border
        {
            Width = 36,
            Height = 36,
            CornerRadius = new CornerRadius(18),
            Background = UiDron.C("#26FFFFFF"),
            Margin = new Thickness(0, 0, 12, 0),
            Child = UiDron.I(IcoBot.Bot, "#FFFFFF", 20),
        };
        var punto = new Border
        {
            Width = 6,
            Height = 6,
            CornerRadius = new CornerRadius(3),
            Background = UiDron.C("#B3FFFFFF"),
            VerticalAlignment = VerticalAlignment.Center,
        };
        var estado = UiDron.Fila(6, punto, UiDron.T("Asistente agrícola con IA", 11, "#B3FFFFFF"));
        var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        textos.Children.Add(UiDron.T("AgroBot", 15, "#FFFFFF", FontWeight.Bold));
        textos.Children.Add(estado);

        var filaCabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        filaCabecera.Children.Add(avatar);
        Grid.SetColumn(textos, 1);
        filaCabecera.Children.Add(textos);
        Grid.SetColumn(cerrar, 2);
        filaCabecera.Children.Add(cerrar);

        var cabecera = new Border
        {
            Padding = new Thickness(16, 12, 12, 12),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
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
            Background = Brushes.White,
            Child = dock,
        };

        ventana = new Border
        {
            Width = 384,
            Height = 540,
            CornerRadius = new CornerRadius(16),
            Background = Brushes.White,
            BorderBrush = UiDron.C("#1A000000"),
            BorderThickness = new Thickness(1),
            BoxShadow = BoxShadows.Parse("0 12 32 0 #33000000"),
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
