using System.Globalization;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace AgroSoft.Escritorio.Vistas.ConfigSistema;

public class ConfigGlobalWindow : VentanaModal
{
    private readonly ConfigGlobalIot? config;
    private readonly TextBox txtNombre;
    private readonly TextBox txtAgente;
    private readonly TextBox txtPuerto;
    private readonly TextBox txtProtocolo;
    private readonly TextBox txtUsuario;
    private readonly TextBox txtClave;
    private readonly TextBox txtPrefijo;
    private readonly CheckBox? chkAuto;
    private readonly Button btnGuardar;
    private Button? btnEliminar;
    private bool confirmando;
    private bool trabajando;

    public ConfigGlobalWindow(ConfigGlobalIot? config) : base(config == null ? "Nueva conexión al broker" : "Editar conexión al broker")
    {
        this.config = config;
        Width = 560;

        txtNombre = Texto("Ej: Broker principal", config?.Nombre);
        txtAgente = Texto("Ej: broker.agrosoft.com", config?.Agente);
        txtPuerto = Texto("1883", config?.Puerto.ToString(CultureInfo.InvariantCulture));
        txtProtocolo = Texto("mqtt", config?.Protocolo ?? "mqtt");
        txtUsuario = Texto("Usuario del broker", config?.NombreUsuario);
        txtClave = Texto(config == null ? "Contraseña (mínimo 4 caracteres)" : "Déjala vacía para conservar la actual");
        txtClave.PasswordChar = '•';
        txtPrefijo = Texto("Ej: agrosoft", config?.PrefijoTema);

        Cuerpo.Children.Add(Campo("Nombre", txtNombre, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Agente (host del broker)", txtAgente, true), Campo("Puerto", txtPuerto, true)));
        Cuerpo.Children.Add(DosColumnas(Campo("Protocolo", txtProtocolo, true), Campo("Prefijo de tema", txtPrefijo, true)));
        Cuerpo.Children.Add(DosColumnas(Campo("Usuario", txtUsuario, true), Campo("Contraseña", txtClave, config == null)));

        if (config == null)
        {
            chkAuto = new CheckBox { Content = "Descubrir sensores automáticamente" };
            Cuerpo.Children.Add(chkAuto);
        }
        else
        {
            Cuerpo.Children.Add(UiDron.T(
                $"Auto-descubrimiento: {(config.AutoDiscover ? "activado" : "desactivado")}. Se define al crear la conexión y no se puede cambiar después.",
                12, UiDron.Muted));
        }

        btnGuardar = UiDron.Btn(config == null ? "Crear conexión" : "Guardar cambios", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));

        if (config != null)
        {
            btnEliminar = UiDron.Btn("Eliminar conexión", "rojo", Ico.Basura, true, () => _ = EliminarAsync());
            btnEliminar.HorizontalAlignment = HorizontalAlignment.Left;
            btnEliminar.Margin = new Thickness(0, 4, 0, 0);
            Cuerpo.Children.Add(btnEliminar);
        }
    }

    private async Task GuardarAsync()
    {
        if (trabajando) return;
        MostrarError(null);

        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var agente = txtAgente.Text?.Trim() ?? string.Empty;
        var protocolo = txtProtocolo.Text?.Trim() ?? string.Empty;
        var usuario = txtUsuario.Text?.Trim() ?? string.Empty;
        var clave = txtClave.Text ?? string.Empty;
        var prefijo = txtPrefijo.Text?.Trim() ?? string.Empty;

        if (nombre.Length < 2) { MostrarError("El nombre debe tener al menos 2 caracteres."); return; }
        if (agente.Length == 0) { MostrarError("El agente (host del broker) es obligatorio."); return; }
        if (!int.TryParse(txtPuerto.Text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var puerto) || puerto < 1 || puerto > 65535)
        {
            MostrarError("El puerto debe ser un número entre 1 y 65535.");
            return;
        }
        if (protocolo.Length == 0) { MostrarError("El protocolo es obligatorio."); return; }
        if (usuario.Length < 3) { MostrarError("El usuario debe tener al menos 3 caracteres."); return; }
        if (prefijo.Length == 0) { MostrarError("El prefijo de tema es obligatorio."); return; }
        if (config == null && clave.Length < 4) { MostrarError("La contraseña debe tener al menos 4 caracteres."); return; }
        if (config != null && clave.Length > 0 && clave.Length < 4) { MostrarError("La contraseña debe tener al menos 4 caracteres."); return; }

        trabajando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");

        RespuestaApi<ConfigGlobalIot> r;
        if (config == null)
        {
            r = await ConfigSistemaService.CrearAsync(new
            {
                nombre,
                agente,
                puerto,
                protocolo,
                nombreUsuario = usuario,
                contrasena = clave,
                prefijoTema = prefijo,
                autoDiscover = chkAuto?.IsChecked == true,
            });
        }
        else
        {
            r = await ConfigSistemaService.ActualizarAsync(config.Id, new
            {
                nombre,
                agente,
                puerto,
                protocolo,
                nombreUsuario = usuario,
                contrasena = clave.Length == 0 ? null : clave,
                prefijoTema = prefijo,
            });
        }

        trabajando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, config == null ? "Crear conexión" : "Guardar cambios");

        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo guardar la conexión." : r.Mensaje);
    }

    private async Task EliminarAsync()
    {
        if (trabajando || btnEliminar == null || config == null) return;
        if (!confirmando)
        {
            confirmando = true;
            TextoBoton(btnEliminar, "Confirmar eliminación");
            return;
        }

        MostrarError(null);
        trabajando = true;
        btnEliminar.IsEnabled = false;
        var r = await ConfigSistemaService.EliminarAsync(config.Id);
        trabajando = false;
        btnEliminar.IsEnabled = true;

        if (r.Ok)
        {
            Close(true);
            return;
        }

        confirmando = false;
        TextoBoton(btnEliminar, "Eliminar conexión");
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar la conexión." : r.Mensaje);
    }
}
