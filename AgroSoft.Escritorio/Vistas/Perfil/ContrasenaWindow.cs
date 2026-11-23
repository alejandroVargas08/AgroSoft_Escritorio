using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace AgroSoft.Escritorio.Vistas.Perfil;

public class ContrasenaWindow : VentanaModal
{
    private static readonly Regex SeisDigitos = new(@"^\d{6}$");

    private readonly string correo;
    private readonly StackPanel pasoCodigo = new() { Spacing = 12, IsVisible = false };
    private readonly TextBox txtCodigo;
    private readonly TextBox txtNueva;
    private readonly TextBox txtConfirmar;
    private readonly Button btnEnviar;
    private readonly Button btnCambiar;
    private bool trabajando;

    public ContrasenaWindow(string correo) : base("Cambiar contraseña")
    {
        this.correo = correo;
        Width = 520;

        Cuerpo.Children.Add(UiDron.T($"Enviaremos un código de 6 dígitos a {correo}. El código vence en 15 minutos.", 13, UiDron.Muted));

        btnEnviar = UiDron.Btn("Enviar código", "primary", Ico.Check, true, () => _ = EnviarAsync());
        btnEnviar.HorizontalAlignment = HorizontalAlignment.Left;
        Cuerpo.Children.Add(btnEnviar);

        txtCodigo = Texto("Código de 6 dígitos");
        txtNueva = Texto("Mínimo 8 caracteres");
        txtNueva.PasswordChar = '•';
        txtConfirmar = Texto("Repite la nueva contraseña");
        txtConfirmar.PasswordChar = '•';

        pasoCodigo.Children.Add(Campo("Código recibido", txtCodigo, true));
        pasoCodigo.Children.Add(Campo("Nueva contraseña", txtNueva, true));
        pasoCodigo.Children.Add(Campo("Confirmar contraseña", txtConfirmar, true));

        btnCambiar = UiDron.Btn("Cambiar contraseña", "primary", Ico.Check, clic: () => _ = CambiarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        pasoCodigo.Children.Add(Botones(btnCambiar, btnCancelar));
        Cuerpo.Children.Add(pasoCodigo);

        var btnCerrar = UiDron.Btn("Cerrar", "ghost", clic: () => Close(false));
        btnCerrar.HorizontalAlignment = HorizontalAlignment.Right;
        Cuerpo.Children.Add(btnCerrar);
    }

    private async Task EnviarAsync()
    {
        if (trabajando) return;
        MostrarError(null);
        trabajando = true;
        btnEnviar.IsEnabled = false;
        TextoBoton(btnEnviar, "Enviando...");

        var r = await PerfilService.EnviarCodigoContrasenaAsync(correo);

        trabajando = false;
        btnEnviar.IsEnabled = true;

        if (!r.Ok)
        {
            TextoBoton(btnEnviar, "Enviar código");
            MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo enviar el código." : r.Mensaje);
            return;
        }

        TextoBoton(btnEnviar, "Reenviar código");
        pasoCodigo.IsVisible = true;
        txtCodigo.Focus();
    }

    private async Task CambiarAsync()
    {
        if (trabajando) return;
        MostrarError(null);

        var codigo = txtCodigo.Text?.Trim() ?? string.Empty;
        var nueva = txtNueva.Text ?? string.Empty;
        var confirmar = txtConfirmar.Text ?? string.Empty;

        if (!SeisDigitos.IsMatch(codigo)) { MostrarError("El código debe tener 6 dígitos."); return; }
        if (nueva.Length < 8) { MostrarError("La nueva contraseña debe tener al menos 8 caracteres."); return; }
        if (nueva != confirmar) { MostrarError("Las contraseñas no coinciden."); return; }

        trabajando = true;
        btnCambiar.IsEnabled = false;
        TextoBoton(btnCambiar, "Guardando...");

        var r = await PerfilService.RestablecerContrasenaAsync(correo, codigo, nueva);

        trabajando = false;
        btnCambiar.IsEnabled = true;
        TextoBoton(btnCambiar, "Cambiar contraseña");

        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo cambiar la contraseña." : r.Mensaje);
    }
}
