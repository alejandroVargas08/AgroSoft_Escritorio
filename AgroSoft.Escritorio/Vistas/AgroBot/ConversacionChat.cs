using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.AgroBot;

public static class IcoBot
{
    public const string Bot = "M12 8 V4 H8 M6 8 H18 A2 2 0 0 1 20 10 V18 A2 2 0 0 1 18 20 H6 A2 2 0 0 1 4 18 V10 A2 2 0 0 1 6 8 Z M2 14 H4 M20 14 H22 M15 13 V15 M9 13 V15";
    public const string Imagen = "M16 5 H22 M19 2 V8 M21 11.5 V19 A2 2 0 0 1 19 21 H5 A2 2 0 0 1 3 19 V5 A2 2 0 0 1 5 3 H12.5 M21 15 L17.914 11.914 A2 2 0 0 0 15.086 11.914 L6 21 M7 9 A2 2 0 1 0 11 9 A2 2 0 1 0 7 9 Z";
    public const string Enviar = "M14.536 21.686 A0.5 0.5 0 0 0 15.473 21.658 L21.973 2.658 A0.495 0.495 0 0 0 21.342 2.027 L2.342 8.527 A0.5 0.5 0 0 0 2.314 9.464 L10.244 12.644 A2 2 0 0 1 11.356 13.754 Z M21.854 2.147 L10.914 13.086";
    public const string Destello = "M9.937 15.5 A2 2 0 0 0 8.5 14.063 L2.365 12.481 A0.5 0.5 0 0 1 2.365 11.519 L8.5 9.936 A2 2 0 0 0 9.937 8.5 L11.519 2.365 A0.5 0.5 0 0 1 12.482 2.365 L14.063 8.5 A2 2 0 0 0 15.5 9.937 L21.635 11.518 A0.5 0.5 0 0 1 21.635 12.482 L15.5 14.063 A2 2 0 0 0 14.063 15.5 L12.481 21.635 A0.5 0.5 0 0 1 11.519 21.635 Z M20 3 V7 M22 5 H18 M4 17 V19 M5 18 H3";
    public const string Mensaje = "M21 15 A2 2 0 0 1 19 17 H7 L3 21 V5 A2 2 0 0 1 5 3 H19 A2 2 0 0 1 21 5 Z";
    public const string Abajo = "M6 9 L12 15 L18 9";
    public const string Atras = "M12 19 L5 12 L12 5 M19 12 H5";
}

public class ConversacionChat : UserControl
{
    private const int MaxImagenes = 5;
    private const string PromptImagenes = "Analiza estas imágenes de un cultivo agrícola. Indica el estado de las hojas, posibles plagas o enfermedades, y recomendaciones.";

    private static readonly string[] Sugerencias =
    {
        "¿Qué plagas son comunes en el Café?",
        "Analiza los síntomas de mi cultivo",
        "¿Cómo tratar la broca en mi cultivo?",
        "Revisa los niveles del sensor Lote A",
    };

