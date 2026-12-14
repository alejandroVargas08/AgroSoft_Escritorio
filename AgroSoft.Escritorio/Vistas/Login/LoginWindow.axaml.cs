using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Biometria;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Lucide.Avalonia;
using AgroSoft.Escritorio.Vistas.Perfil;
using AgroSoft.Escritorio.Vistas.Principal;

namespace AgroSoft.Escritorio.Vistas.Login;

public partial class LoginWindow : Window
{
    private static IBrush Primario => AgroSoft.Escritorio.Vistas.Drones.UiDron.Tc("#2D7A3E");
    private static IBrush Muted => AgroSoft.Escritorio.Vistas.Drones.UiDron.Tc("#5A6C5A");
    private static IBrush Borde => AgroSoft.Escritorio.Vistas.Drones.UiDron.C("#262D7A3E");
    private static IBrush RojoTexto => AgroSoft.Escritorio.Vistas.Drones.UiDron.Tc("#DC2626");

    private bool ocupado;
    private string metodo = "rostro";
    private CancellationTokenSource? captura;
    private Sesion? sesionLista;
    private readonly RegistroView registro = new();

    public LoginWindow()
    {
        InitializeComponent();
        CargarLogos();
        PrepararRegistro();
        Opened += (_, _) => TxtCorreo.Focus();
        Closed += (_, _) => captura?.Cancel();
    }

    private void CargarLogos()
    {
        var agrosoft = Cargar("logo-agrosoft-menu.png");
        if (agrosoft != null) ImgLogo.Source = agrosoft;

        var sena = Cargar("logo-sena.png");
        if (sena != null) LogoSena.OpacityMask = new ImageBrush { Source = sena, Stretch = Stretch.Uniform };
        else LogoSena.IsVisible = false;
    }

