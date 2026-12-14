using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Principal;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Configuracion;

public class ConfiguracionView : UserControl
{
    private enum Pantalla { Principal, Ayuda, Privacidad }

    private const string IcoAyuda = "CircleQuestionMark";
    private const string IcoEscudo = "Shield";
    private const string IcoSalir = "LogOut";

    private static readonly (string Pregunta, string Respuesta)[] Preguntas =
    {
        ("¿Cómo registrar una nueva incidencia?", "Ve a Incidencias y pulsa Nueva incidencia. Completa el título, tipo, severidad y unidad afectada."),
        ("¿Cómo funciona el sistema de alertas?", "Las alertas se generan automáticamente cuando un sensor supera sus umbrales o cuando el stock cae por debajo del mínimo."),
        ("¿Qué significa cada calidad de cosecha?", "Calidad A: producción premium para mercados selectivos. B: comercial estándar. C: industria o transformación."),
        ("¿Cómo vincular Telegram?", "Ve a Configuración, sección Privacidad y seguridad, y pulsa Vincular. El código generado se envía al bot @AgroSoftSenaBot."),
    };

    private const string TextoPrivacidad =
        "AgroSoft es un sistema desarrollado por el SENA para la gestión agrícola de sus unidades de producción. " +
        "Los datos ingresados son de uso exclusivo para fines académicos y productivos del SENA. " +
        "Toda la información es tratada bajo los lineamientos de la Ley 1581 de 2012 de protección de datos personales de Colombia.";

    private static readonly string[] PuntosPrivacidad =
    {
        "Los datos personales no son compartidos con terceros sin autorización explícita.",
        "Puedes solicitar la eliminación de tus datos contactando al administrador del sistema.",
        "El acceso al sistema requiere autenticación segura con soporte de verificación en dos pasos.",
        "Las sesiones se cierran automáticamente por inactividad para proteger tu cuenta.",
    };

