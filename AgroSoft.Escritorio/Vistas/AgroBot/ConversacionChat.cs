using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.AgroBot;

public static class IcoBot
{
    public const string Bot = "Bot";
    public const string Imagen = "ImagePlus";
    public const string Enviar = "Send";
    public const string Destello = "Sparkles";
    public const string Mensaje = "MessageCircle";
    public const string Abajo = "ChevronDown";
    public const string Atras = "ChevronLeft";
}

public class ConversacionChat : UserControl
{
    private const int MaxImagenes = 5;
    private const int MaxBytes = 5 * 1024 * 1024;
    private const string PromptImagenes = "Analiza estas imágenes de un cultivo agrícola. Indica el estado de las hojas, posibles plagas o enfermedades, y recomendaciones.";
    private const string Destructivo = "#D4183D";

    private static readonly string[] Sugerencias =
    {
        "¿Qué plagas son comunes en el Café?",
        "Analiza los síntomas de mi cultivo",
        "¿Cómo tratar la broca en mi cultivo?",
        "Revisa los niveles del sensor Lote A",
    };

    private static readonly FilePickerFileType TiposImagen = new("Imágenes")
    {
        Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.gif", "*.bmp", "*.webp", "*.heic", "*.heif" },
        AppleUniformTypeIdentifiers = new[] { "public.image" },
        MimeTypes = new[] { "image/*" },
    };

    private static readonly Regex Titulo = new(@"^\s*#{1,6}\s+(.*)$");
    private static readonly Regex Vineta = new(@"^(\s*)[*-]\s+(.*)$");
    private static readonly Regex Negrita = new(@"(\*\*[^*]+\*\*)");

    private readonly int usuarioId;
    private readonly string nombreUsuario;
    private readonly Action<int> alCrear;
    private readonly ScrollViewer desplazador = new() { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    private readonly Panel zonaMensajes = new();
    private readonly WrapPanel adjuntos = new() { ItemSpacing = 8, LineSpacing = 8, Margin = new Thickness(0, 0, 0, 8), HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBox txtMensaje = new() { PlaceholderText = "Escribe tu consulta...", FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly Border btnEnviar;
    private readonly Border btnImagen;
    private readonly TextBlock lblMaximo = UiDron.T($"Máximo {MaxImagenes} imágenes por consulta.", 10, "#F16C07");
    private readonly TextBlock lblTamano = UiDron.T(string.Empty, 10, Destructivo);
    private readonly List<(string Nombre, byte[] Datos)> archivos = new();
    private readonly Dictionary<long, List<byte[]>> imagenesLocales = new();
    private List<MensajeIA> mensajes = new();
    private DispatcherTimer? ocultarTamano;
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
            Child = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = UiDron.I(IcoBot.Enviar, "#FFFFFF", 16) },
        };
        btnEnviar.PointerEntered += (_, _) => btnEnviar.Background = UiDron.C("#E62D7A3E");
        btnEnviar.PointerExited += (_, _) => btnEnviar.Background = UiDron.C(UiDron.Primario);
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
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(12, 6, 6, 6),
            MaxWidth = 672,
            Background = UiDron.C("#FFFFFF"),
            BoxShadow = BoxShadows.Parse("0 1 2 0 #0D000000"),
            Child = barra,
        };
        txtMensaje.GotFocus += (_, _) => pastilla.BorderBrush = UiDron.C("#662D7A3E");
        txtMensaje.LostFocus += (_, _) => pastilla.BorderBrush = UiDron.C(UiDron.Borde);

        lblMaximo.HorizontalAlignment = HorizontalAlignment.Center;
        lblMaximo.Margin = new Thickness(0, 4, 0, 0);
        lblTamano.HorizontalAlignment = HorizontalAlignment.Center;
        lblTamano.Margin = new Thickness(0, 4, 0, 0);
        lblTamano.IsVisible = false;
        var aviso = UiDron.T("AgroBot puede cometer errores. Verifica con un agrónomo.", 10, UiDron.Muted);
        aviso.HorizontalAlignment = HorizontalAlignment.Center;
        aviso.Margin = new Thickness(0, 8, 0, 0);
        adjuntos.MaxWidth = 672;

