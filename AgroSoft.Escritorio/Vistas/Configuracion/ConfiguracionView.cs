using System;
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
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly TextBox txtUrl;
    private readonly TextBlock lblEstado = UiDron.T(string.Empty, 13, UiDron.Muted);
    private readonly TextBlock lblOrigen = UiDron.T(string.Empty, 12, UiDron.Muted);
    private Button? btnProbar;
    private bool trabajando;

    public ConfiguracionView()
    {
        Content = raiz;

        var (url, origen) = Preferencias.ResolverUrl();
        txtUrl = VentanaModal.Texto("http://servidor:3000/api/", url);
        lblOrigen.Text = $"Origen actual: {origen}";
        lblEstado.IsVisible = false;

        Pintar();
    }

    private void Pintar()
    {
        var cabecera = UiDron.Cabecera("Configuración", "Preferencias de la aplicación de escritorio", null);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(Seccion("Servidor", "Dirección de la API a la que se conecta la aplicación.", PanelServidor()));
        raiz.Children.Add(Seccion("Sesión", "Datos de la cuenta con la que iniciaste sesión.", PanelSesion()));
        raiz.Children.Add(Seccion("Acerca de", "Información de esta instalación.", PanelAcerca()));
    }

    private static Control Seccion(string titulo, string subtitulo, Control contenido)
    {
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(UiDron.T(titulo, 16, UiDron.Texto, FontWeight.SemiBold));
        var sub = UiDron.T(subtitulo, 12, UiDron.Muted);
        sub.Margin = new Thickness(0, 0, 0, 12);
        panel.Children.Add(sub);
        panel.Children.Add(contenido);

        var tarjeta = UiDron.Card(panel, new Thickness(20));
        tarjeta.Margin = new Thickness(0, 0, 0, 16);
        return tarjeta;
    }

    private Control PanelServidor()
    {
        var panel = new StackPanel { Spacing = 8 };

        panel.Children.Add(UiDron.T("Dirección del servidor (API)", 13, UiDron.Texto, FontWeight.Medium));
        panel.Children.Add(txtUrl);
        panel.Children.Add(lblOrigen);

        var enUso = UiDron.T($"En uso ahora: {ApiCliente.UrlBase}", 12, UiDron.Muted);
        panel.Children.Add(enUso);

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

    private static Control PanelSesion()
    {
        var sesion = SesionActual.Usuario;
        if (sesion == null) return UiDron.T("No hay una sesión iniciada.", 13, UiDron.Muted);

        return UiDron.Rejilla(2, 12, new Control[]
        {
            Dato("Nombre", string.IsNullOrWhiteSpace(sesion.NombreCompleto) ? sesion.Nombre : sesion.NombreCompleto),
            Dato("Correo", string.IsNullOrWhiteSpace(sesion.Correo) ? "—" : sesion.Correo),
            Dato("Rol", MenuPorRol.Etiqueta(sesion.Rol)),
            Dato("Permisos", sesion.Permisos.Count.ToString()),
        });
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

    private void Estado(string texto, bool exito)
    {
        lblEstado.Text = texto;
        lblEstado.Foreground = UiDron.C(exito ? "#15803D" : "#DC2626");
        lblEstado.IsVisible = true;
    }

    private async Task ProbarAsync()
    {
        if (trabajando) return;
        if (!Preferencias.TryNormalizar(txtUrl.Text, out var url))
        {
            Estado("Escribe una dirección válida que empiece por http:// o https://.", false);
            return;
        }

        trabajando = true;
        if (btnProbar != null) btnProbar.IsEnabled = false;
        Estado("Probando conexión...", true);
        lblEstado.Foreground = UiDron.C(UiDron.Muted);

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
            trabajando = false;
            if (btnProbar != null) btnProbar.IsEnabled = true;
        }
    }

    private void Guardar()
    {
        if (!Preferencias.TryNormalizar(txtUrl.Text, out var url))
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

        txtUrl.Text = url;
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
        txtUrl.Text = url;
        lblOrigen.Text = $"Origen actual: {origen}";
        Estado("Se quitó la preferencia guardada. Reinicia la aplicación para aplicar el cambio.", true);
    }
}
