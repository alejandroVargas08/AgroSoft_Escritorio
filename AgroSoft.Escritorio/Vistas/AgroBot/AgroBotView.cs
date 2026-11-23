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
    private readonly StackPanel raiz = new() { Spacing = 16 };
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
            Background = Brushes.White,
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
        if (!enChat) return UiDron.T("Tus consultas en AgroBot", 24, UiDron.Texto, FontWeight.Bold);
        var atras = new Border
        {
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = UiDron.I(IcoBot.Atras, UiDron.Texto, 20),
        };
        atras.PointerEntered += (_, _) => atras.Background = UiDron.C(UiDron.MutedFondo);
        atras.PointerExited += (_, _) => atras.Background = Brushes.Transparent;
        atras.PointerReleased += (_, _) =>
        {
            CambiarModo(false, null);
            _ = CargarAsync();
        };
        return UiDron.Fila(12, atras, UiDron.T("AgroBot", 24, UiDron.Texto, FontWeight.Bold));
    }

    private Control Lista()
    {
        var panel = new StackPanel { Spacing = 4 };
        var nueva = UiDron.Btn("Nueva conversación", "primary", Ico.Mas, false, () => CambiarModo(true, null));
        nueva.HorizontalAlignment = HorizontalAlignment.Stretch;
        nueva.HorizontalContentAlignment = HorizontalAlignment.Center;
        nueva.Margin = new Thickness(0, 0, 0, 12);
        panel.Children.Add(nueva);

        if (cargando)
        {
            panel.Children.Add(Centro("Cargando conversaciones...", UiDron.Muted));
        }
        else if (error != null)
        {
            panel.Children.Add(Centro(error, "#DC2626"));
        }
        else if (conversaciones.Count == 0)
        {
            panel.Children.Add(Centro("Aún no tienes conversaciones.", UiDron.Muted));
        }
        else
        {
            foreach (var c in conversaciones) panel.Children.Add(Item(c));
        }

        return new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = new Border { Padding = new Thickness(16), Child = panel },
        };
    }

    private static Control Centro(string texto, string color)
    {
        var t = UiDron.T(texto, 14, color);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        t.Margin = new Thickness(0, 24);
        return t;
    }

    private Control Item(ConversacionIA c)
    {
        var esActiva = c.Id == activa;
        var titulo = UiDron.T(string.IsNullOrWhiteSpace(c.Titulo) ? "Nueva conversación" : c.Titulo, 14, esActiva ? UiDron.Primario : UiDron.Texto, esActiva ? FontWeight.Medium : (FontWeight?)null, false);
        titulo.TextTrimming = TextTrimming.CharacterEllipsis;
        titulo.VerticalAlignment = VerticalAlignment.Center;

        var borrar = new Border
        {
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(4),
            Opacity = 0,
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = UiDron.I(Ico.Basura, UiDron.Muted, 14),
        };
        borrar.PointerEntered += (_, _) => borrar.Child = UiDron.I(Ico.Basura, "#EF4444", 14);
        borrar.PointerExited += (_, _) => borrar.Child = UiDron.I(Ico.Basura, UiDron.Muted, 14);
        borrar.PointerReleased += (_, e) =>
        {
            e.Handled = true;
            _ = EliminarAsync(c.Id);
        };

        var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        var icono = UiDron.I(IcoBot.Mensaje, esActiva ? UiDron.Primario : UiDron.Muted, 16);
        icono.Margin = new Thickness(0, 0, 8, 0);
        fila.Children.Add(icono);
        Grid.SetColumn(titulo, 1);
        fila.Children.Add(titulo);
        Grid.SetColumn(borrar, 2);
        fila.Children.Add(borrar);

        var item = new Border
        {
            Background = esActiva ? UiDron.C("#1A2D7A3E") : Brushes.Transparent,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 10),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = fila,
        };
        item.PointerEntered += (_, _) =>
        {
            borrar.Opacity = 1;
            if (!esActiva) item.Background = UiDron.C(UiDron.MutedFondo);
        };
        item.PointerExited += (_, _) =>
        {
            borrar.Opacity = 0;
            if (!esActiva) item.Background = Brushes.Transparent;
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