    private readonly int usuarioId;
    private readonly string nombreUsuario;
    private readonly Action<int> alCrear;
    private readonly ScrollViewer desplazador = new() { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    private readonly StackPanel zonaMensajes = new();
    private readonly WrapPanel adjuntos = new() { ItemSpacing = 8, LineSpacing = 8, Margin = new Thickness(0, 0, 0, 8) };
    private readonly TextBox txtMensaje = new() { PlaceholderText = "Escribe tu consulta...", FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly Border btnEnviar;
    private readonly Border btnImagen;
    private readonly TextBlock lblMaximo = UiDron.T($"Máximo {MaxImagenes} imágenes por consulta.", 10, "#F16C07");
    private readonly List<(string Nombre, byte[] Datos)> archivos = new();
    private List<MensajeIA> mensajes = new();
    private int? conversacionId;
    private bool cargandoHistorial;
    private bool enviando;
    private string? error;

    public ConversacionChat() : this(0, "Usuario", null, _ => { })
    {
    }

    public ConversacionChat(int usuarioId, string nombreUsuario, int? conversacionId, Action<int> alCrear)
    {
        this.usuarioId = usuarioId;
        this.nombreUsuario = string.IsNullOrWhiteSpace(nombreUsuario) ? "Usuario" : nombreUsuario;
        this.alCrear = alCrear;
        this.conversacionId = conversacionId;

        QuitarBordeTexto();
        txtMensaje.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || enviando) return;
            e.Handled = true;
            _ = EnviarAsync(null);
        };
        txtMensaje.TextChanged += (_, _) => ActualizarBotones();

        btnImagen = new Border { Background = Brushes.Transparent, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, Child = UiDron.I(IcoBot.Imagen, UiDron.Muted, 20) };
        btnImagen.PointerEntered += (_, _) => PintarIconoImagen(true);
        btnImagen.PointerExited += (_, _) => PintarIconoImagen(false);
        Clic(btnImagen, () => _ = ElegirImagenesAsync());

        btnEnviar = new Border
        {
            Background = UiDron.C(UiDron.Primario),
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(16),
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = UiDron.I(IcoBot.Enviar, "#FFFFFF", 15) },
        };
        Clic(btnEnviar, () => _ = EnviarAsync(null));

