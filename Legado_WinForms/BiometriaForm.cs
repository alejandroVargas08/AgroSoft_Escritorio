using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Trabajo_Janier
{
    public enum ModoBiometrico
    {
        Rostro,
        Postura,
        Voz
    }

    public enum AccionCaptura
    {
        Login,
        Registro,
        Referencia
    }

    public class BiometriaForm : Form
    {
        private const string Host = "agrosoft.local";
        private readonly ModoBiometrico modo;
        private readonly AccionCaptura accion;
        private readonly WebView2 web;

        public string[] Fotos { get; private set; } = Array.Empty<string>();
        public string MensajeError { get; private set; } = string.Empty;

        public BiometriaForm(ModoBiometrico modo, AccionCaptura accion)
        {
            this.modo = modo;
            this.accion = accion;
            Text = accion switch
            {
                AccionCaptura.Registro => "AgroSoft | Registro de rostro",
                AccionCaptura.Referencia => "AgroSoft | Cara de referencia",
                _ => "AgroSoft | Verificación"
            };
            ClientSize = new Size(560, 600);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(247, 249, 246);

            web = new WebView2 { Dock = DockStyle.Fill };
            Controls.Add(web);
            Load += async (_, _) => await IniciarAsync();
        }

        private async Task IniciarAsync()
        {
            try
            {
                string datos = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AgroSoft", "WebView2");
                var entorno = await CoreWebView2Environment.CreateAsync(null, datos);
                await web.EnsureCoreWebView2Async(entorno);

                web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                web.CoreWebView2.SetVirtualHostNameToFolderMapping(
                    Host,
                    Path.Combine(AppContext.BaseDirectory, "wwwroot", "biometria"),
                    CoreWebView2HostResourceAccessKind.Allow);
                web.CoreWebView2.PermissionRequested += Web_PermissionRequested;
                web.CoreWebView2.WebMessageReceived += Web_WebMessageReceived;

                string valorModo = modo.ToString().ToLowerInvariant();
                string valorAccion = accion.ToString().ToLowerInvariant();
                web.CoreWebView2.Navigate($"https://{Host}/index.html?modo={valorModo}&accion={valorAccion}");
            }
            catch (Exception ex) when (ex is WebView2RuntimeNotFoundException or InvalidOperationException or IOException)
            {
                MensajeError = "No se pudo iniciar el componente de la cámara (WebView2).";
                DialogResult = DialogResult.Abort;
            }
        }

        private static void Web_PermissionRequested(object? sender, CoreWebView2PermissionRequestedEventArgs e)
        {
            bool origenValido = e.Uri.StartsWith($"https://{Host}/", StringComparison.OrdinalIgnoreCase);
            bool permisoValido = e.PermissionKind is CoreWebView2PermissionKind.Camera or CoreWebView2PermissionKind.Microphone;
            e.State = origenValido && permisoValido ? CoreWebView2PermissionState.Allow : CoreWebView2PermissionState.Deny;
        }

        private void Web_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            using var json = JsonDocument.Parse(e.WebMessageAsJson);
            var raiz = json.RootElement;
            string tipo = raiz.GetProperty("tipo").GetString() ?? string.Empty;
            var resultado = DialogResult.Cancel;

            if (tipo == "capturado")
            {
                Fotos = raiz.GetProperty("fotos").EnumerateArray()
                    .Select(f => f.GetString() ?? string.Empty)
                    .Where(f => f.Length > 0)
                    .ToArray();
                resultado = DialogResult.OK;
            }
            else if (tipo == "error")
            {
                MensajeError = raiz.GetProperty("mensaje").GetString() ?? "Ocurrió un error.";
                resultado = DialogResult.Abort;
            }

            BeginInvoke(new Action(() => DialogResult = resultado));
        }
    }
}