using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.AgroBot;

public class AgroBotView : UserControl
{
    private readonly Action<bool> alCambiarModoChat;
    private readonly StackPanel raiz = new() { Spacing = 24, MaxWidth = 1024, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Border tarjeta;
    private List<ConversacionIA> conversaciones = new();
    private bool cargando = true;
    private string? error;
    private bool enChat;
    private int? activa;
    private TopLevel? ventana;

    public AgroBotView() : this(_ => { })
    {
    }

    public AgroBotView(Action<bool> alCambiarModoChat)
    {
        this.alCambiarModoChat = alCambiarModoChat;
        tarjeta = new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16),
            ClipToBounds = true,
            BoxShadow = BoxShadows.Parse("0 1 2 0 #0D000000"),
            MinHeight = 420,
        };
        Content = raiz;
        AttachedToVisualTree += (_, _) =>
        {
            ventana = TopLevel.GetTopLevel(this);
            if (ventana != null) ventana.SizeChanged += AlCambiarTamano;
            AjustarAlto();
        };
        DetachedFromVisualTree += (_, _) =>
        {
            if (ventana != null) ventana.SizeChanged -= AlCambiarTamano;
            alCambiarModoChat(false);
        };
        Pintar();
        _ = CargarAsync();
    }

    private int UsuarioId => SesionActual.Usuario?.Id ?? 0;

    private string NombreUsuario
    {
        get
        {
            var u = SesionActual.Usuario;
            if (u == null) return "Usuario";
            if (u.Nombre.Length > 0) return u.Nombre;
            return u.NombreCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries) is { Length: > 0 } partes ? partes[0] : "Usuario";
        }
    }

    private void AlCambiarTamano(object? sender, SizeChangedEventArgs e) => AjustarAlto();

    private void AjustarAlto()
    {
        if (ventana == null) return;
        tarjeta.Height = Math.Max(420, ventana.Bounds.Height - 64 - 48 - 52);
    }

    private async Task CargarAsync()
    {
        cargando = true;
        error = null;
        Pintar();
        var r = await AgroBotService.ConversacionesAsync(UsuarioId);
        conversaciones = r.Dato ?? new List<ConversacionIA>();
        if (!r.Ok) error = "No se pudieron cargar las conversaciones.";
        cargando = false;
        if (!enChat) Pintar();
    }

    private void CambiarModo(bool chat, int? conversacion)
    {
        enChat = chat;
        activa = conversacion;
        alCambiarModoChat(chat);
        Dispatcher.UIThread.Post(Pintar);
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        raiz.Spacing = enChat ? 16 : 24;
        raiz.Children.Add(Encabezado());
        tarjeta.Child = enChat
            ? new ConversacionChat(UsuarioId, NombreUsuario, activa, id =>
            {
                activa = id;
                _ = RecargarListaAsync();
            })
            : Lista();
        raiz.Children.Add(tarjeta);
        AjustarAlto();
    }

    private async Task RecargarListaAsync()
    {
        var r = await AgroBotService.ConversacionesAsync(UsuarioId);
        if (r.Ok && r.Dato != null) conversaciones = r.Dato;
    }

    private Control Encabezado()
    {
        if (!enChat) return UiDron.T("Tus consultas en AgroBot", 20, UiDron.Texto, FontWeight.Bold);
        var atras = new Border
        {
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = UiDron.I(IcoBot.Atras, UiDron.Muted, 20),
        };
        ToolTip.SetTip(atras, "Volver al historial");
        atras.PointerEntered += (_, _) => atras.Background = UiDron.C(UiDron.MutedFondo);
        atras.PointerExited += (_, _) => atras.Background = Brushes.Transparent;
        atras.PointerReleased += (_, _) =>
        {
            CambiarModo(false, null);
            _ = CargarAsync();
        };
        return UiDron.Fila(8, atras, UiDron.T("AgroBot", 18, UiDron.Texto, FontWeight.Bold));
    }

    private Control BotonNueva()
    {
        var contenido = UiDron.Fila(8, UiDron.I(Ico.Mas, "#FFFFFF", 16), UiDron.T("Nueva conversación", 14, "#FFFFFF", FontWeight.SemiBold, false));
        contenido.HorizontalAlignment = HorizontalAlignment.Center;
        var boton = new Border
        {
            Background = UiDron.C(UiDron.Primario),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16, 12),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = contenido,
        };
        boton.PointerEntered += (_, _) => boton.Background = UiDron.C("#E62D7A3E");
        boton.PointerExited += (_, _) => boton.Background = UiDron.C(UiDron.Primario);
        boton.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Left) CambiarModo(true, null);
        };
        return boton;
    }

    private Control Lista()
    {
        var items = new StackPanel();
        if (cargando) items.Children.Add(Centro("Cargando conversaciones...", UiDron.Muted));
        if (error != null) items.Children.Add(Centro(error, "#DC2626"));
        if (!cargando && error == null && conversaciones.Count == 0) items.Children.Add(Centro("Aún no tienes conversaciones.", UiDron.Muted));
        for (var i = 0; i < conversaciones.Count; i++) items.Children.Add(Item(conversaciones[i], i == conversaciones.Count - 1));

        var arriba = new Border
        {
            Padding = new Thickness(12),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = BotonNueva(),
        };
        var desplazador = new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = items,
        };
        var dock = new DockPanel();
        DockPanel.SetDock(arriba, Dock.Top);
        dock.Children.Add(arriba);
        dock.Children.Add(desplazador);
        return dock;
    }

    private static Control Centro(string texto, string color)
    {
        var t = UiDron.T(texto, 12, color);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        t.TextAlignment = TextAlignment.Center;
        t.Margin = new Thickness(0, 16);
        return t;
    }

    private Control Item(ConversacionIA c, bool ultimo)
    {
        var titulo = UiDron.T(string.IsNullOrWhiteSpace(c.Titulo) ? "Nueva conversación" : c.Titulo, 14, UiDron.Texto, envolver: false);
        titulo.TextTrimming = TextTrimming.CharacterEllipsis;
        titulo.VerticalAlignment = VerticalAlignment.Center;

        var borrar = new Border
        {
            Background = Brushes.Transparent,
            Padding = new Thickness(2),
            Opacity = 0,
            Cursor = new Cursor(StandardCursorType.Hand),
            VerticalAlignment = VerticalAlignment.Center,
            Child = UiDron.I(Ico.Basura, UiDron.Muted, 14),
        };
        ToolTip.SetTip(borrar, "Eliminar conversación");
        borrar.PointerEntered += (_, _) => borrar.Child = UiDron.I(Ico.Basura, "#DC2626", 14);
        borrar.PointerExited += (_, _) => borrar.Child = UiDron.I(Ico.Basura, UiDron.Muted, 14);
        borrar.PointerReleased += (_, e) =>
        {
            e.Handled = true;
            _ = EliminarAsync(c.Id);
        };

        var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        var icono = UiDron.I(IcoBot.Mensaje, UiDron.Muted, 16);
        icono.Margin = new Thickness(0, 0, 12, 0);
        fila.Children.Add(icono);
        Grid.SetColumn(titulo, 1);
        fila.Children.Add(titulo);
        Grid.SetColumn(borrar, 2);
        borrar.Margin = new Thickness(12, 0, 0, 0);
        fila.Children.Add(borrar);

        var item = new Border
        {
            Background = Brushes.Transparent,
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 0, 0, ultimo ? 0 : 1),
            Padding = new Thickness(16, 12),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = fila,
        };
        item.PointerEntered += (_, _) =>
        {
            borrar.Opacity = 1;
            item.Background = UiDron.C("#80E8F0E6");
        };
        item.PointerExited += (_, _) =>
        {
            borrar.Opacity = 0;
            item.Background = Brushes.Transparent;
        };
        item.PointerReleased += (_, e) =>
        {
            if (e.Handled) return;
            CambiarModo(true, c.Id);
        };
        return item;
    }

    private async Task EliminarAsync(int id)
    {
        var r = await AgroBotService.EliminarAsync(id);
        if (!r.Ok)
        {
            error = "No se pudo eliminar la conversación.";
        }
        else
        {
            conversaciones.RemoveAll(x => x.Id == id);
            if (activa == id) activa = null;
        }
        Dispatcher.UIThread.Post(Pintar);
    }
}
