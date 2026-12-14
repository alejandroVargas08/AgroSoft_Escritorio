using System.Collections.Generic;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Login;

public class RegistroWindow : VentanaModal
{
    private readonly TextBox txtNombre = Texto("Nombre");
    private readonly TextBox txtApellido = Texto("Apellido");
    private readonly TextBox txtCorreo = Texto("correo@ejemplo.com");
    private readonly TextBox txtIdentificacion = Texto("Número de identificación");
    private readonly TextBox txtTelefono = Texto("Teléfono (opcional)");
    private readonly TextBox txtPassword = Texto("Mínimo 8 caracteres");
    private readonly TextBox txtConfirmar = Texto("Repite la contraseña");
    private readonly TextBox txtCargo = Texto("Cargo (opcional)");
    private readonly TextBox txtMotivo = Texto("¿Por qué solicitas acceso? (opcional)", multilinea: true);
    private readonly ComboBox cmbRol;
    private readonly Button btnEnviar;
    private bool enviando;

    public RegistroWindow() : base("Crear cuenta")
    {
        txtPassword.PasswordChar = '•';
        txtConfirmar.PasswordChar = '•';

        cmbRol = Opciones(new List<(string, object?)>
        {
            ("Aprendiz", "Aprendiz"),
            ("Instructor", "Instructor"),
        });

        Cuerpo.Children.Add(DosColumnas(Campo("Nombre", txtNombre, true), Campo("Apellido", txtApellido, true)));
        Cuerpo.Children.Add(Campo("Correo", txtCorreo, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Identificación", txtIdentificacion, true), Campo("Teléfono", txtTelefono)));
        Cuerpo.Children.Add(DosColumnas(Campo("Contraseña", txtPassword, true), Campo("Confirmar contraseña", txtConfirmar, true)));
        Cuerpo.Children.Add(DosColumnas(Campo("Rol solicitado", cmbRol, true), Campo("Cargo", txtCargo)));
        Cuerpo.Children.Add(Campo("Motivo", txtMotivo));
        Cuerpo.Children.Add(UiDron.T("Un administrador revisará tu solicitud antes de que puedas iniciar sesión.", 12, UiDron.Muted));

        btnEnviar = UiDron.Btn("Enviar solicitud", "primary", Ico.Check, clic: () => _ = EnviarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnEnviar, btnCancelar));
    }

    private async Task EnviarAsync()
    {
        if (enviando) return;
        MostrarError(null);

        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var apellido = txtApellido.Text?.Trim() ?? string.Empty;
        var correo = txtCorreo.Text?.Trim() ?? string.Empty;
        var identificacion = txtIdentificacion.Text?.Trim() ?? string.Empty;
        var telefono = txtTelefono.Text?.Trim();
        var password = txtPassword.Text ?? string.Empty;
        var cargo = txtCargo.Text?.Trim();
        var motivo = txtMotivo.Text?.Trim();
        var rolSolicitado = Valor(cmbRol) as string ?? "Aprendiz";

        if (nombre.Length == 0) { MostrarError("El nombre es obligatorio."); return; }
        if (apellido.Length == 0) { MostrarError("El apellido es obligatorio."); return; }
        if (!System.Net.Mail.MailAddress.TryCreate(correo, out _)) { MostrarError("Escribe un correo válido."); return; }
        if (identificacion.Length == 0) { MostrarError("La identificación es obligatoria."); return; }
        if (password.Length < 8) { MostrarError("La contraseña debe tener al menos 8 caracteres."); return; }
        if (password != txtConfirmar.Text) { MostrarError("Las contraseñas no coinciden."); return; }

        enviando = true;
        btnEnviar.IsEnabled = false;
        TextoBoton(btnEnviar, "Enviando...");

        var r = await AuthService.RegistrarAsync(new
        {
            nombre,
            apellido,
            correo,
            identificacion,
            telefono = string.IsNullOrEmpty(telefono) ? null : telefono,
            password,
            rolSolicitado,
            cargo = string.IsNullOrEmpty(cargo) ? null : cargo,
            motivo = string.IsNullOrEmpty(motivo) ? null : motivo,
        });

        enviando = false;
        btnEnviar.IsEnabled = true;
        TextoBoton(btnEnviar, "Enviar solicitud");

        if (!r.Ok)
        {
            MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo enviar la solicitud." : r.Mensaje);
            return;
        }

        MostrarExito(correo);
    }

    private void MostrarExito(string correo)
    {
        Cuerpo.Children.Clear();
        Cuerpo.Children.Add(UiDron.T("Solicitud enviada", 16, "#047857", FontWeight.SemiBold));
        Cuerpo.Children.Add(UiDron.T(
            $"Registramos tu solicitud con {correo}. Cuando un administrador la apruebe podrás iniciar sesión.", 14, UiDron.Muted));

        var listo = UiDron.Btn("Listo", "primary", Ico.Check, clic: () => Close(true));
        listo.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
        Cuerpo.Children.Add(listo);
    }
}