        var entrada = new StackPanel();
        entrada.Children.Add(adjuntos);
        entrada.Children.Add(pastilla);
        entrada.Children.Add(lblMaximo);
        entrada.Children.Add(lblTamano);
        entrada.Children.Add(aviso);
        var pie = new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(12),
            Child = entrada,
        };

        var contenedor = new Border { Padding = new Thickness(16), Child = zonaMensajes };
        desplazador.Content = contenedor;
        desplazador.SizeChanged += (_, e) => contenedor.MinHeight = e.NewSize.Height;

        var dock = new DockPanel { Background = UiDron.C("#FFFFFF") };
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
        if (!r.Ok) error = "No se pudo cargar el historial.";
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
            FileTypeFilter = new[] { TiposImagen },
        });
        string? aviso = null;
        foreach (var archivo in elegidos)
        {
            if (archivos.Count >= MaxImagenes) break;
            byte[] datos;
            await using (var flujo = await archivo.OpenReadAsync())
            using (var memoria = new MemoryStream())
            {
                await flujo.CopyToAsync(memoria);
                datos = memoria.ToArray();
            }
            var nombre = archivo.Name;
            if (EsHeic(nombre, datos))
            {
                var jpeg = await ConvertirAJpegAsync(datos);
                if (jpeg == null)
                {
                    aviso = "No se pudo convertir la foto HEIC. Expórtala como JPG.";
                    continue;
                }
                datos = jpeg;
                nombre = Path.ChangeExtension(nombre, ".jpg");
            }
            if (datos.Length > MaxBytes)
            {
                aviso ??= "Máximo 5 MB";
                continue;
            }
            archivos.Add((nombre, datos));
        }
        if (aviso != null) Avisar(aviso);
        PintarAdjuntos();
    }

    private static bool EsHeic(string nombre, byte[] datos)
    {
        var extension = Path.GetExtension(nombre).ToLowerInvariant();
        if (extension is ".heic" or ".heif") return true;
        if (datos.Length < 12) return false;
        var marca = System.Text.Encoding.ASCII.GetString(datos, 4, 8);
        return marca is "ftypheic" or "ftypheix" or "ftyphevc" or "ftypmif1" or "ftypmsf1";
    }

    private static async Task<byte[]?> ConvertirAJpegAsync(byte[] datos)
    {
        if (!OperatingSystem.IsMacOS()) return null;
        var entrada = Path.Combine(Path.GetTempPath(), $"agrobot-{Guid.NewGuid():N}.heic");
        var salida = Path.ChangeExtension(entrada, ".jpg");
        try
        {
            await File.WriteAllBytesAsync(entrada, datos);
            var info = new ProcessStartInfo("/usr/bin/sips") { UseShellExecute = false, CreateNoWindow = true };
            foreach (var argumento in new[] { "-s", "format", "jpeg", "-s", "formatOptions", "85", "-Z", "2048", entrada, "--out", salida })
            {
                info.ArgumentList.Add(argumento);
            }
            using var proceso = Process.Start(info);
            if (proceso == null) return null;
            await proceso.WaitForExitAsync();
            return proceso.ExitCode == 0 && File.Exists(salida) ? await File.ReadAllBytesAsync(salida) : null;
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            try { File.Delete(entrada); } catch (Exception) { }
            try { File.Delete(salida); } catch (Exception) { }
        }
    }

    private void Avisar(string texto)
    {
        lblTamano.Text = texto;
        lblTamano.IsVisible = true;
        ocultarTamano?.Stop();
        ocultarTamano = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        ocultarTamano.Tick += (_, _) =>
        {
            lblTamano.IsVisible = false;
            ocultarTamano?.Stop();
        };
        ocultarTamano.Start();
    }

    private static Bitmap? Miniatura(byte[] datos, int ancho)
    {
        try
        {
            using var flujo = new MemoryStream(datos);
            return Bitmap.DecodeToWidth(flujo, ancho);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void PintarAdjuntos()
    {
        adjuntos.Children.Clear();
        adjuntos.IsVisible = archivos.Count > 0;
        for (var i = 0; i < archivos.Count; i++)
        {
            var indice = i;
            Control vista = Miniatura(archivos[i].Datos, 80) is { } bmp
                ? new Image { Source = bmp, Stretch = Stretch.UniformToFill }
                : new Border { Background = UiDron.C(UiDron.MutedFondo), Child = UiDron.I(Ico.Imagenes, UiDron.Muted, 16) };
            var foto = new Border
            {
                Width = 40,
                Height = 40,
                CornerRadius = new CornerRadius(8),
                BorderBrush = UiDron.C(UiDron.Borde),
                BorderThickness = new Thickness(1),
                ClipToBounds = true,
                Child = vista,
            };
            ToolTip.SetTip(foto, archivos[i].Nombre);

            var quitar = new Border
            {
                Width = 16,
                Height = 16,
                CornerRadius = new CornerRadius(8),
                Background = UiDron.C(Destructivo),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, -4, -4, 0),
                Child = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = UiDron.I(Ico.X, "#FFFFFF", 8) },
            };
            ToolTip.SetTip(quitar, $"Quitar {archivos[i].Nombre}");
            Clic(quitar, () =>
            {
                archivos.RemoveAt(indice);
                PintarAdjuntos();
            });

            var celda = new Panel { Width = 40, Height = 40, VerticalAlignment = VerticalAlignment.Center };
            celda.Children.Add(foto);
            celda.Children.Add(quitar);
            adjuntos.Children.Add(celda);
        }
        if (archivos.Count > 0)
        {
            var nota = UiDron.T(archivos.Count == 1 ? "Imagen adjunta." : $"{archivos.Count} imágenes adjuntas.", 12, UiDron.Muted, envolver: false);
            nota.VerticalAlignment = VerticalAlignment.Center;
            adjuntos.Children.Add(nota);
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

        var lista = new StackPanel { Spacing = 12, MaxWidth = 672, VerticalAlignment = VerticalAlignment.Top };
        if (cargandoHistorial)
        {
            var cargando = UiDron.T("Cargando conversación...", 14, UiDron.Muted);
            cargando.HorizontalAlignment = HorizontalAlignment.Center;
            cargando.Margin = new Thickness(0, 24);
            lista.Children.Add(cargando);
        }
        foreach (var m in mensajes) lista.Children.Add(Burbuja(m));
        if (enviando) lista.Children.Add(Escribiendo());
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

    private Control AvatarUsuario()
    {
        var inicial = UiDron.T(nombreUsuario[..1].ToUpper(), 14, UiDron.Primario, FontWeight.Bold, false);
        inicial.HorizontalAlignment = HorizontalAlignment.Center;
        return new Border
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(12),
            Background = UiDron.C(UiDron.MutedFondo),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 2, 0, 0),
            Child = inicial,
        };
    }

    private static Control AvatarBot() => new Border
    {
        Width = 32,
        Height = 32,
        CornerRadius = new CornerRadius(12),
        Background = UiDron.C(UiDron.Primario),
        VerticalAlignment = VerticalAlignment.Top,
        Margin = new Thickness(0, 2, 0, 0),
        Child = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = UiDron.I(IcoBot.Bot, "#FFFFFF", 14) },
    };

    private static Grid FilaMensaje(bool esUsuario, Control avatar, Control contenido)
    {
        var fila = new Grid { ColumnDefinitions = esUsuario ? new ColumnDefinitions("25*,75*,Auto") : new ColumnDefinitions("Auto,75*,25*") };
        avatar.Margin = new Thickness(esUsuario ? 12 : 0, 2, esUsuario ? 0 : 12, 0);
        Grid.SetColumn(avatar, esUsuario ? 2 : 0);
        Grid.SetColumn(contenido, 1);
        fila.Children.Add(avatar);
        fila.Children.Add(contenido);
        return fila;
    }

    private Control Burbuja(MensajeIA m)
    {
        var esUsuario = m.Rol == "user";
        var alineacion = esUsuario ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        var columna = new StackPanel { Spacing = 6, HorizontalAlignment = alineacion };

        if (imagenesLocales.TryGetValue(m.Id, out var fotos) && fotos.Count > 0)
        {
            var galeria = new WrapPanel { ItemSpacing = 6, LineSpacing = 6, HorizontalAlignment = HorizontalAlignment.Right };
            foreach (var datos in fotos)
            {
                if (Miniatura(datos, 640) is not { } bmp) continue;
                galeria.Children.Add(new Border
                {
                    CornerRadius = new CornerRadius(12),
                    BorderBrush = UiDron.C(UiDron.Borde),
                    BorderThickness = new Thickness(1),
                    ClipToBounds = true,
                    Child = new Image { Source = bmp, MaxWidth = 320, MaxHeight = 192, Stretch = Stretch.Uniform },
                });
            }
            columna.Children.Add(galeria);
        }
        else if (m.TieneImagenes)
        {
            var nota = UiDron.Fila(4, UiDron.I("Paperclip", UiDron.Muted, 12), UiDron.T($"{m.CantidadImagenes} imagen(es) adjunta(s)", 12, UiDron.Muted, envolver: false));
            nota.HorizontalAlignment = alineacion;
            columna.Children.Add(nota);
        }

        if (m.Contenido.Length > 0)
        {
            var color = esUsuario ? "#FFFFFF" : UiDron.Texto;
            var texto = new SelectableTextBlock
            {
                FontSize = 14,
                LineHeight = 22,
                TextWrapping = TextWrapping.Wrap,
                Foreground = UiDron.Tc(color),
                Inlines = ConFormato(m.Contenido),
            };
            columna.Children.Add(new Border
            {
                Background = UiDron.C(esUsuario ? UiDron.Primario : UiDron.MutedFondo),
                CornerRadius = esUsuario ? new CornerRadius(16, 2, 16, 16) : new CornerRadius(2, 16, 16, 16),
                Padding = new Thickness(16, 10),
                HorizontalAlignment = alineacion,
                Child = texto,
            });
        }

        var hora = UiDron.T(Hora(m.CreadoEn), 10, UiDron.Muted, envolver: false);
        hora.Margin = new Thickness(4, 0);
        hora.HorizontalAlignment = alineacion;
        columna.Children.Add(hora);

        return FilaMensaje(esUsuario, esUsuario ? AvatarUsuario() : AvatarBot(), columna);
    }

    private static string Hora(string iso)
    {
        if (!DateTimeOffset.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var fecha)) return string.Empty;
        var local = fecha.ToLocalTime();
        try
        {
            return local.ToString("hh:mm tt", CultureInfo.GetCultureInfo("es-CO"));
        }
        catch (CultureNotFoundException)
        {
            return local.ToString("HH:mm", CultureInfo.InvariantCulture);
        }
    }

    private static InlineCollection ConFormato(string texto)
    {
        var inlines = new InlineCollection();
        var lineas = texto.Replace("\r\n", "\n").Split('\n');
        for (var i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i];
            var titulo = Titulo.Match(linea);
            var vineta = Vineta.Match(linea);
            if (titulo.Success)
            {
                AgregarNegritas(inlines, titulo.Groups[1].Value, true);
            }
            else if (vineta.Success)
            {
                inlines.Add(new Run(vineta.Groups[1].Value + "• "));
                AgregarNegritas(inlines, vineta.Groups[2].Value, false);
            }
            else
            {
                AgregarNegritas(inlines, linea, false);
            }
            if (i < lineas.Length - 1) inlines.Add(new LineBreak());
        }
        return inlines;
    }

    private static void AgregarNegritas(InlineCollection inlines, string texto, bool todoNegrita)
    {
        foreach (var parte in Negrita.Split(texto))
        {
            if (parte.Length == 0) continue;
            var esNegrita = parte.Length > 4 && parte.StartsWith("**") && parte.EndsWith("**");
            var contenido = esNegrita ? parte[2..^2] : parte;
            inlines.Add(new Run(contenido) { FontWeight = esNegrita || todoNegrita ? FontWeight.Bold : FontWeight.Normal });
        }
    }

    private static Control Escribiendo()
    {
        var puntos = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(4, 2) };
        var lista = new List<TranslateTransform>();
        for (var i = 0; i < 3; i++)
        {
            var desplazamiento = new TranslateTransform();
            lista.Add(desplazamiento);
            puntos.Children.Add(new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(4),
                Background = UiDron.C("#662D7A3E"),
                RenderTransform = desplazamiento,
            });
        }
        Animacion.EnBucle(puntos, t =>
        {
            for (var i = 0; i < lista.Count; i++)
            {
                var fase = t - i * 0.2;
                lista[i].Y = fase < 0 ? 0 : -4 * Math.Abs(Math.Cos(Math.PI * fase));
            }
        });

        var burbuja = new Border
        {
            Background = UiDron.C(UiDron.MutedFondo),
            CornerRadius = new CornerRadius(2, 16, 16, 16),
            Padding = new Thickness(16, 14, 16, 10),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = puntos,
        };
        return FilaMensaje(false, AvatarBot(), burbuja);
    }

    private Control Bienvenida()
    {
        var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 16, 0, 0) };

        Control imagenLogo;
        try
        {
            imagenLogo = new Image { Source = new Bitmap(AssetLoader.Open(new Uri(App.Recurso("Assets/logo-agrosoft.png")))), Stretch = Stretch.UniformToFill };
        }
        catch (Exception)
        {
            imagenLogo = new Border
            {
                Background = UiDron.C(UiDron.Primario),
                Child = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = UiDron.I(Ico.Brote, "#FFFFFF", 26) },
            };
        }
        panel.Children.Add(new Border
        {
            Width = 56,
            Height = 56,
            CornerRadius = new CornerRadius(16),
            ClipToBounds = true,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 12),
            BoxShadow = BoxShadows.Parse("0 4 6 0 #1A000000"),
            Child = imagenLogo,
        });

        var hola = UiDron.T($"Hola, {nombreUsuario} 👋", 20, UiDron.Texto, FontWeight.Bold);
        hola.HorizontalAlignment = HorizontalAlignment.Center;
        hola.TextAlignment = TextAlignment.Center;
        panel.Children.Add(hola);

        var partes = new InlineCollection
        {
            new Run("Soy "),
            new Run("AgroBot") { FontWeight = FontWeight.SemiBold, Foreground = UiDron.Tc(UiDron.Texto) },
            new Run(". Pregúntame sobre cultivos, plagas o envíame fotos para analizarlas."),
        };
        panel.Children.Add(new TextBlock
        {
            FontSize = 14,
            Foreground = UiDron.Tc(UiDron.Muted),
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            MaxWidth = 320,
            Margin = new Thickness(0, 4, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Inlines = partes,
        });

        var lista = new StackPanel { Spacing = 8, MaxWidth = 448, Margin = new Thickness(0, 24, 0, 0), HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var s in Sugerencias)
        {
            var etiqueta = UiDron.T(s, 14, UiDron.Texto);
            etiqueta.VerticalAlignment = VerticalAlignment.Center;
            var icono = UiDron.I(IcoBot.Destello, UiDron.Primario, 14);
            icono.Margin = new Thickness(0, 0, 8, 0);
            icono.VerticalAlignment = VerticalAlignment.Center;
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            fila.Children.Add(icono);
            Grid.SetColumn(etiqueta, 1);
            fila.Children.Add(etiqueta);

            var pastilla = new Border
            {
                Background = UiDron.C("#FFFFFF"),
                BorderBrush = UiDron.C(UiDron.Borde),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(999),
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
                pastilla.Background = UiDron.C("#FFFFFF");
                pastilla.BorderBrush = UiDron.C(UiDron.Borde);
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
        if (!r.Ok || r.Dato == null) return (null, MensajeError(r.Mensaje));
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
        var idOptimista = DateTime.Now.Ticks;
        if (aEnviar.Count > 0) imagenesLocales[idOptimista] = aEnviar.Select(a => a.Datos).ToList();
        mensajes.Add(new MensajeIA
        {
            Id = idOptimista,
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
        Terminar(conversacion, MensajeError(r.Mensaje));
    }

    private static string MensajeError(string mensaje) =>
        string.IsNullOrWhiteSpace(mensaje) || mensaje.Contains("internal server error", StringComparison.OrdinalIgnoreCase)
            ? "AgroBot no pudo responder. Intenta de nuevo."
            : mensaje;

    private void Terminar(int? origen, string? mensajeError)
    {
        enviando = false;
        if (conversacionId == origen) error = mensajeError;
        ActualizarBotones();
        PintarMensajes();
    }
}
