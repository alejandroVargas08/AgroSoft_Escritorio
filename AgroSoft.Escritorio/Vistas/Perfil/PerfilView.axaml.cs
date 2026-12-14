using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Plataforma;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Biometria;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Perfil;

public partial class PerfilView : UserControl
{
    public PerfilView() : this(null)
    {
    }

    public PerfilView(Sesion? sesion)
    {
        InitializeComponent();
        var nombre = sesion?.NombreCompleto ?? string.Empty;
        LblNombre.Text = nombre;
        LblCorreo.Text = sesion?.Correo ?? string.Empty;
        LblRol.Text = sesion?.EsAdministrador == true ? "Administrador" : "Usuario";
        LblInicial.Text = Iniciales(nombre);
        PintarAvatar(sesion?.Rol ?? RolUsuario.Usuario);
        if (sesion != null) _ = CargarFotoAsync(sesion.Id);
        _ = CargarAsync();
        _ = CargarPerfilAsync();
    }

    private async Task CargarAsync()
    {
        var tiene = await RostroService.TieneRostroAsync();
        LblRostroEstado.Text = tiene switch
        {
            true => "Tu rostro ya está registrado. Puedes actualizarlo cuando quieras.",
            false => "Aún no has registrado tu rostro.",
            null => "No se pudo consultar si tienes rostro registrado.",
        };
        BtnRostro.Content = tiene == true ? "Actualizar rostro" : "Registrar rostro";
        BtnEliminarRostro.IsVisible = tiene == true;

        var estado = await RostroService.EstadoAsync();
        TarjetaReferencias.IsVisible = estado.Ok && estado.Dato != null;
        if (estado.Dato is { } e)
        {
            LblEstadoModelo.Text = $"{e.Usuarios} usuarios con rostro · {e.FotosReferencia} fotos de referencia · " +
                                   (e.Listo ? "Listo para reconocer" : "Aún no está listo");
        }
    }

    private Window? Ventana => TopLevel.GetTopLevel(this) as Window;

    // ── Foto de perfil ───────────────────────────────────────────────────

    private bool tieneFoto;

