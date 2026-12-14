using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Perfil;

public partial class PerfilView
{
    private static readonly Regex SoloTelefono = new(@"^[0-9+\-\s]*$");

    private PerfilUsuario? perfil;
    private TextBox? txtNombre;
    private TextBox? txtApellido;
    private TextBox? txtTelefono;
    private TextBox? txtUbicacion;
    private Button? btnGuardarDatos;
    private ToggleSwitch? interruptorDosPasos;
    private bool revirtiendo;
    private readonly TextBlock lblMensajeDatos = UiDron.T(string.Empty, 13, UiDron.Muted);
    private readonly TextBlock lblMensajeSeguridad = UiDron.T(string.Empty, 13, UiDron.Muted);

    private async Task CargarPerfilAsync()
    {
        ZonaDatos.Children.Clear();
        ZonaSeguridad.Children.Clear();
        ZonaDatos.Children.Add(UiDron.T("Cargando tus datos...", 14, UiDron.Muted));

        var r = await PerfilService.MiPerfilAsync();
        ZonaDatos.Children.Clear();

        if (!r.Ok || r.Dato == null)
        {
            var error = UiDron.T(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar tus datos." : r.Mensaje, 14, "#DC2626");
            error.Margin = new Thickness(0, 0, 0, 12);
            ZonaDatos.Children.Add(error);
            ZonaDatos.Children.Add(UiDron.Btn("Reintentar", "outline", clic: () => _ = CargarPerfilAsync()));
            return;
        }

        perfil = r.Dato;
        AplicarEncabezado(perfil);
        PintarDatos();
        _ = CargarResumenAsync();

        var seguridad = TarjetaSeguridad(perfil);
        seguridad.Margin = new Thickness(0, 24, 0, 0);
        ZonaSeguridad.Children.Add(seguridad);
    }

    private void AplicarEncabezado(PerfilUsuario p)
    {
        LblNombre.Text = p.NombreCompleto;
        LblCorreo.Text = p.Correo;
        if (!string.IsNullOrWhiteSpace(p.Rol)) LblRol.Text = p.Rol;
        LblInicial.Text = Iniciales(p.NombreCompleto);
    }

    private static Control Dato(string etiqueta, string valor)
    {
        var panel = new StackPanel { Spacing = 0 };
        var v = UiDron.T(string.IsNullOrWhiteSpace(valor) ? "—" : valor, 14, UiDron.Texto, FontWeight.SemiBold);
        v.TextTrimming = TextTrimming.CharacterEllipsis;
        panel.Children.Add(v);
        panel.Children.Add(UiDron.T(etiqueta, 11, UiDron.Muted));
        return panel;
    }

    private static Control Campo(string etiqueta, Control control)
    {
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(UiDron.T(etiqueta, 13, UiDron.Texto, FontWeight.Medium));
        panel.Children.Add(control);
        return panel;
    }

    private static void Aviso(TextBlock etiqueta, string texto, bool? exito)
    {
        etiqueta.Text = texto;
        etiqueta.Foreground = UiDron.Tc(exito switch { true => "#047857", false => "#DC2626", null => UiDron.Muted });
        etiqueta.IsVisible = texto.Length > 0;
    }

    private bool editando;
    private (int Aprobadas, double Horas, int Novedades)? resumen;

    private void PintarDatos()
    {
        if (perfil == null) return;
        ZonaDatos.Children.Clear();
        if (editando)
        {
            ZonaDatos.Children.Add(TarjetaDatos(perfil));
            return;
        }
        var vista = new StackPanel { Spacing = 16 };
        if (resumen is { } r) vista.Children.Add(TarjetaResumen(r));
        vista.Children.Add(TarjetaInformacion(perfil));
        if (perfil.ProgramaFormacion is { } programa) vista.Children.Add(TarjetaPrograma(programa, string.IsNullOrWhiteSpace(programa.Estado) ? perfil.Estado : programa.Estado));
        ZonaDatos.Children.Add(vista);
    }

    /// <summary>"Mi resumen" del aprendiz: tareas aprobadas, horas y novedades, como la web.</summary>
    private async Task CargarResumenAsync()
    {
        if (SesionActual.Usuario?.Rol != RolUsuario.Aprendiz) return;
        var tTareas = TareasService.MisTareasAsync();
        var tNovedades = NovedadesService.MiasAsync();
        var tareas = (await tTareas).Dato ?? new List<TareaAsignada>();
        var novedades = (await tNovedades).Dato ?? new List<Novedad>();
        resumen = (tareas.Count(t => t.Estado == "APROBADA"), tareas.Sum(t => t.HorasTrabajadas ?? 0), novedades.Count);
        PintarDatos();
    }

    // Fila con icono redondeado de color, etiqueta pequeña y valor
    private static Control FilaIcono(string icono, string fondo, string tinta, string etiqueta, Control valor, bool linea = true)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 14 };
        grid.Children.Add(new Border
        {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(999),
            Background = UiDron.C(fondo),
            VerticalAlignment = VerticalAlignment.Center,
            Child = UiDron.I(icono, tinta, 16),
        });
        var textos = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        textos.Children.Add(UiDron.T(etiqueta, 12, UiDron.Muted));
        textos.Children.Add(valor);
        Grid.SetColumn(textos, 1);
        grid.Children.Add(textos);
        return new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 0, 0, linea ? 1 : 0),
            Padding = new Thickness(0, 10),
            Child = grid,
        };
    }

    private static TextBlock Valor(string texto) => UiDron.T(string.IsNullOrWhiteSpace(texto) ? "No registrada" : texto, 15, UiDron.Texto, FontWeight.SemiBold);

    private static Control TarjetaResumen((int Aprobadas, double Horas, int Novedades) r)
    {
        var panel = new StackPanel();
        var t = UiDron.T("Mi resumen", 18, UiDron.Texto, FontWeight.SemiBold);
        t.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(t);
        Control Fila(string icono, string fondo, string tinta, string etiqueta, string valor, bool linea)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 14 };
            g.Children.Add(new Border { Width = 38, Height = 38, CornerRadius = new CornerRadius(10), Background = UiDron.C(fondo), Child = UiDron.I(icono, tinta, 18) });
            var e = UiDron.T(etiqueta, 15, UiDron.Muted);
            e.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(e, 1);
            g.Children.Add(e);
            var v = UiDron.T(valor, 20, UiDron.Texto, FontWeight.Bold, false);
            v.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(v, 2);
            g.Children.Add(v);
            return new Border { BorderBrush = UiDron.C(UiDron.Borde), BorderThickness = new Thickness(0, 0, 0, linea ? 1 : 0), Padding = new Thickness(0, 12), Child = g };
        }
        panel.Children.Add(Fila("CircleCheck", "#D1FAE5", "#047857", "Tareas aprobadas", r.Aprobadas.ToString(), true));
        panel.Children.Add(Fila("Clock", "#EDE9FE", "#6D28D9", "Horas acumuladas", $"{r.Horas:0.#}h", true));
        panel.Children.Add(Fila("CircleExclamationPoint", "#FEF3C7", "#B45309", "Novedades reportadas", r.Novedades.ToString(), false));
        return UiDron.Card(panel, new Thickness(20));
    }

    private Control TarjetaInformacion(PerfilUsuario p)
    {
        var panel = new StackPanel();
        var cabeza = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        cabeza.Children.Add(UiDron.T("Información personal", 18, UiDron.Texto, FontWeight.SemiBold));
        var editar = UiDron.Btn("Editar", "outline", Ico.Lapiz, true, () =>
        {
            editando = true;
            PintarDatos();
        });
        Grid.SetColumn(editar, 1);
        cabeza.Children.Add(editar);
        panel.Children.Add(cabeza);
        panel.Children.Add(FilaIcono("Mail", "#E0F2FE", "#0369A1", "Correo", Valor(p.Correo)));
        panel.Children.Add(FilaIcono("Phone", "#D1FAE5", "#047857", "Teléfono", Valor(p.Telefono)));
        panel.Children.Add(FilaIcono("MapPin", "#FFF3E0", "#F16C07", "Ubicación", Valor(p.Ubicacion ?? string.Empty), false));
        return UiDron.Card(panel, new Thickness(20));
    }

    private static Control TarjetaPrograma(ProgramaPerfil programa, string estado)
    {
        var panel = new StackPanel();
        var titulo = UiDron.Fila(8, UiDron.I("GraduationCap", UiDron.Primario, 20), UiDron.T("Programa de Formación SENA", 18, UiDron.Texto, FontWeight.SemiBold, false));
        titulo.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(titulo);
        const string fondo = "#EBF3ED";
        panel.Children.Add(FilaIcono("BookOpen", fondo, UiDron.Primario, "Programa", Valor(programa.Nombre)));
        panel.Children.Add(FilaIcono("Award", fondo, UiDron.Primario, "Tipo", Valor(programa.Tipo)));
        panel.Children.Add(FilaIcono("Hash", fondo, UiDron.Primario, "Ficha", Valor(programa.Ficha)));
        panel.Children.Add(FilaIcono("Calendar", fondo, UiDron.Primario, "Vigencia",
            Valor($"{Vistas.Cultivos.UiCultivo.Fecha(programa.FechaInicio)} — {Vistas.Cultivos.UiCultivo.Fecha(programa.FechaFin)}")));
        var etiqueta = string.IsNullOrWhiteSpace(estado) ? "Activo" : char.ToUpper(estado[0]) + estado[1..];
        panel.Children.Add(FilaIcono("Activity", fondo, UiDron.Primario, "Estado", UiDron.Badge(etiqueta, "#D1FAE5", "#047857"), false));
        return UiDron.Card(panel, new Thickness(20));
    }

    private Control TarjetaDatos(PerfilUsuario p)
    {
        txtNombre = VentanaModal.Texto("Nombre", p.Nombre);
        txtApellido = VentanaModal.Texto("Apellido", p.Apellido);
        txtTelefono = VentanaModal.Texto("Ej: 300 123 4567", p.Telefono);
        txtUbicacion = VentanaModal.Texto("Ciudad o vereda", p.Ubicacion);

        var panel = new StackPanel { Spacing = 16 };
        panel.Children.Add(UiDron.T("Datos personales", 16, UiDron.Texto, FontWeight.SemiBold));

        panel.Children.Add(UiDron.Rejilla(2, 12, new Control[]
        {
            Campo("Nombre", txtNombre),
            Campo("Apellido", txtApellido),
            Campo("Teléfono", txtTelefono),
            Campo("Ubicación", txtUbicacion),
        }));

        panel.Children.Add(UiDron.Rejilla(2, 12, new Control[]
        {
            Dato("Identificación", p.Identificacion),
            Dato("Correo", p.CorreoVerificado ? $"{p.Correo} · verificado" : p.Correo),
            Dato("Rol", p.Rol ?? "—"),
            Dato("Estado de la cuenta", p.Estado),
        }));

        if (p.ProgramaFormacion is { } programa)
        {
            var bloque = new StackPanel { Spacing = 8 };
            bloque.Children.Add(UiDron.T("Programa de formación", 14, UiDron.Texto, FontWeight.SemiBold));
            bloque.Children.Add(UiDron.Rejilla(2, 12, new Control[]
            {
                Dato("Programa", programa.Nombre),
                Dato("Ficha", programa.Ficha),
                Dato("Tipo", programa.Tipo),
                Dato("Vigencia", $"{Programas.UiPrograma.Fecha(programa.FechaInicio)} – {Programas.UiPrograma.Fecha(programa.FechaFin)}"),
            }));
            panel.Children.Add(new Border
            {
                BorderBrush = UiDron.C(UiDron.Borde),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(0, 12, 0, 0),
                Child = bloque,
            });
        }

        lblMensajeDatos.IsVisible = false;
        lblMensajeDatos.TextWrapping = TextWrapping.Wrap;
        panel.Children.Add(lblMensajeDatos);

        btnGuardarDatos = UiDron.Btn("Guardar cambios", "primary", Ico.Check, true, () => _ = GuardarDatosAsync());
        var cancelar = UiDron.Btn("Cancelar", "outline", null, true, () =>
        {
            editando = false;
            PintarDatos();
        });
        panel.Children.Add(UiDron.Fila(8, btnGuardarDatos, cancelar));

        return UiDron.Card(panel, new Thickness(20));
    }

    private async Task GuardarDatosAsync()
    {
        if (perfil == null || txtNombre == null || txtApellido == null || txtTelefono == null || txtUbicacion == null || btnGuardarDatos == null) return;

        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var apellido = txtApellido.Text?.Trim() ?? string.Empty;
        var telefono = txtTelefono.Text?.Trim() ?? string.Empty;
        var ubicacion = txtUbicacion.Text?.Trim() ?? string.Empty;

        if (nombre.Length == 0) { Aviso(lblMensajeDatos, "El nombre no puede estar vacío.", false); return; }
        if (nombre.Length > 80) { Aviso(lblMensajeDatos, "El nombre no puede superar los 80 caracteres.", false); return; }
        if (apellido.Length == 0) { Aviso(lblMensajeDatos, "El apellido no puede estar vacío.", false); return; }
        if (apellido.Length > 80) { Aviso(lblMensajeDatos, "El apellido no puede superar los 80 caracteres.", false); return; }
        if (telefono.Length > 20) { Aviso(lblMensajeDatos, "El teléfono no puede superar los 20 caracteres.", false); return; }
        if (!SoloTelefono.IsMatch(telefono)) { Aviso(lblMensajeDatos, "El teléfono solo puede tener números, espacios, + y -.", false); return; }
        if (ubicacion.Length > 150) { Aviso(lblMensajeDatos, "La ubicación no puede superar los 150 caracteres.", false); return; }

        btnGuardarDatos.IsEnabled = false;
        Aviso(lblMensajeDatos, "Guardando...", null);

        var r = await PerfilService.ActualizarAsync(new { nombre, apellido, telefono, ubicacion });

        btnGuardarDatos.IsEnabled = true;
        if (!r.Ok)
        {
            Aviso(lblMensajeDatos, string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron guardar los cambios." : r.Mensaje, false);
            return;
        }

        if (r.Dato != null)
        {
            perfil = r.Dato;
            AplicarEncabezado(perfil);
        }
        Aviso(lblMensajeDatos, "Tus datos se guardaron correctamente.", true);
        editando = false;
        PintarDatos();
    }

    private Control TarjetaSeguridad(PerfilUsuario p)
    {
        var panel = new StackPanel { Spacing = 16 };
        panel.Children.Add(UiDron.T("Seguridad", 16, UiDron.Texto, FontWeight.SemiBold));

        var dosPasos = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var textos = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        textos.Children.Add(UiDron.T("Verificación en dos pasos", 14, UiDron.Texto, FontWeight.SemiBold));
        var descripcion = UiDron.T("Al iniciar sesión con tu contraseña te pediremos un código que enviamos a tu correo.", 12, UiDron.Muted);
        descripcion.TextWrapping = TextWrapping.Wrap;
        textos.Children.Add(descripcion);
        dosPasos.Children.Add(textos);

        interruptorDosPasos = new ToggleSwitch
        {
            IsChecked = p.DosPasosActivo,
            OnContent = "Activada",
            OffContent = "Desactivada",
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(16, 0, 0, 0),
        };
        interruptorDosPasos.IsCheckedChanged += (_, _) => _ = CambiarDosPasosAsync();
        Grid.SetColumn(interruptorDosPasos, 1);
        dosPasos.Children.Add(interruptorDosPasos);
        panel.Children.Add(dosPasos);

        var contrasena = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var textosClave = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        textosClave.Children.Add(UiDron.T("Contraseña", 14, UiDron.Texto, FontWeight.SemiBold));
        var ayuda = UiDron.T("Para cambiarla te enviamos un código de 6 dígitos a tu correo.", 12, UiDron.Muted);
        ayuda.TextWrapping = TextWrapping.Wrap;
        textosClave.Children.Add(ayuda);
        contrasena.Children.Add(textosClave);

        var btnCambiar = UiDron.Btn("Cambiar contraseña", "outline", Ico.Check, true, () => _ = CambiarContrasenaAsync());
        btnCambiar.Margin = new Thickness(16, 0, 0, 0);
        Grid.SetColumn(btnCambiar, 1);
        contrasena.Children.Add(btnCambiar);

        panel.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 16, 0, 0),
            Child = contrasena,
        });

        lblMensajeSeguridad.IsVisible = false;
        lblMensajeSeguridad.TextWrapping = TextWrapping.Wrap;
        panel.Children.Add(lblMensajeSeguridad);

        return UiDron.Card(panel, new Thickness(20));
    }

    private async Task CambiarDosPasosAsync()
    {
        if (revirtiendo || perfil == null || interruptorDosPasos == null) return;
        var activar = interruptorDosPasos.IsChecked == true;
        if (activar == perfil.DosPasosActivo) return;

        interruptorDosPasos.IsEnabled = false;
        Aviso(lblMensajeSeguridad, "Guardando...", null);
        var r = await PerfilService.DosPasosAsync(perfil.Id, activar);
        interruptorDosPasos.IsEnabled = true;

        if (!r.Ok)
        {
            revirtiendo = true;
            interruptorDosPasos.IsChecked = !activar;
            revirtiendo = false;
            Aviso(lblMensajeSeguridad, string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo cambiar la verificación en dos pasos." : r.Mensaje, false);
            return;
        }

        perfil.DosPasosActivo = activar;
        Aviso(lblMensajeSeguridad, activar ? "Verificación en dos pasos activada." : "Verificación en dos pasos desactivada.", true);
    }

    private async Task CambiarContrasenaAsync()
    {
        if (perfil == null || Ventana is not Window ventana) return;
        var cambiada = await new ContrasenaWindow(perfil.Correo).ShowDialog<bool>(ventana);
        if (cambiada) Aviso(lblMensajeSeguridad, "Tu contraseña se actualizó correctamente.", true);
    }
}