    private readonly StackPanel raiz = new() { Spacing = 0, MaxWidth = 840, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly Action? cerrarSesion;
    private readonly string correo;
    private readonly PreferenciasNotificaciones notificaciones;

    private Pantalla pantalla = Pantalla.Principal;
    private bool desmontado;
    private bool actualizando;
    private bool trabajando;
    private bool cargando = true;
    private bool sinConexion;
    private bool? dosPasos;
    private bool telegramDisponible;
    private bool telegramVinculado;
    private bool confirmandoTelegram;

    private ToggleSwitch? swDosPasos;
    private Button? btnTelegram;
    private TextBlock? lblDosPasos;
    private TextBlock? lblTelegram;
    private TextBlock? lblSeguridad;
    private TextBlock? lblNotificaciones;

    private TextBox? txtUrl;
    private TextBlock? lblEstado;
    private TextBlock? lblOrigen;
    private Button? btnProbar;
    private bool probando;

    public ConfiguracionView() : this(null)
    {
    }

    public ConfiguracionView(Action? cerrarSesion)
    {
        this.cerrarSesion = cerrarSesion;
        correo = SesionActual.Usuario?.Correo ?? string.Empty;
        notificaciones = PreferenciasNotificaciones.Cargar(correo);
        Content = raiz;
        DetachedFromVisualTree += (_, _) => desmontado = true;

        Pintar();
        _ = CargarAsync();
    }

    private void Ir(Pantalla destino)
    {
        pantalla = destino;
        Pintar();
    }

    private void Pintar()
    {
        var urlEscrita = txtUrl?.Text;
        raiz.Children.Clear();

        switch (pantalla)
        {
            case Pantalla.Ayuda:
                PintarAyuda();
                break;
            case Pantalla.Privacidad:
                PintarPrivacidad();
                break;
            default:
                PintarPrincipal(urlEscrita);
                break;
        }
    }

    private void PintarPrincipal(string? urlEscrita)
    {
        // Centrado y angosto como la web
        raiz.MaxWidth = 860;
        raiz.HorizontalAlignment = HorizontalAlignment.Center;
        var cabecera = UiDron.Cabecera("Configuración", "Preferencias de la aplicación de escritorio", null);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(Seccion("Privacidad y seguridad", "Protege el acceso a tu cuenta y vincula tus notificaciones.", PanelSeguridad()));
        raiz.Children.Add(Seccion("Notificaciones", "Elige qué avisos quieres recibir. Se guardan en este equipo.", PanelNotificaciones()));
        raiz.Children.Add(Seccion("Cuenta", "Datos de la cuenta con la que iniciaste sesión.", PanelCuenta()));
        raiz.Children.Add(Seccion("Servidor", "Dirección de la API a la que se conecta la aplicación.", PanelServidor(urlEscrita)));
        raiz.Children.Add(Seccion("Acerca de", "Información de esta instalación.", PanelAcerca()));
    }

    private void PintarAyuda()
    {
        var cabecera = UiDron.Cabecera("Centro de ayuda", "Preguntas frecuentes", () => Ir(Pantalla.Principal));
        cabecera.Margin = new Thickness(0, 0, 0, 20);
        raiz.Children.Add(cabecera);

        foreach (var (pregunta, respuesta) in Preguntas)
        {
            var panel = new StackPanel { Spacing = 6 };
            panel.Children.Add(UiDron.T(pregunta, 14, UiDron.Texto, FontWeight.SemiBold));
            panel.Children.Add(UiDron.T(respuesta, 13, UiDron.Muted));
            var tarjeta = UiDron.Card(panel, new Thickness(20));
            tarjeta.Margin = new Thickness(0, 0, 0, 12);
            raiz.Children.Add(tarjeta);
        }
    }

    private void PintarPrivacidad()
    {
        var cabecera = UiDron.Cabecera("Política de privacidad", "Última actualización: enero de 2024", () => Ir(Pantalla.Principal));
        cabecera.Margin = new Thickness(0, 0, 0, 20);
        raiz.Children.Add(cabecera);

        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(UiDron.T("AgroSoft: política de privacidad", 16, UiDron.Texto, FontWeight.SemiBold));
        panel.Children.Add(UiDron.T(TextoPrivacidad, 13, UiDron.Muted));
        foreach (var punto in PuntosPrivacidad)
        {
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            var viñeta = UiDron.T("•", 13, UiDron.Muted);
            viñeta.Margin = new Thickness(0, 0, 10, 0);
            fila.Children.Add(viñeta);
            var texto = UiDron.T(punto, 13, UiDron.Muted);
            Grid.SetColumn(texto, 1);
            fila.Children.Add(texto);
            panel.Children.Add(fila);
        }
        raiz.Children.Add(UiDron.Card(panel, new Thickness(20)));
    }

    private static Control Seccion(string titulo, string subtitulo, Control contenido)
    {
        // Como la web: solo el título de la sección, sin subtítulo
        var panel = new StackPanel { Spacing = 4 };
        var t = UiDron.T(titulo, 18, UiDron.Texto, FontWeight.SemiBold);
        t.Margin = new Thickness(0, 0, 0, 12);
        panel.Children.Add(t);
        panel.Children.Add(contenido);

        var tarjeta = UiDron.Card(panel, new Thickness(20));
        tarjeta.Margin = new Thickness(0, 0, 0, 16);
        return tarjeta;
    }

    // Icono redondeado de color a la izquierda de cada fila, como la web: (icono, fondo, tinta)
    private static readonly Dictionary<string, (string, string, string)> IconoFila = new()
    {
        ["Verificación en dos pasos"] = ("ShieldCheck", "#D1FAE5", "#047857"),
        ["Vincular con Telegram"] = ("Send", "#E0F2FE", "#0369A1"),
        ["Alertas de sensores"] = ("Radio", "#E0F2FE", "#0369A1"),
        ["Stock bajo"] = ("Package", "#FFF3E0", "#F16C07"),
        ["Actividades vencidas"] = ("CalendarClock", "#FEE2E2", "#DC2626"),
        ["Nuevas incidencias"] = ("TriangleExclamationPoint", "#FEE2E2", "#DC2626"),
    };

    private static Grid FilaConControl(string titulo, TextBlock? sub, Control derecha)
    {
        var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 8, 0, 8) };
        if (IconoFila.TryGetValue(titulo, out var ico))
        {
            fila.Children.Add(new Border
            {
                Width = 40,
                Height = 40,
                CornerRadius = new CornerRadius(10),
                Background = UiDron.C(ico.Item2),
                Margin = new Thickness(0, 0, 14, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = UiDron.I(ico.Item1, ico.Item3, 18),
            });
        }
        var textos = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        textos.Children.Add(UiDron.T(titulo, 15, UiDron.Texto, sub == null ? FontWeight.Normal : FontWeight.SemiBold));
        if (sub != null) textos.Children.Add(sub);
        Grid.SetColumn(textos, 1);
        fila.Children.Add(textos);

        derecha.VerticalAlignment = VerticalAlignment.Center;
        derecha.Margin = new Thickness(16, 0, 0, 0);
        Grid.SetColumn(derecha, 2);
        fila.Children.Add(derecha);
        return fila;
    }