    private static Bitmap? Cargar(string archivo)
    {
        try
        {
            return new Bitmap(AssetLoader.Open(new Uri(App.Recurso($"Assets/{archivo}"))));
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void VerPassword_Click(object? sender, RoutedEventArgs e)
    {
        TxtPassword.RevealPassword = !TxtPassword.RevealPassword;
        IcoOjo.Kind = TxtPassword.RevealPassword ? LucideIconKind.EyeOff : LucideIconKind.Eye;
        IcoOjo.Opacity = TxtPassword.RevealPassword ? 1 : 0.5;
    }

    private async void BtnIngresar_Click(object? sender, RoutedEventArgs e)
    {
        if (ocupado) return;

        var correo = TxtCorreo.Text?.Trim() ?? string.Empty;
        var password = TxtPassword.Text ?? string.Empty;
        if (correo.Length == 0 || password.Length == 0)
        {
            MostrarError("Escribe tu correo y tu contraseña.");
            return;
        }

        Ocupado(true);
        try
        {
            var resultado = await ResolverDosPasosAsync(await AuthService.IniciarSesionAsync(correo, password));
            if (resultado.Tipo == TipoResultadoLogin.Exito && resultado.Sesion != null)
            {
                Entrar(resultado.Sesion);
                return;
            }
            MostrarError(resultado.Mensaje);
            TxtPassword.Text = string.Empty;
            TxtPassword.Focus();
        }
        finally
        {
            Ocupado(false);
        }
    }

    private async Task<ResultadoLogin> ResolverDosPasosAsync(ResultadoLogin resultado)
    {
        while (resultado.Tipo == TipoResultadoLogin.RequiereCodigo)
        {
            var codigo = await new CodigoDosPasosWindow(resultado.Mensaje).ShowDialog<string?>(this);
            if (string.IsNullOrWhiteSpace(codigo))
            {
                return new ResultadoLogin { Tipo = TipoResultadoLogin.Error, Mensaje = "Inicio de sesión cancelado." };
            }
            resultado = await AuthService.VerificarCodigoAsync(resultado.Correo, codigo);
        }
        return resultado;
    }

    private void Ocupado(bool activo)
    {
        ocupado = activo;
        BtnIngresar.IsEnabled = !activo;
        BtnIngresar.Content = activo ? "Iniciando..." : "Iniciar Sesión";
        if (activo) PanelError.IsVisible = false;
    }

    private void MostrarError(string mensaje) => Aviso(mensaje, true);

    private void MostrarInfo(string mensaje) => Aviso(mensaje, false);

    private void Aviso(string mensaje, bool error)
    {
        PanelError.Background = AgroSoft.Escritorio.Vistas.Drones.UiDron.C(error ? "#FEF2F2" : "#ECFDF5");
        PanelError.BorderBrush = AgroSoft.Escritorio.Vistas.Drones.UiDron.C(error ? "#FECACA" : "#A7F3D0");
        LblError.Foreground = AgroSoft.Escritorio.Vistas.Drones.UiDron.Tc(error ? "#B91C1C" : "#166534");
        IcoAviso.Kind = error ? LucideIconKind.CircleExclamationPoint : LucideIconKind.CircleCheck;
        IcoAviso.Foreground = AgroSoft.Escritorio.Vistas.Drones.UiDron.Tc(error ? "#EF4444" : "#16A34A");
        LblError.Text = mensaje;
        PanelError.IsVisible = true;
    }

    private async void Olvido_Click(object? sender, RoutedEventArgs e)
    {
        var correo = TxtCorreo.Text?.Trim() ?? string.Empty;
        if (correo.Length == 0 || !correo.Contains('@'))
        {
            MostrarError("Escribe tu correo electrónico para recuperar tu contraseña.");
            TxtCorreo.Focus();
            return;
        }

        PanelError.IsVisible = false;
        var cambiada = await new ContrasenaWindow(correo).ShowDialog<bool>(this);
        if (cambiada)
        {
            MostrarInfo("Contraseña actualizada. Ya puedes iniciar sesión.");
            TxtPassword.Text = string.Empty;
            TxtPassword.Focus();
        }
    }

    private void PrepararRegistro()
    {
        if (PanelFormulario.Parent is not Panel contenedor) return;
        contenedor.Children.Add(registro);
        registro.VolverAlLogin += CerrarRegistro;
        registro.Terminado += (correo, aprobada) =>
        {
            CerrarRegistro();
            TxtCorreo.Text = correo;
            MostrarInfo(aprobada
                ? "Cuenta creada. Ya puedes iniciar sesión."
                : "Solicitud enviada. Podrás ingresar cuando un administrador la apruebe.");
            TxtPassword.Focus();
        };
    }

    private void CerrarRegistro()
    {
        registro.IsVisible = false;
        PanelFormulario.IsVisible = true;
        TxtCorreo.Focus();
    }

    private void Registro_Click(object? sender, RoutedEventArgs e)
    {
        PanelError.IsVisible = false;
        registro.Reiniciar();
        PanelFormulario.IsVisible = false;
        registro.IsVisible = true;
    }

    private void Metodo_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag }) return;
        if (string.IsNullOrWhiteSpace(TxtCorreo.Text))
        {
            MostrarError("Escribe tu correo electrónico para iniciar sesión con reconocimiento.");
            TxtCorreo.Focus();
            return;
        }
        PanelError.IsVisible = false;
        AbrirReconocimiento(tag);
    }

    private void AbrirReconocimiento(string nuevo)
    {
        captura?.Cancel();
        metodo = nuevo;
        sesionLista = null;
        PanelFormulario.IsVisible = false;
        PanelReconocimiento.IsVisible = true;

        (LblRecTitulo.Text, LblRecSubtitulo.Text) = metodo switch
        {
            "postura" => ("Inicia sesión con tu postura", "Ubica tu cuerpo completo frente a la cámara."),
            "voz" => ("Inicia sesión con tu voz", "Usa tu frase de acceso para verificar tu identidad."),
            _ => ("Inicia sesión con tu rostro", "Mira de frente a la cámara para verificar tu identidad."),
        };

        foreach (var hijo in PanelCambio.Children)
        {
            if (hijo is Button boton) boton.Classes.Set("actual", Equals(boton.Tag, metodo));
        }
        EstadoInicial();
    }

    private void EstadoInicial()
    {
        Tarjeta(false);
        Icono(metodo switch { "postura" => LucideIconKind.PersonStanding, "voz" => LucideIconKind.Mic, _ => LucideIconKind.ScanFace }, Primario, "#EBF3ED");
        LblRecEstado.Text = metodo == "voz" ? "Permite el acceso al micrófono" : "Permite el acceso a la cámara";
        Detalle($"Cuenta: {TxtCorreo.Text?.Trim()}", false);
        BarraRec.IsVisible = false;
        BtnRecCancelar.IsVisible = false;
        BtnRecAccion.IsVisible = true;
        BtnRecAccion.IsEnabled = true;
        BtnRecAccion.Content = "Permitir acceso";
    }

    private async void RecAccion_Click(object? sender, RoutedEventArgs e)
    {
        if (sesionLista != null)
        {
            Entrar(sesionLista);
            return;
        }
        await CapturarAsync();
    }

    private static readonly Dictionary<string, string> VariableModelo = new()
    {
        ["rostro"] = "TM_MODELO_ROSTRO",
        ["voz"] = "TM_MODELO_VOZ",
        ["postura"] = "TM_MODELO_POSTURA",
    };

    // Orden para elegir el modelo de Teachable Machine:
    //   1) el enlace del .env (TM_MODELO_*) → modelo en la nube, se actualiza con "Actualizar modelo en la nube"
    //   2) wwwroot/biometria/modelos/<metodo>/todos/    → copia local del modelo del grupo (sin internet)
    //   3) wwwroot/biometria/modelos/<metodo>/<correo>/ → modelo propio de un integrante
    private static string? ModeloLocal(string metodo, string correo)
    {
        static bool Existe(string metodo, string nombre)
        {
            var carpeta = Path.Combine(AppContext.BaseDirectory, "wwwroot", "biometria", "modelos", metodo, nombre);
            return File.Exists(Path.Combine(carpeta, "model.json")) && File.Exists(Path.Combine(carpeta, "metadata.json"));
        }

        if (Existe(metodo, "todos")) return $"/modelos/{metodo}/todos/";
        var nombre = correo.ToLowerInvariant();
        return nombre.Length > 0 && Existe(metodo, nombre) ? $"/modelos/{metodo}/{Uri.EscapeDataString(nombre)}/" : null;
    }

    private static bool EsNadie(string clase) =>
        clase.Equals("Nadie", StringComparison.OrdinalIgnoreCase) || clase.Equals("Desconocido", StringComparison.OrdinalIgnoreCase)
        || clase.Equals("otra_voz", StringComparison.OrdinalIgnoreCase) || clase.Equals("otra_postura", StringComparison.OrdinalIgnoreCase);

    private async Task CapturarAsync()
    {
        var correo = TxtCorreo.Text?.Trim() ?? string.Empty;
        var enlace = Preferencias.Valor(VariableModelo[metodo]);
        var modelo = string.IsNullOrWhiteSpace(enlace) ? ModeloLocal(metodo, correo) : enlace;
        if (string.IsNullOrWhiteSpace(modelo))
        {
            Fallo($"Falta el modelo de Teachable Machine para este método. Ponlo en {VariableModelo[metodo]} del archivo .env.");
            return;
        }

        captura = new CancellationTokenSource();
        Tarjeta(false);
        Icono(metodo switch { "postura" => LucideIconKind.PersonStanding, "voz" => LucideIconKind.Mic, _ => LucideIconKind.ScanFace }, Primario, "#EBF3ED");
        LblRecEstado.Text = metodo == "voz" ? "Completa la grabación en la ventana del micrófono" : "Completa la captura en la ventana de la cámara";
        Detalle(metodo switch
        {
            "voz" => "Presiona Comenzar y di tu frase de acceso.",
            "postura" => "Aléjate hasta que se vea tu cuerpo, presiona Comenzar y haz tu pose.",
            _ => "Mira de frente a la cámara y presiona Comenzar.",
        }, false);
        BarraRec.IsVisible = true;
        BtnRecAccion.IsVisible = false;
        BtnRecCancelar.IsVisible = true;

        CamaraWindow? camara = null;
        var token = captura;
        var resultado = await ServidorBiometria.CapturarAsync(metodo, "tm", url =>
        {
            camara = new CamaraWindow(url);
            camara.Closed += (_, _) => token.Cancel();
            camara.Show(this);
            return true;
        }, captura.Token, modelo);
        camara?.Close();
        captura = null;
        Activate();

        if (!PanelReconocimiento.IsVisible) return;
        if (resultado.Tipo == TipoResultadoBiometria.Cancelado)
        {
            EstadoInicial();
            return;
        }
        if (resultado.Tipo != TipoResultadoBiometria.Reconocido)
        {
            Fallo(resultado.Mensaje.Length > 0 ? resultado.Mensaje : "No se pudo completar el reconocimiento.");
            return;
        }

        var porcentaje = Math.Round(resultado.Confianza * 100);
        if (!string.Equals(resultado.Clase.Trim(), correo, StringComparison.OrdinalIgnoreCase))
        {
            Fallo(EsNadie(resultado.Clase.Trim())
                ? $"El modelo no reconoció a ningún integrante (Nadie, {porcentaje} %). {ConsejoMetodo()}"
                : $"Lo que vio la cámara no coincide con este correo ({porcentaje} %). Intenta de nuevo o usa tu contraseña.");
            return;
        }

        LblRecEstado.Text = "Verificando…";
        Detalle($"Reconocido con {porcentaje} % de seguridad.", false);
        BtnRecCancelar.IsVisible = false;

        var login = await ResolverDosPasosAsync(await AuthService.IniciarSesionBiometricoAsync(correo, metodo, resultado.Confianza));
        BarraRec.IsVisible = false;
        if (login.Tipo == TipoResultadoLogin.Exito && login.Sesion != null)
        {
            sesionLista = login.Sesion;
            Icono(LucideIconKind.CircleCheck, Primario, "#ECFDF5");
            LblRecEstado.Text = $"¡Bienvenido, {login.Sesion.NombreCompleto}!";
            Detalle(string.Empty, false);
            BtnRecAccion.Content = "Continuar";
            BtnRecAccion.IsVisible = true;
            return;
        }
        Fallo($"{login.Mensaje} (reconocido con {porcentaje} %)");
    }

    private string ConsejoMetodo() => metodo switch
    {
        "voz" => "Di tu frase clara y cerca del micrófono.",
        "postura" => "Haz tu pose completa frente a la cámara.",
        _ => "Revisa la luz y mira de frente.",
    };

    private void Fallo(string mensaje)
    {
        Tarjeta(true);
        Icono(LucideIconKind.CircleExclamationPoint, RojoTexto, "Transparent");
        LblRecEstado.Text = "No pudimos reconocerte";
        Detalle(mensaje, true);
        BarraRec.IsVisible = false;
        BtnRecCancelar.IsVisible = false;
        BtnRecAccion.IsVisible = true;
        BtnRecAccion.Content = "Reintentar";
    }

    private void Tarjeta(bool error)
    {
        TarjetaRec.Background = AgroSoft.Escritorio.Vistas.Drones.UiDron.C(error ? "#FEF8F8" : "#FFFFFF");
        TarjetaRec.BorderBrush = error ? AgroSoft.Escritorio.Vistas.Drones.UiDron.C("#FECACA") : Borde;
    }

    private void Icono(LucideIconKind kind, IBrush color, string fondo)
    {
        IcoRec.Kind = kind;
        IcoRec.Foreground = color;
        CajaIcono.Background = AgroSoft.Escritorio.Vistas.Drones.UiDron.C(fondo);
    }

    private void Detalle(string texto, bool error)
    {
        LblRecDetalle.Text = texto;
        LblRecDetalle.Foreground = error ? RojoTexto : Muted;
        LblRecDetalle.IsVisible = texto.Length > 0;
    }

    private void RecCancelar_Click(object? sender, RoutedEventArgs e) => captura?.Cancel();

    private void Cambio_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag }) return;
        if (tag == "password") Volver();
        else AbrirReconocimiento(tag);
    }

    private void Volver_Click(object? sender, RoutedEventArgs e) => Volver();

    private void Volver()
    {
        captura?.Cancel();
        sesionLista = null;
        PanelReconocimiento.IsVisible = false;
        PanelFormulario.IsVisible = true;
        TxtPassword.Focus();
    }

    private void Entrar(Sesion sesion)
    {
        App.CambiarVentanaPrincipal(new MainWindow(sesion));
        Close();
    }
}
