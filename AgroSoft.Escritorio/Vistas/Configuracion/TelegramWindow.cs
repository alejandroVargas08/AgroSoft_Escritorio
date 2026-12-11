using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Configuracion;

public class TelegramWindow : VentanaModal
{
    private readonly Button btnGenerar;
    private readonly StackPanel zonaCodigo = new() { Spacing = 8, IsVisible = false };
    private readonly SelectableTextBlock lblCodigo;
    private readonly TextBlock lblExpira = UiDron.T(string.Empty, 12, UiDron.Muted);
    private bool trabajando;

    public TelegramWindow() : base("Vincular con Telegram")
    {
        Width = 500;

        Cuerpo.Children.Add(UiDron.T("Genera un código y envíalo al bot @AgroSoftSenaBot en Telegram para recibir tus notificaciones en el chat.", 13, UiDron.Muted));

        btnGenerar = UiDron.Btn("Generar código", "primary", Ico.Check, true, () => _ = GenerarAsync());
        btnGenerar.HorizontalAlignment = HorizontalAlignment.Left;
        Cuerpo.Children.Add(btnGenerar);

        lblCodigo = new SelectableTextBlock
        {
            FontSize = 32,
            FontWeight = FontWeight.Bold,
            Foreground = UiDron.Tc(UiDron.Primario),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 8, 0, 0),
        };
        lblExpira.HorizontalAlignment = HorizontalAlignment.Center;
        lblExpira.TextAlignment = TextAlignment.Center;
        zonaCodigo.Children.Add(lblCodigo);
        zonaCodigo.Children.Add(lblExpira);
        zonaCodigo.Children.Add(UiDron.T("Abre el chat con el bot, escribe o pega el código tal como aparece y espera la confirmación.", 12, UiDron.Muted));
        Cuerpo.Children.Add(zonaCodigo);

        var btnListo = UiDron.Btn("Listo", "ghost", clic: () => Close(true));
        btnListo.HorizontalAlignment = HorizontalAlignment.Right;
        Cuerpo.Children.Add(btnListo);
    }

    private async Task GenerarAsync()
    {
        if (trabajando) return;
        MostrarError(null);
        trabajando = true;
        btnGenerar.IsEnabled = false;
        TextoBoton(btnGenerar, "Generando...");

        var r = await ConfiguracionService.GenerarCodigoTelegramAsync();

        trabajando = false;
        btnGenerar.IsEnabled = true;

        if (!r.Ok || r.Dato == null || string.IsNullOrWhiteSpace(r.Dato.Codigo))
        {
            TextoBoton(btnGenerar, "Generar código");
            MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo generar el código." : r.Mensaje);
            return;
        }

        TextoBoton(btnGenerar, "Generar otro código");
        lblCodigo.Text = r.Dato.Codigo;
        lblExpira.Text = r.Dato.ExpiraEn == default
            ? string.Empty
            : $"Vence a las {r.Dato.ExpiraEn.ToLocalTime():HH:mm}";
        zonaCodigo.IsVisible = true;
    }
}