        var barra = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        barra.Children.Add(btnImagen);
        Grid.SetColumn(txtMensaje, 1);
        barra.Children.Add(txtMensaje);
        Grid.SetColumn(btnEnviar, 2);
        barra.Children.Add(btnEnviar);
        var pastilla = new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(22),
            Padding = new Thickness(12, 4, 6, 4),
            MaxWidth = 672,
            Background = Brushes.White,
            BoxShadow = BoxShadows.Parse("0 1 2 0 #0D000000"),
            Child = barra,
        };
        txtMensaje.GotFocus += (_, _) => pastilla.BorderBrush = UiDron.C("#662D7A3E");
        txtMensaje.LostFocus += (_, _) => pastilla.BorderBrush = UiDron.C(UiDron.Borde);

        lblMaximo.HorizontalAlignment = HorizontalAlignment.Center;
        lblMaximo.Margin = new Thickness(0, 4, 0, 0);
        var aviso = UiDron.T("AgroBot puede cometer errores. Verifica con un agrónomo.", 10, UiDron.Muted);
        aviso.HorizontalAlignment = HorizontalAlignment.Center;
        aviso.Margin = new Thickness(0, 6, 0, 0);
        adjuntos.MaxWidth = 672;

        var entrada = new StackPanel();
        entrada.Children.Add(adjuntos);
        entrada.Children.Add(pastilla);
        entrada.Children.Add(lblMaximo);
        entrada.Children.Add(aviso);
        var pie = new Border
        {
            Background = Brushes.White,
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(12, 10, 12, 10),
            Child = entrada,
        };

        desplazador.Content = new Border { Padding = new Thickness(16), Child = zonaMensajes };
        var dock = new DockPanel { Background = Brushes.White };
        DockPanel.SetDock(pie, Dock.Bottom);
        dock.Children.Add(pie);
        dock.Children.Add(desplazador);
        Content = dock;

        PintarAdjuntos();
        PintarMensajes();
        if (conversacionId is int id) _ = CargarHistorialAsync(id);
    }

    private static void Clic(Control control, Action accion)
    {
        control.Cursor = new Cursor(StandardCursorType.Hand);
        control.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Left) accion();
        };
    }

    private void QuitarBordeTexto()
    {
        txtMensaje.Background = Brushes.Transparent;
        txtMensaje.BorderThickness = new Thickness(0);
        txtMensaje.Padding = new Thickness(0, 6);
        foreach (var estado in new[] { string.Empty, ":pointerover", ":focus" })
        {
            var estilo = new Style(x =>
            {
                var s = x.OfType<TextBox>();
                if (estado.Length > 0) s = s.Class(estado);
                return s.Template().OfType<Border>().Name("PART_BorderElement");
            });
            estilo.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.Transparent));
            estilo.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(0)));
            txtMensaje.Styles.Add(estilo);
        }
    }

    private void PintarIconoImagen(bool encima)
    {
        var lleno = archivos.Count >= MaxImagenes;
        btnImagen.Child = UiDron.I(IcoBot.Imagen, lleno ? UiDron.MutedFondo : encima ? UiDron.Primario : UiDron.Muted, 20);
    }

    private void ActualizarBotones()
    {
        var puede = !enviando && (!string.IsNullOrWhiteSpace(txtMensaje.Text) || archivos.Count > 0);
        btnEnviar.Opacity = puede ? 1 : 0.4;
        btnEnviar.IsHitTestVisible = puede;
        lblMaximo.IsVisible = archivos.Count >= MaxImagenes;
        btnImagen.IsHitTestVisible = archivos.Count < MaxImagenes;
        PintarIconoImagen(false);
    }

    private async Task CargarHistorialAsync(int id)
    {
        cargandoHistorial = true;
        PintarMensajes();
        var r = await AgroBotService.MensajesAsync(id);
        if (conversacionId != id) return;
        mensajes = r.Dato ?? new List<MensajeIA>();
        if (!r.Ok) error = MensajeError(r.Mensaje, "No se pudo cargar el historial.");
        cargandoHistorial = false;
        PintarMensajes();
    }

    private async Task ElegirImagenesAsync()
    {
        if (archivos.Count >= MaxImagenes || TopLevel.GetTopLevel(this) is not { } ventana) return;
        var elegidos = await ventana.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Imágenes del cultivo",
            AllowMultiple = true,
            FileTypeFilter = new[] { FilePickerFileTypes.ImageAll },
        });
        foreach (var archivo in elegidos)
        {
            if (archivos.Count >= MaxImagenes) break;
            await using var flujo = await archivo.OpenReadAsync();
            using var memoria = new MemoryStream();
            await flujo.CopyToAsync(memoria);
            archivos.Add((archivo.Name, memoria.ToArray()));
        }
        PintarAdjuntos();
    }

    private void PintarAdjuntos()
    {
        adjuntos.Children.Clear();
        adjuntos.IsVisible = archivos.Count > 0;
        for (var i = 0; i < archivos.Count; i++)
        {
            var indice = i;
            var nombre = UiDron.T($"📎 {archivos[i].Nombre}", 12, UiDron.Primario, envolver: false);
            nombre.MaxWidth = 140;
            var quitar = new Border { Background = Brushes.Transparent, Child = UiDron.I(Ico.X, UiDron.Primario, 14) };
            Clic(quitar, () =>
            {
                archivos.RemoveAt(indice);
                PintarAdjuntos();
            });
            adjuntos.Children.Add(new Border
            {
                Background = UiDron.C("#1A2D7A3E"),
                BorderBrush = UiDron.C("#332D7A3E"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(12, 6),
                Child = UiDron.Fila(8, nombre, quitar),
            });
        }
        ActualizarBotones();
    }

    private void PintarMensajes()
    {
        zonaMensajes.Children.Clear();
        if (mensajes.Count == 0 && !cargandoHistorial)
        {
            zonaMensajes.Children.Add(Bienvenida());
            return;
        }

        var lista = new StackPanel { Spacing = 12, MaxWidth = 672 };
        if (cargandoHistorial)
        {
            var cargando = UiDron.T("Cargando conversación...", 14, UiDron.Muted);
            cargando.HorizontalAlignment = HorizontalAlignment.Center;
            cargando.Margin = new Thickness(0, 24);
            lista.Children.Add(cargando);
        }
        foreach (var m in mensajes) lista.Children.Add(Burbuja(m));
        if (enviando)
        {
            lista.Children.Add(new Border
            {
                Background = UiDron.C(UiDron.MutedFondo),
                CornerRadius = new CornerRadius(16, 16, 16, 4),
                Padding = new Thickness(16, 10),
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = UiDron.T("AgroBot está escribiendo...", 14, UiDron.Muted),
            });
        }
        if (error != null)
        {
            lista.Children.Add(new Border
            {
                Background = UiDron.C("#FEF2F2"),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Child = UiDron.T(error, 14, "#DC2626"),
            });
        }
        zonaMensajes.Children.Add(lista);
        Dispatcher.UIThread.Post(() => desplazador.ScrollToEnd(), DispatcherPriority.Background);
    }

    private Control Burbuja(MensajeIA m)
    {
        var esUsuario = m.Rol == "user";
        var contenido = new StackPanel();
        if (m.TieneImagenes)
        {
            var nota = UiDron.T($"📎 {m.CantidadImagenes} imagen(es) adjunta(s)", 12, esUsuario ? "#B3FFFFFF" : UiDron.Primario);
            nota.Margin = new Thickness(0, 0, 0, 4);
            contenido.Children.Add(nota);
        }
        if (m.Contenido.Length > 0)
        {
            contenido.Children.Add(new SelectableTextBlock
            {
                Text = m.Contenido,
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap,
                Foreground = UiDron.C(esUsuario ? "#FFFFFF" : UiDron.Texto),
            });
        }
        var burbuja = new Border
        {
            Background = UiDron.C(esUsuario ? UiDron.Primario : UiDron.MutedFondo),
            CornerRadius = esUsuario ? new CornerRadius(16, 16, 4, 16) : new CornerRadius(16, 16, 16, 4),
            Padding = new Thickness(16, 10),
            BoxShadow = BoxShadows.Parse("0 1 2 0 #0D000000"),
            HorizontalAlignment = esUsuario ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            Child = contenido,
        };
        var fila = new Grid { ColumnDefinitions = esUsuario ? new ColumnDefinitions("15*,85*") : new ColumnDefinitions("85*,15*") };
        Grid.SetColumn(burbuja, esUsuario ? 1 : 0);
        fila.Children.Add(burbuja);
        return fila;
    }

    private Control Bienvenida()
    {
        var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 8, 0, 0) };
        var logo = new Border
        {
            Width = 52,
            Height = 52,
            CornerRadius = new CornerRadius(14),
            Background = UiDron.C(UiDron.Primario),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 12),
            BoxShadow = BoxShadows.Parse("0 4 10 0 #332D7A3E"),
            Child = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = UiDron.I(Ico.Brote, "#FFFFFF", 26),
            },
        };
        panel.Children.Add(logo);

        var hola = UiDron.T($"Hola, {nombreUsuario} 👋", 18, UiDron.Texto, FontWeight.Bold);
        hola.HorizontalAlignment = HorizontalAlignment.Center;
        panel.Children.Add(hola);

        var partes = new InlineCollection();
        partes.Add(new Run("Soy "));
        partes.Add(new Run("AgroBot") { FontWeight = FontWeight.Bold, Foreground = UiDron.C(UiDron.Texto) });
        partes.Add(new Run(". Pregúntame sobre cultivos, plagas o envíame fotos para analizarlas."));
        var texto = new TextBlock
        {
            FontSize = 13,
            Foreground = UiDron.C(UiDron.Muted),
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            MaxWidth = 300,
            Margin = new Thickness(0, 4, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Inlines = partes,
        };
        panel.Children.Add(texto);

        var lista = new StackPanel { Spacing = 8, MaxWidth = 448, Margin = new Thickness(0, 20, 0, 0), HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var s in Sugerencias)
        {
            var etiqueta = UiDron.T(s, 13, UiDron.Texto, envolver: false);
            etiqueta.TextTrimming = TextTrimming.CharacterEllipsis;
            etiqueta.VerticalAlignment = VerticalAlignment.Center;
            var icono = UiDron.I(IcoBot.Destello, UiDron.Primario, 14);
            icono.Margin = new Thickness(0, 0, 10, 0);
            icono.VerticalAlignment = VerticalAlignment.Center;
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            fila.Children.Add(icono);
            Grid.SetColumn(etiqueta, 1);
            fila.Children.Add(etiqueta);

            var pastilla = new Border
            {
                Background = Brushes.White,
                BorderBrush = UiDron.C("#E2E8E0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(20),
                Padding = new Thickness(16, 10),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                BoxShadow = BoxShadows.Parse("0 1 2 0 #0D000000"),
                Child = fila,
            };
            pastilla.PointerEntered += (_, _) =>
            {
                pastilla.Background = UiDron.C("#0D2D7A3E");
                pastilla.BorderBrush = UiDron.C("#662D7A3E");
            };
            pastilla.PointerExited += (_, _) =>
            {
                pastilla.Background = Brushes.White;
                pastilla.BorderBrush = UiDron.C("#E2E8E0");
            };
            var sugerencia = s;
            Clic(pastilla, () => _ = EnviarAsync(sugerencia));
            lista.Children.Add(pastilla);
        }
        panel.Children.Add(lista);
        return panel;
    }

    private async Task<(int? Id, string? Error)> AsegurarConversacionAsync(string primerTexto)
    {
        if (conversacionId is int id) return (id, null);
        var titulo = primerTexto.Length > 0 ? primerTexto[..Math.Min(40, primerTexto.Length)] : "Nueva conversación";
        var r = await AgroBotService.CrearAsync(usuarioId, titulo);
        if (!r.Ok || r.Dato == null) return (null, MensajeError(r.Mensaje, "No se pudo crear la conversación."));
        conversacionId = r.Dato.Id;
        alCrear(r.Dato.Id);
        return (r.Dato.Id, null);
    }

    private async Task EnviarAsync(string? sugerencia)
    {
        if (enviando) return;
        var texto = (sugerencia ?? txtMensaje.Text ?? string.Empty).Trim();
        if (texto.Length == 0 && archivos.Count == 0) return;

        var origen = conversacionId;
        enviando = true;
        error = null;
        var aEnviar = archivos.ToList();
        mensajes.Add(new MensajeIA
        {
            Id = DateTime.Now.Ticks,
            Rol = "user",
            Contenido = texto,
            TieneImagenes = aEnviar.Count > 0,
            CantidadImagenes = aEnviar.Count,
            CreadoEn = DateTime.UtcNow.ToString("o"),
        });
        txtMensaje.Text = string.Empty;
        archivos.Clear();
        PintarAdjuntos();
        PintarMensajes();

        var (id, errorCrear) = await AsegurarConversacionAsync(texto);
        if (id is not int conversacion)
        {
            Terminar(origen, errorCrear);
            return;
        }
        var r = aEnviar.Count > 0
            ? await AgroBotService.AnalizarAsync(conversacion, aEnviar.Select(a => Convert.ToBase64String(a.Datos)).ToList(), texto.Length > 0 ? texto : PromptImagenes)
            : await AgroBotService.EnviarAsync(conversacion, texto);

        if (conversacionId != conversacion)
        {
            enviando = false;
            return;
        }
        if (r.Ok && r.Dato != null)
        {
            mensajes.Add(new MensajeIA
            {
                Id = DateTime.Now.Ticks + 1,
                Rol = "assistant",
                Contenido = r.Dato.Respuesta,
                CreadoEn = DateTime.UtcNow.ToString("o"),
            });
            Terminar(conversacion, null);
            return;
        }
        Terminar(conversacion, MensajeError(r.Mensaje, "AgroBot no pudo responder. Intenta de nuevo."));
    }

    private static string MensajeError(string mensaje, string porDefecto) =>
        string.IsNullOrWhiteSpace(mensaje) ? porDefecto : mensaje;

    private void Terminar(int? origen, string? mensajeError)
    {
        enviando = false;
        if (conversacionId == origen) error = mensajeError;
        ActualizarBotones();
        PintarMensajes();
    }
}
