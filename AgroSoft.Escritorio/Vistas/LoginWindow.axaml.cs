using System;
using AgroSoft.Escritorio.Api;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AgroSoft.Escritorio.Vistas;

public partial class LoginWindow : Window
{
    private bool ingresando;

    public LoginWindow()
    {
        InitializeComponent();
        Opened += (_, _) => TxtCorreo.Focus();
    }

    private async void BtnIngresar_Click(object? sender, RoutedEventArgs e)
    {
        if (ingresando) return;

        var correo = TxtCorreo.Text?.Trim() ?? string.Empty;
        var password = TxtPassword.Text ?? string.Empty;
        if (correo.Length == 0 || password.Length == 0)
        {
            MostrarError("Escribe tu correo y tu contraseña.");
            return;
        }

        CambiarEstado(true);
        try
        {
            var resultado = await AuthService.IniciarSesionAsync(correo, password);
            while (resultado.Tipo == TipoResultadoLogin.RequiereCodigo)
            {
                var dialogo = new CodigoDosPasosWindow(resultado.Mensaje);
                var codigo = await dialogo.ShowDialog<string?>(this);
                if (string.IsNullOrWhiteSpace(codigo))
                {
                    MostrarError("Inicio de sesión cancelado.");
                    return;
                }
                resultado = await AuthService.VerificarCodigoAsync(resultado.Correo, codigo);
            }

            if (resultado.Tipo == TipoResultadoLogin.Exito && resultado.Sesion != null)
            {
                App.CambiarVentanaPrincipal(new MainWindow(resultado.Sesion));
                Close();
                return;
            }

            MostrarError(resultado.Mensaje);
            TxtPassword.Text = string.Empty;
            TxtPassword.Focus();
        }
        finally
        {
            CambiarEstado(false);
        }
    }

    private void MostrarError(string mensaje)
    {
        LblError.Text = mensaje;
        LblError.IsVisible = true;
    }

    private void CambiarEstado(bool activo)
    {
        ingresando = activo;
        BtnIngresar.IsEnabled = !activo;
        BtnIngresar.Content = activo ? "INGRESANDO..." : "INICIAR SESIÓN";
        if (activo) LblError.IsVisible = false;
    }
}