    private static TextBlock Mensaje()
    {
        var etiqueta = UiDron.T(string.Empty, 12, UiDron.Muted);
        etiqueta.IsVisible = false;
        return etiqueta;
    }

    private static void Mostrar(TextBlock? etiqueta, string? texto, bool exito)
    {
        if (etiqueta == null) return;
        etiqueta.Text = texto ?? string.Empty;
        etiqueta.IsVisible = !string.IsNullOrEmpty(texto);
        etiqueta.Foreground = UiDron.Tc(exito ? "#15803D" : "#DC2626");
    }

    private Control PanelSeguridad()
    {
        var panel = new StackPanel { Spacing = 4 };

        swDosPasos = new ToggleSwitch { OnContent = "Activada", OffContent = "Desactivada", IsEnabled = false };
        swDosPasos.IsCheckedChanged += (_, _) =>
        {
            if (!actualizando) _ = CambiarDosPasosAsync();
        };
        lblDosPasos = UiDron.T(string.Empty, 12, UiDron.Muted);
        panel.Children.Add(FilaConControl("Verificación en dos pasos", lblDosPasos, swDosPasos));

        btnTelegram = UiDron.Btn("Vincular", "outline", "Send", true, () => _ = PulsarTelegramAsync());
        lblTelegram = UiDron.T(string.Empty, 12, UiDron.Muted);
        panel.Children.Add(FilaConControl("Vincular con Telegram", lblTelegram, btnTelegram));

        lblSeguridad = Mensaje();
        panel.Children.Add(lblSeguridad);

        ActualizarSeguridad();
        return panel;
    }

    private void ActualizarSeguridad()
    {
        if (swDosPasos == null || lblDosPasos == null || btnTelegram == null || lblTelegram == null) return;

        actualizando = true;
        lblDosPasos.Text = cargando ? "Consultando..."
            : sinConexion ? "Sin conexión con el servidor"
            : dosPasos.HasValue ? "Código por correo al iniciar sesión"
            : "No disponible en este servidor";
        swDosPasos.IsChecked = dosPasos ?? false;
        swDosPasos.IsEnabled = !cargando && !trabajando && dosPasos.HasValue;
        actualizando = false;

        lblTelegram.Text = cargando ? "Consultando..."
            : sinConexion ? "Sin conexión con el servidor"
            : !telegramDisponible ? "El bot no está activo en este servidor"
            : telegramVinculado ? "Tu cuenta está vinculada al bot"
            : "Recibe notificaciones en Telegram";
        VentanaModal.TextoBoton(btnTelegram, !telegramVinculado ? "Vincular" : confirmandoTelegram ? "Confirmar" : "Desvincular");
        btnTelegram.IsEnabled = !cargando && !trabajando && !sinConexion && telegramDisponible;
    }