    private static string Iniciales(string nombre)
    {
        var partes = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 0) return "U";
        return (partes[0][..1] + (partes.Length > 1 ? partes[^1][..1] : string.Empty)).ToUpperInvariant();
    }

    // Mismo color de rol que la web: admin violeta, instructor azul cielo, aprendiz verde
    private void PintarAvatar(RolUsuario rol)
    {
        var (fondo, borde, tinta) = rol switch
        {
            RolUsuario.Administrador => ("#F5F3FF", "#DDD6FE", "#6D28D9"),
            RolUsuario.Instructor => ("#F0F9FF", "#BAE6FD", "#0369A1"),
            _ => ("#ECFDF5", "#A7F3D0", "#047857"),
        };
        AvatarBorde.Background = UiDron.C(fondo);
        AvatarBorde.BorderBrush = UiDron.C(Tema.Oscuro ? "#40FFFFFF" : borde);
        LblInicial.Foreground = UiDron.Tc(tinta);
    }

    private async Task CargarFotoAsync(int usuarioId)
    {
        MostrarFoto(await PerfilService.DescargarMiFotoAsync(usuarioId));
    }

    private void MostrarFoto(byte[]? foto)
    {
        tieneFoto = false;
        ImgAvatar.IsVisible = false;
        LblInicial.IsVisible = true;
        if (foto != null)
        {
            try
            {
                ImgAvatar.Source = new Bitmap(new MemoryStream(foto));
                ImgAvatar.IsVisible = true;
                LblInicial.IsVisible = false;
                tieneFoto = true;
            }
            catch (Exception)
            {
            }
        }
        PintarBotonesFoto();
    }

    private void PintarBotonesFoto()
    {
        BotonesFoto.Children.Clear();
        BotonesFoto.Children.Add(UiDron.Btn(tieneFoto ? "Cambiar foto" : "Subir foto", "outline", "Camera", true, () => _ = ElegirFotoAsync()));
        if (tieneFoto) BotonesFoto.Children.Add(UiDron.Btn("Quitar", "rojo", "Trash", true, () => _ = QuitarFotoAsync()));
    }

    private void EstadoFoto(string? texto, bool error = false)
    {
        LblFotoEstado.IsVisible = texto != null;
        LblFotoEstado.Text = texto ?? string.Empty;
        LblFotoEstado.Foreground = UiDron.Tc(error ? "#DC2626" : "#047857");
    }

    private async Task ElegirFotoAsync()
    {
        if (Ventana is not { } ventana) return;
        var archivos = await ventana.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Elige tu foto de perfil",
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("Imágenes") { Patterns = new[] { "*.jpg", "*.jpeg", "*.png", "*.webp" } } },
        });
        var ruta = archivos.FirstOrDefault()?.TryGetLocalPath();
        if (ruta == null) return;
        if (new FileInfo(ruta).Length > 5 * 1024 * 1024)
        {
            EstadoFoto("La foto pesa más de 5 MB.", true);
            return;
        }
        EstadoFoto("Subiendo foto...");
        var r = await PerfilService.SubirFotoAsync(ruta);
        if (!r.Ok)
        {
            EstadoFoto(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo subir la foto." : r.Mensaje, true);
            return;
        }
        MostrarFoto(await File.ReadAllBytesAsync(ruta));
        EstadoFoto("Foto de perfil actualizada.");
    }

    private async Task QuitarFotoAsync()
    {
        var r = await PerfilService.QuitarFotoAsync();
        if (!r.Ok)
        {
            EstadoFoto(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo quitar la foto." : r.Mensaje, true);
            return;
        }
        MostrarFoto(null);
        EstadoFoto("Foto de perfil eliminada.");
    }

    private async void RegistrarRostro_Click(object? sender, RoutedEventArgs e)
    {
        if (Ventana is not { } ventana) return;
        BtnRostro.IsEnabled = false;
        PanelMensajeRostro.IsVisible = false;

        var captura = await CapturaRostro.CapturarAsync(ventana, "registro");
        if (captura.Tipo == TipoResultadoBiometria.Capturado && captura.Fotos.Length > 0)
        {
            Mensaje(PanelMensajeRostro, LblMensajeRostro, "Guardando tu rostro, esto puede tardar un momento...", null);
            var r = await RostroService.GuardarRostroAsync(captura.Fotos);
            Mensaje(PanelMensajeRostro, LblMensajeRostro,
                r.Ok ? "¡Listo! Tu rostro quedó registrado. Ya puedes iniciar sesión con tu rostro." : r.Mensaje, r.Ok);
            await CargarAsync();
        }
        else if (captura.Tipo == TipoResultadoBiometria.Error)
        {
            Mensaje(PanelMensajeRostro, LblMensajeRostro, captura.Mensaje, false);
        }
        BtnRostro.IsEnabled = true;
    }

    private async void EliminarRostro_Click(object? sender, RoutedEventArgs e)
    {
        if (BtnEliminarRostro.Tag as string != "confirmar")
        {
            BtnEliminarRostro.Tag = "confirmar";
            BtnEliminarRostro.Content = "Confirmar eliminación";
            return;
        }

        BtnEliminarRostro.IsEnabled = false;
        var r = await PerfilService.EliminarRostroAsync();
        BtnEliminarRostro.IsEnabled = true;
        BtnEliminarRostro.Tag = null;
        BtnEliminarRostro.Content = "Eliminar mi rostro";

        Mensaje(PanelMensajeRostro, LblMensajeRostro,
            r.Ok ? "Tu rostro fue eliminado. Ya no podrás iniciar sesión con reconocimiento facial hasta registrarlo de nuevo." : r.Mensaje, r.Ok);
        await CargarAsync();
    }

    private async void AgregarReferencia_Click(object? sender, RoutedEventArgs e)
    {
        if (Ventana is not { } ventana) return;
        BtnReferencia.IsEnabled = false;
        PanelMensajeReferencia.IsVisible = false;

        var captura = await CapturaRostro.CapturarAsync(ventana, "referencia");
        if (captura.Tipo == TipoResultadoBiometria.Capturado && captura.Fotos.Length > 0)
        {
            Mensaje(PanelMensajeReferencia, LblMensajeReferencia, "Guardando la cara de referencia...", null);
            var r = await RostroService.AgregarReferenciaAsync(captura.Fotos);
            Mensaje(PanelMensajeReferencia, LblMensajeReferencia, r.Ok ? "Cara de referencia agregada." : r.Mensaje, r.Ok);
            await CargarAsync();
        }
        else if (captura.Tipo == TipoResultadoBiometria.Error)
        {
            Mensaje(PanelMensajeReferencia, LblMensajeReferencia, captura.Mensaje, false);
        }
        BtnReferencia.IsEnabled = true;
    }

    private static void Mensaje(Border panel, TextBlock texto, string mensaje, bool? exito)
    {
        var (fondo, borde, color) = exito switch
        {
            true => ("#ECFDF5", "#A7F3D0", "#047857"),
            false => ("#FEF2F2", "#FECACA", "#B91C1C"),
            null => ("#E8F0E6", "#262D7A3E", "#5A6C5A"),
        };
        panel.Background = new SolidColorBrush(Color.Parse(fondo));
        panel.BorderBrush = new SolidColorBrush(Color.Parse(borde));
        texto.Foreground = new SolidColorBrush(Color.Parse(color));
        texto.Text = mensaje;
        panel.IsVisible = true;
    }
}