    private async Task CargarAsync()
    {
        var tareaDosPasos = ConfiguracionService.EstadoDosPasosAsync();
        var tareaTelegram = ConfiguracionService.EstadoTelegramAsync();
        await Task.WhenAll(tareaDosPasos, tareaTelegram);
        if (desmontado) return;

        var rDosPasos = await tareaDosPasos;
        var rTelegram = await tareaTelegram;

        sinConexion = (!rDosPasos.Ok && (int)rDosPasos.Estado == 0) && (!rTelegram.Ok && (int)rTelegram.Estado == 0);
        dosPasos = rDosPasos.Ok && rDosPasos.Dato != null ? rDosPasos.Dato.Activo : null;
        telegramDisponible = rTelegram.Ok && rTelegram.Dato != null;
        telegramVinculado = telegramDisponible && rTelegram.Dato!.Vinculado;
        cargando = false;
        ActualizarSeguridad();
    }

    private async Task CambiarDosPasosAsync()
    {
        if (trabajando || swDosPasos?.IsChecked is not bool nuevo) return;

        trabajando = true;
        swDosPasos.IsEnabled = false;
        Mostrar(lblSeguridad, null, true);

        var r = await ConfiguracionService.CambiarDosPasosAsync(nuevo);
        if (desmontado) return;

        trabajando = false;
        if (r.Ok)
        {
            dosPasos = nuevo;
            Mostrar(lblSeguridad, nuevo ? "Verificación en dos pasos activada." : "Verificación en dos pasos desactivada.", true);
        }
        else
        {
            Mostrar(lblSeguridad, string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo cambiar la verificación en dos pasos." : r.Mensaje, false);
        }
        ActualizarSeguridad();
    }

    private async Task RefrescarTelegramAsync()
    {
        var r = await ConfiguracionService.EstadoTelegramAsync();
        if (desmontado) return;

        sinConexion = !r.Ok && (int)r.Estado == 0;
        telegramDisponible = r.Ok && r.Dato != null;
        telegramVinculado = telegramDisponible && r.Dato!.Vinculado;
        ActualizarSeguridad();
    }

    private async Task PulsarTelegramAsync()
    {
        if (trabajando) return;
        Mostrar(lblSeguridad, null, true);

        if (!telegramVinculado)
        {
            var ventana = new TelegramWindow();
            if (TopLevel.GetTopLevel(this) is Window dueno) await ventana.ShowDialog<bool>(dueno);
            else ventana.Show();
            if (desmontado) return;
            await RefrescarTelegramAsync();
            return;
        }

        if (!confirmandoTelegram)
        {
            confirmandoTelegram = true;
            Mostrar(lblSeguridad, "Pulsa Confirmar para desvincular tu cuenta. Dejarás de recibir notificaciones en el chat.", false);
            ActualizarSeguridad();
            return;
        }

        confirmandoTelegram = false;
        trabajando = true;
        ActualizarSeguridad();

        var r = await ConfiguracionService.DesvincularTelegramAsync();
        if (desmontado) return;

        trabajando = false;
        if (r.Ok) Mostrar(lblSeguridad, "Cuenta desvinculada de Telegram.", true);
        else Mostrar(lblSeguridad, string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo desvincular Telegram." : r.Mensaje, false);
        await RefrescarTelegramAsync();
    }

    private Control PanelNotificaciones()
    {
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(FilaNotificacion("Alertas de sensores", "Cuando un sensor supera sus umbrales.", () => notificaciones.Sensores, v => notificaciones.Sensores = v));
        panel.Children.Add(FilaNotificacion("Stock bajo", "Cuando un insumo baja del mínimo en el inventario.", () => notificaciones.Stock, v => notificaciones.Stock = v));
        panel.Children.Add(FilaNotificacion("Actividades vencidas", "Cuando una actividad pasa su fecha límite.", () => notificaciones.Actividades, v => notificaciones.Actividades = v));
        panel.Children.Add(FilaNotificacion("Nuevas incidencias", "Cuando se reporta una incidencia en los cultivos.", () => notificaciones.Incidencias, v => notificaciones.Incidencias = v));
        lblNotificaciones = Mensaje();
        panel.Children.Add(lblNotificaciones);
        return panel;
    }

    private Control FilaNotificacion(string titulo, string descripcion, Func<bool> leer, Action<bool> escribir)
    {
        var interruptor = new ToggleSwitch { IsChecked = leer(), OnContent = string.Empty, OffContent = string.Empty };
        interruptor.IsCheckedChanged += (_, _) =>
        {
            if (actualizando) return;
            var valor = interruptor.IsChecked == true;
            escribir(valor);
            var error = notificaciones.Guardar(correo);
            if (error != null)
            {
                escribir(!valor);
                actualizando = true;
                interruptor.IsChecked = !valor;
                actualizando = false;
                Mostrar(lblNotificaciones, error, false);
                return;
            }
            Mostrar(lblNotificaciones, "Preferencia guardada.", true);
        };
        // La web solo muestra el nombre del aviso
        return FilaConControl(titulo, null, interruptor);
    }

    private Control PanelCuenta()
    {
        var panel = new StackPanel { Spacing = 12 };
        var sesion = SesionActual.Usuario;

        // Como la web: la tarjeta Cuenta solo lleva los enlaces
        if (sesion == null)
        {
            panel.Children.Add(UiDron.T("No hay una sesión iniciada.", 13, UiDron.Muted));
        }

        var enlaces = new StackPanel { Spacing = 2, Margin = new Thickness(0, 4, 0, 0) };
        enlaces.Children.Add(Enlace("Centro de ayuda", IcoAyuda, "ghost", () => Ir(Pantalla.Ayuda)));
        enlaces.Children.Add(Enlace("Política de privacidad", IcoEscudo, "ghost", () => Ir(Pantalla.Privacidad)));
        if (cerrarSesion != null) enlaces.Children.Add(Enlace("Cerrar sesión", IcoSalir, "rojo", cerrarSesion));
        panel.Children.Add(enlaces);
        return panel;
    }

    private static Button Enlace(string texto, string icono, string variante, Action clic)
    {
        var boton = UiDron.Btn(texto, variante, icono, false, clic);
        boton.HorizontalAlignment = HorizontalAlignment.Stretch;
        boton.HorizontalContentAlignment = HorizontalAlignment.Left;
        return boton;
    }

    private Control PanelServidor(string? urlEscrita)
    {
        var (url, origen) = Preferencias.ResolverUrl();
        txtUrl = VentanaModal.Texto("http://servidor:3000/api/", urlEscrita ?? url);
        lblOrigen = UiDron.T($"Origen actual: {origen}", 12, UiDron.Muted);
        lblEstado = UiDron.T(string.Empty, 13, UiDron.Muted);
        lblEstado.IsVisible = false;

        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(UiDron.T("Dirección del servidor (API)", 13, UiDron.Texto, FontWeight.Medium));
        panel.Children.Add(txtUrl);
        panel.Children.Add(lblOrigen);
        panel.Children.Add(UiDron.T(
            ApiCliente.Configurado ? $"En uso ahora: {ApiCliente.UrlBase}" : "No hay un servidor configurado.",
            12, UiDron.Muted));
        panel.Children.Add(lblEstado);

        btnProbar = UiDron.Btn("Probar conexión", "outline", Ico.Info, true, () => _ = ProbarAsync());
        var btnGuardar = UiDron.Btn("Guardar", "primary", Ico.Check, true, () => Guardar());
        var btnRestaurar = UiDron.Btn("Restaurar", "ghost", clic: () => Restaurar());

        var botones = new WrapPanel { ItemSpacing = 8, LineSpacing = 8, Margin = new Thickness(0, 4, 0, 0) };
        botones.Children.Add(btnProbar);
        botones.Children.Add(btnGuardar);
        botones.Children.Add(btnRestaurar);
        panel.Children.Add(botones);

        panel.Children.Add(UiDron.T("El cambio de servidor se aplica al reiniciar la aplicación. Si la variable de entorno AGROSOFT_API_URL está definida, tiene prioridad sobre lo guardado aquí.", 12, UiDron.Muted));
        return panel;
    }

    private static Control PanelAcerca()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "—";
        return UiDron.Rejilla(2, 12, new Control[]
        {
            Dato("Aplicación", "AgroSoft Escritorio"),
            Dato("Versión", version),
            Dato("Entorno de ejecución", RuntimeInformation.FrameworkDescription),
            Dato("Sistema operativo", RuntimeInformation.OSDescription),
            Dato("Carpeta de preferencias", Preferencias.Carpeta),
        });
    }

    private static Control Dato(string etiqueta, string valor)
    {
        var panel = new StackPanel { Spacing = 0 };
        var v = UiDron.T(valor, 13, UiDron.Texto, FontWeight.SemiBold);
        v.TextTrimming = TextTrimming.CharacterEllipsis;
        panel.Children.Add(v);
        panel.Children.Add(UiDron.T(etiqueta, 11, UiDron.Muted));
        return panel;
    }

    private void Estado(string texto, bool exito) => Mostrar(lblEstado, texto, exito);

    private async Task ProbarAsync()
    {
        if (probando) return;
        if (!Preferencias.TryNormalizar(txtUrl?.Text, out var url))
        {
            Estado("Escribe una dirección válida que empiece por http:// o https://.", false);
            return;
        }

        probando = true;
        if (btnProbar != null) btnProbar.IsEnabled = false;
        Estado("Probando conexión...", true);
        if (lblEstado != null) lblEstado.Foreground = UiDron.Tc(UiDron.Muted);

        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
            var reloj = Stopwatch.StartNew();
            using var respuesta = await http.GetAsync(url);
            reloj.Stop();
            Estado($"Servidor alcanzable (respuesta {(int)respuesta.StatusCode}) en {reloj.ElapsedMilliseconds} ms.", true);
        }
        catch (TaskCanceledException)
        {
            Estado("El servidor no respondió a tiempo.", false);
        }
        catch (HttpRequestException ex)
        {
            Estado($"No se pudo conectar: {ex.Message}", false);
        }
        catch (Exception ex)
        {
            Estado($"Error al probar la conexión: {ex.Message}", false);
        }
        finally
        {
            probando = false;
            if (btnProbar != null) btnProbar.IsEnabled = true;
        }
    }

    private void Guardar()
    {
        if (!Preferencias.TryNormalizar(txtUrl?.Text, out var url))
        {
            Estado("Escribe una dirección válida que empiece por http:// o https://.", false);
            return;
        }

        var error = Preferencias.GuardarApiUrl(url);
        if (error != null)
        {
            Estado(error, false);
            return;
        }

        if (txtUrl != null) txtUrl.Text = url;
        Estado("Guardado. Reinicia la aplicación para conectarte al nuevo servidor.", true);
    }

    private void Restaurar()
    {
        var error = Preferencias.GuardarApiUrl(null);
        if (error != null)
        {
            Estado(error, false);
            return;
        }

        var (url, origen) = Preferencias.ResolverUrl();
        if (txtUrl != null) txtUrl.Text = url;
        if (lblOrigen != null) lblOrigen.Text = $"Origen actual: {origen}";
        Estado("Se quitó la preferencia guardada. Reinicia la aplicación para aplicar el cambio.", true);
    }
}
