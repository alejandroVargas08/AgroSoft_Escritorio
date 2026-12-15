using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Biometria;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lucide.Avalonia;

namespace AgroSoft.Escritorio.Vistas.Login;

public class RegistroView : UserControl
{
    public event Action? VolverAlLogin;
    public event Action<string, bool>? Terminado;

    private static IBrush Muted => UiDron.Tc(UiDron.Muted);

    private readonly StackPanel raiz = new();
    private StackPanel? formActual;
    private readonly Border panelError;
    private readonly TextBlock lblError;
    private Button? btnPrincipal;

    private int paso = 1;
    private string rol = "user";
    private bool enviando;
    private bool exito;
    private bool aprobada;
    private bool consentimiento;
    private string correoRegistrado = string.Empty;
    private string programaRegistrado = string.Empty;
    private string fichaRegistrada = string.Empty;
    private List<FichaFormacion> programas = new();
    private string[] fotosRostro = Array.Empty<string>();

    private readonly Dictionary<string, bool> biometria = new()
    {
        ["face"] = false,
        ["posture"] = false,
        ["voice"] = false,
    };

    private static readonly Dictionary<string, (string Nombre, string Icono)> Metodos = new()
    {
        ["face"] = ("Rostro", "ScanFace"),
        ["posture"] = ("Postura", "PersonStanding"),
        ["voice"] = ("Voz", "Mic"),
    };

    private readonly TextBox txtNombre = Entrada("Carlos", 36, 12);
    private readonly TextBox txtApellido = Entrada("Rivera", 36, 12);
    private readonly TextBox txtIdentificacion = Entrada("Cédula o TI");
    private readonly TextBox txtTelefono = Entrada("3001234567");
    private readonly TextBox txtCorreo = Entrada("usuario@sena.edu.co");
    private readonly ComboBox cmbRol;

    private readonly TextBox txtFicha = Entrada("Ej: 2873456");
    private readonly TextBlock hintFicha = UiDron.T(string.Empty, 12, UiDron.Muted);
    private readonly ComboBox cmbProgramaAprendiz;
    private readonly TextBox txtCodigoInvitacion = Entrada("Ej: AGR-7K2");

    private readonly TextBox txtCodigoInstructor = Entrada("Código otorgado por la coordinación");
    private readonly TextBox txtFichasACargo = Entrada("Ej: 2873456, 2901234", 14);
    private readonly ComboBox cmbProgramaInstructor;

    private readonly TextBox txtCargo = Entrada("Ej: Coordinador académico", 14);
    private readonly TextBox txtMotivo = Entrada("Describe por qué necesitas acceso de administrador...", 14);

    private readonly TextBox txtPassword = Entrada("Mínimo 8 caracteres", 40, 14, true);
    private readonly TextBox txtConfirmar = Entrada("Repite la contraseña", 40, 14, true);

    private readonly StackPanel pNombre;
    private readonly StackPanel pApellido;
    private readonly StackPanel pIdentificacion;
    private readonly StackPanel pTelefono;
    private readonly StackPanel pCorreo;
    private readonly StackPanel pRol;
    private readonly StackPanel pFicha;
    private readonly StackPanel pProgramaAprendiz;
    private readonly StackPanel pCodigoInvitacion;
    private readonly StackPanel pCodigoInstructor;
    private readonly StackPanel pFichasACargo;
    private readonly StackPanel pProgramaInstructor;
    private readonly StackPanel pCargo;
    private readonly StackPanel pMotivo;
    private readonly StackPanel pPassword;
    private readonly StackPanel pConfirmar;
    private readonly Grid filaNombre;

    public RegistroView()
    {
        Width = 384;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        IsVisible = false;

        cmbRol = VentanaModal.Opciones(new List<(string, object?)>
        {
            ("Aprendiz / Usuario", "user"),
            ("Instructor", "instructor"),
            ("Administrador", "admin"),
        }, "user");
        EstilizarCombo(cmbRol);
        cmbRol.SelectionChanged += (_, _) =>
        {
            if (VentanaModal.Valor(cmbRol) is string valor) rol = valor;
        };

        cmbProgramaAprendiz = ComboProgramas();
        cmbProgramaInstructor = ComboProgramas();

        txtMotivo.AcceptsReturn = true;
        txtMotivo.TextWrapping = TextWrapping.Wrap;
        txtMotivo.Height = 88;
        txtMotivo.Padding = new Thickness(14, 10);
        txtMotivo.VerticalContentAlignment = VerticalAlignment.Top;

        txtFicha.TextChanged += (_, _) => ActualizarHintFicha();
        hintFicha.IsVisible = false;

        pNombre = Campo("Nombre", ConIcono("User", txtNombre, 12), true);
        pApellido = Campo("Apellido", ConIcono("User", txtApellido, 12), true);
        filaNombre = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,*") };
        filaNombre.Children.Add(pNombre);
        Grid.SetColumn(pApellido, 2);
        filaNombre.Children.Add(pApellido);

        pIdentificacion = Campo("Identificación", ConIcono("FileKey", txtIdentificacion), true);
        pTelefono = Campo("Teléfono", ConIcono("Phone", txtTelefono), true);
        pCorreo = Campo("Correo electrónico", ConIcono("Mail", txtCorreo), true);
        pRol = Campo("Tipo de usuario", cmbRol, true);

        pFicha = Campo("Número de Ficha", ConIcono("Hash", txtFicha), true);
        pFicha.Children.Add(hintFicha);
        pProgramaAprendiz = Campo("Programa de Formación", cmbProgramaAprendiz, true);
        pCodigoInvitacion = Campo("Código de invitación", ConIcono("KeyRound", txtCodigoInvitacion), false, true);

        pCodigoInstructor = Campo("Código de instructor", ConIcono("KeyRound", txtCodigoInstructor), false, true);
        pFichasACargo = Campo("Fichas a cargo", txtFichasACargo, false, true);
        pProgramaInstructor = Campo("Programa de Formación", cmbProgramaInstructor, false);

        pCargo = Campo("Cargo", txtCargo, true);
        pMotivo = Campo("Motivo de la solicitud", txtMotivo, true);

        pPassword = Campo("Contraseña", ConIcono("Lock", txtPassword), true);
        pConfirmar = Campo("Confirmar contraseña", ConIcono("Lock", txtConfirmar), true);

        lblError = UiDron.T(string.Empty, 14, "#B91C1C");
        var filaError = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        var icoError = UiDron.I("CircleExclamationPoint", "#EF4444", 16);
        icoError.VerticalAlignment = VerticalAlignment.Top;
        icoError.Margin = new Thickness(0, 2, 8, 0);
        filaError.Children.Add(icoError);
        Grid.SetColumn(lblError, 1);
        filaError.Children.Add(lblError);
        panelError = new Border
        {
            Background = UiDron.C("#FEF2F2"),
            BorderBrush = UiDron.C("#FECACA"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            IsVisible = false,
            Child = filaError,
        };

        Content = raiz;
        _ = CargarProgramasAsync();
        Pintar();
    }

    public void Reiniciar()
    {
        paso = 1;
        exito = false;
        enviando = false;
        consentimiento = false;
        fotosRostro = Array.Empty<string>();
        foreach (var clave in biometria.Keys.ToList()) biometria[clave] = false;
        foreach (var caja in new[]
                 {
                     txtNombre, txtApellido, txtIdentificacion, txtTelefono, txtCorreo, txtFicha, txtCodigoInvitacion,
                     txtCodigoInstructor, txtFichasACargo, txtCargo, txtMotivo, txtPassword, txtConfirmar,
                 })
        {
            caja.Text = string.Empty;
        }
        cmbRol.SelectedIndex = 0;
        rol = "user";
        cmbProgramaAprendiz.SelectedIndex = 0;
        cmbProgramaInstructor.SelectedIndex = 0;
        MostrarError(null);
        Pintar();
    }

    private static TextBox Entrada(string placeholder, double izquierda = 40, double derecha = 14, bool clave = false)
    {
        var caja = new TextBox
        {
            PlaceholderText = placeholder,
            Padding = new Thickness(izquierda, 0, derecha, 0),
        };
        caja.Classes.Add("entrada");
        if (clave) caja.PasswordChar = '•';
        return caja;
    }

    private static Control ConIcono(string icono, Control caja, double izquierda = 14)
    {
        var grid = new Grid();
        grid.Children.Add(caja);
        grid.Children.Add(new LucideIcon
        {
            Kind = UiDron.Kind(icono),
            Size = 16,
            StrokeWidth = 2,
            Foreground = Muted,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(izquierda, 0, 0, 0),
            IsHitTestVisible = false,
        });
        return grid;
    }

    private static StackPanel Campo(string etiqueta, Control control, bool requerido, bool opcional = false)
    {
        var titulo = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(0, 0, 0, 6) };
        titulo.Children.Add(UiDron.T(etiqueta, 14, UiDron.Texto, FontWeight.SemiBold, false));
        if (requerido) titulo.Children.Add(UiDron.T("*", 14, "#EF4444", FontWeight.SemiBold, false));
        if (opcional) titulo.Children.Add(UiDron.T("(opcional)", 14, UiDron.Muted, FontWeight.Normal, false));
        var panel = new StackPanel();
        panel.Children.Add(titulo);
        panel.Children.Add(control);
        return panel;
    }

    private static void EstilizarCombo(ComboBox combo)
    {
        combo.Height = 46;
        combo.CornerRadius = new CornerRadius(12);
        combo.HorizontalAlignment = HorizontalAlignment.Stretch;
    }

    private ComboBox ComboProgramas()
    {
        var combo = VentanaModal.Opciones(new List<(string, object?)> { ("Seleccionar programa...", null) });
        EstilizarCombo(combo);
        return combo;
    }

    private async Task CargarProgramasAsync()
    {
        var r = await FichasService.ProgramasAsync();
        if (!r.Ok || r.Dato == null) return;
        programas = r.Dato;
        foreach (var combo in new[] { cmbProgramaAprendiz, cmbProgramaInstructor })
        {
            combo.Items.Clear();
            combo.Items.Add(new ComboBoxItem { Content = "Seleccionar programa...", Tag = null });
            foreach (var p in programas.OrderBy(x => x.Nombre))
            {
                combo.Items.Add(new ComboBoxItem { Content = $"{p.Nombre} ({p.Tipo})", Tag = p.Id });
            }
            combo.SelectedIndex = 0;
        }
        ActualizarHintFicha();
    }

    private void ActualizarHintFicha()
    {
        var numero = txtFicha.Text?.Trim() ?? string.Empty;
        var conocida = programas.FirstOrDefault(p => p.Ficha == numero);
        if (conocida != null)
        {
            hintFicha.Text = $"Ficha {conocida.Ficha} · {conocida.Nombre}";
            hintFicha.Foreground = UiDron.Tc("#059669");
            hintFicha.IsVisible = true;
        }
        else if (numero.Length > 4)
        {
            hintFicha.Text = "Ficha nueva, se creará con tu registro.";
            hintFicha.Foreground = Muted;
            hintFicha.IsVisible = true;
        }
        else
        {
            hintFicha.IsVisible = false;
        }
    }

    private void MostrarError(string? mensaje)
    {
        lblError.Text = mensaje ?? string.Empty;
        panelError.IsVisible = !string.IsNullOrWhiteSpace(mensaje);
    }

    private void Pintar()
    {
        formActual?.Children.Clear();
        raiz.Children.Clear();

        if (exito)
        {
            PintarExito();
            return;
        }

        raiz.Children.Add(Cabecera());
        raiz.Children.Add(BarraPasos());

        var form = new StackPanel { Spacing = 14 };
        formActual = form;
        if (paso == 1) PintarPaso1(form);
        else PintarPaso2(form);

        form.Children.Add(panelError);

        btnPrincipal = new Button
        {
            Content = paso == 1 ? "Continuar" : "Crear cuenta",
            Margin = new Thickness(0, 6, 0, 0),
        };
        btnPrincipal.Classes.Add("principal");
        btnPrincipal.Click += async (_, _) => await AvanzarAsync();
        form.Children.Add(btnPrincipal);

        var pie = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 4, Margin = new Thickness(0, 10, 0, 0) };
        pie.Children.Add(UiDron.T("¿Ya tienes cuenta?", 14, UiDron.Muted, null, false));
        var enlace = new Button { Content = "Iniciar sesión", FontWeight = FontWeight.SemiBold };
        enlace.Classes.Add("enlace");
        enlace.Click += (_, _) => VolverAlLogin?.Invoke();
        pie.Children.Add(enlace);
        form.Children.Add(pie);

        raiz.Children.Add(form);
    }

    private Control Cabecera()
    {
        var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 20) };

        var volver = new Button { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 16), FontSize = 14 };
        volver.Classes.Add("cambio");
        var contenido = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        contenido.Children.Add(UiDron.I("ChevronLeft", UiDron.Muted, 16));
        contenido.Children.Add(new TextBlock { Text = paso == 1 ? "Volver al login" : "Paso anterior", VerticalAlignment = VerticalAlignment.Center });
        volver.Content = contenido;
        volver.Click += (_, _) =>
        {
            if (paso == 1) VolverAlLogin?.Invoke();
            else
            {
                paso = 1;
                MostrarError(null);
                Pintar();
            }
        };
        panel.Children.Add(volver);

        panel.Children.Add(UiDron.T("Crear cuenta", 24, UiDron.Texto, FontWeight.Bold));
        var subtitulo = UiDron.T($"Paso {paso} de 2 — {(paso == 1 ? "Datos personales" : "Formación y seguridad")}", 14, UiDron.Muted);
        subtitulo.Margin = new Thickness(0, 4, 0, 0);
        panel.Children.Add(subtitulo);
        return panel;
    }

    private Control BarraPasos()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,6,*"), Margin = new Thickness(0, 0, 0, 24) };
        grid.Children.Add(Segmento(true));
        var segundo = Segmento(paso >= 2);
        Grid.SetColumn(segundo, 2);
        grid.Children.Add(segundo);
        return grid;
    }

    private static Border Segmento(bool activo) => new()
    {
        Height = 6,
        CornerRadius = new CornerRadius(3),
        Background = activo ? UiDron.Tc(UiDron.Primario) : UiDron.C(UiDron.MutedFondo),
    };

    private void PintarPaso1(StackPanel form)
    {
        form.Children.Add(filaNombre);
        form.Children.Add(pIdentificacion);
        form.Children.Add(pTelefono);
        form.Children.Add(pCorreo);
        form.Children.Add(pRol);
    }

    private void PintarPaso2(StackPanel form)
    {
        if (rol == "user")
        {
            form.Children.Add(pFicha);
            form.Children.Add(pProgramaAprendiz);
            form.Children.Add(pCodigoInvitacion);
        }
        else if (rol == "instructor")
        {
            form.Children.Add(pCodigoInstructor);
            form.Children.Add(pFichasACargo);
            form.Children.Add(pProgramaInstructor);
            form.Children.Add(Aviso("Sin código, tu cuenta queda pendiente de aprobación por el administrador."));
        }
        else
        {
            form.Children.Add(pCargo);
            form.Children.Add(pMotivo);
            form.Children.Add(Aviso("Un administrador debe aprobar tu cuenta antes de que puedas ingresar."));
        }

        form.Children.Add(pPassword);
        form.Children.Add(pConfirmar);
        form.Children.Add(BloqueBiometrico());
    }

    private static Control Aviso(string texto)
    {
        var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        var icono = UiDron.I("CircleExclamationPoint", "#F16C07", 14);
        icono.VerticalAlignment = VerticalAlignment.Top;
        icono.Margin = new Thickness(0, 2, 8, 0);
        fila.Children.Add(icono);
        var lbl = UiDron.T(texto, 12, "#E65100");
        Grid.SetColumn(lbl, 1);
        fila.Children.Add(lbl);
        return new Border
        {
            Background = UiDron.C("#FFF3E0"),
            BorderBrush = UiDron.C("#4DF16C07"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            Child = fila,
        };
    }

    private Control BloqueBiometrico()
    {
        var panel = new StackPanel { Margin = new Thickness(0, 6, 0, 0), Spacing = 0 };
        panel.Children.Add(new Border { Height = 1, Background = UiDron.C(UiDron.Borde), Margin = new Thickness(0, 0, 0, 16) });

        var titulo = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        titulo.Children.Add(UiDron.T("Acceso biométrico", 14, UiDron.Texto, FontWeight.SemiBold, false));
        titulo.Children.Add(new Border
        {
            Background = UiDron.C(UiDron.MutedFondo),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(8, 2),
            Child = UiDron.T("Opcional", 10, UiDron.Muted, FontWeight.SemiBold, false),
        });
        panel.Children.Add(titulo);

        var descripcion = UiDron.T("Agrega tu rostro, postura o voz para iniciar sesión sin contraseña. Puedes configurarlos ahora o después desde tu perfil.", 12, UiDron.Muted);
        descripcion.Margin = new Thickness(0, 6, 0, 16);
        panel.Children.Add(descripcion);

        var tarjetas = new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*,8,*") };
        var columna = 0;
        foreach (var metodo in new[] { "face", "posture", "voice" })
        {
            var tarjeta = TarjetaMetodo(metodo);
            Grid.SetColumn(tarjeta, columna);
            tarjetas.Children.Add(tarjeta);
            columna += 2;
        }
        panel.Children.Add(tarjetas);

        var filaPrivacidad = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        var escudo = UiDron.I("Shield", UiDron.Primario, 15);
        escudo.VerticalAlignment = VerticalAlignment.Top;
        escudo.Margin = new Thickness(0, 2, 8, 0);
        filaPrivacidad.Children.Add(escudo);

        var texto = new StackPanel { Spacing = 8 };
        texto.Children.Add(UiDron.T("Tus datos biométricos se guardan cifrados junto a tu cuenta y solo se usan para iniciar sesión.", 11, UiDron.Muted));
        if (biometria.Values.Any(v => v))
        {
            var chk = new CheckBox
            {
                IsChecked = consentimiento,
                Content = UiDron.T("Acepto el almacenamiento y uso de mis datos biométricos.", 11, UiDron.Texto, FontWeight.Medium),
            };
            chk.IsCheckedChanged += (_, _) => consentimiento = chk.IsChecked == true;
            texto.Children.Add(chk);
        }
        Grid.SetColumn(texto, 1);
        filaPrivacidad.Children.Add(texto);

        panel.Children.Add(new Border
        {
            Margin = new Thickness(0, 16, 0, 0),
            Padding = new Thickness(12),
            CornerRadius = new CornerRadius(12),
            Background = UiDron.C(UiDron.MutedFondo),
            Child = filaPrivacidad,
        });
        return panel;
    }

    private Control TarjetaMetodo(string metodo)
    {
        var agregado = biometria[metodo];
        var (nombre, icono) = Metodos[metodo];

        var contenido = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Spacing = 2 };
        var filaIcono = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Center };
        filaIcono.Children.Add(UiDron.I(icono, agregado ? UiDron.Primario : "#1A4D2E", 18));
        if (agregado) filaIcono.Children.Add(UiDron.I("CircleCheck", UiDron.Primario, 13));
        contenido.Children.Add(filaIcono);

        var lblNombre = UiDron.T(nombre, 12, UiDron.Texto, FontWeight.SemiBold, false);
        lblNombre.HorizontalAlignment = HorizontalAlignment.Center;
        lblNombre.Margin = new Thickness(0, 6, 0, 0);
        contenido.Children.Add(lblNombre);

        var estado = UiDron.T(agregado ? "Agregado" : "No agregado", 10, agregado ? UiDron.Primario : UiDron.Muted, agregado ? FontWeight.SemiBold : FontWeight.Normal, false);
        estado.HorizontalAlignment = HorizontalAlignment.Center;
        contenido.Children.Add(estado);

        if (!agregado)
        {
            var contenidoBoton = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            contenidoBoton.Children.Add(UiDron.I("Plus", UiDron.Primario, 14));
            contenidoBoton.Children.Add(new TextBlock { Text = "Agregar", FontSize = 12, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            var agregar = new Button
            {
                Content = contenidoBoton,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 8, 0, 0),
                Padding = new Thickness(10, 6),
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                Background = UiDron.C("#FFFFFF"),
                BorderBrush = UiDron.Tc(UiDron.Primario),
                Foreground = UiDron.Tc(UiDron.Primario),
            };
            agregar.Click += async (_, _) => await AbrirCapturaAsync(metodo);
            contenido.Children.Add(agregar);
        }
        else
        {
            var acciones = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
            var repetir = new Button { Content = "Repetir", FontSize = 11, FontWeight = FontWeight.SemiBold };
            repetir.Classes.Add("enlace");
            repetir.Click += async (_, _) => await AbrirCapturaAsync(metodo);
            var quitar = new Button { Content = "Quitar", FontSize = 11 };
            quitar.Classes.Add("cambio");
            quitar.Click += (_, _) =>
            {
                biometria[metodo] = false;
                if (metodo == "face") fotosRostro = Array.Empty<string>();
                if (!biometria.Values.Any(v => v)) consentimiento = false;
                Pintar();
            };
            acciones.Children.Add(repetir);
            acciones.Children.Add(quitar);
            contenido.Children.Add(acciones);
        }

        return new Border
        {
            Padding = new Thickness(6, 12),
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = agregado ? UiDron.Tc(UiDron.Primario) : UiDron.C(UiDron.Borde),
            Child = contenido,
        };
    }

    private async Task AbrirCapturaAsync(string metodo)
    {
        if (TopLevel.GetTopLevel(this) is not Window ventana) return;
        if (metodo == "face")
        {
            var captura = await CapturaRostro.CapturarAsync(ventana, "registro");
            if (captura.Tipo == TipoResultadoBiometria.Error)
            {
                MostrarError(captura.Mensaje);
                return;
            }
            if (captura.Tipo != TipoResultadoBiometria.Capturado || captura.Fotos.Length == 0) return;
            fotosRostro = captura.Fotos;
            biometria["face"] = true;
            Pintar();
            return;
        }
        var guardado = await new RegistroBiometricoWindow(metodo).ShowDialog<bool>(ventana);
        if (!guardado) return;
        biometria[metodo] = true;
        Pintar();
    }

    private async Task AvanzarAsync()
    {
        if (enviando) return;
        MostrarError(null);

        if (paso == 1)
        {
            var correo = txtCorreo.Text?.Trim() ?? string.Empty;
            if ((txtNombre.Text?.Trim() ?? string.Empty).Length == 0) { MostrarError("El nombre es obligatorio."); return; }
            if ((txtApellido.Text?.Trim() ?? string.Empty).Length == 0) { MostrarError("El apellido es obligatorio."); return; }
            if ((txtIdentificacion.Text?.Trim() ?? string.Empty).Length == 0) { MostrarError("La identificación es obligatoria."); return; }
            if ((txtTelefono.Text?.Trim() ?? string.Empty).Length == 0) { MostrarError("El teléfono es obligatorio."); return; }
            if (!MailAddress.TryCreate(correo, out _)) { MostrarError("Escribe un correo válido."); return; }
            paso = 2;
            Pintar();
            return;
        }

        var password = txtPassword.Text ?? string.Empty;
        var programaAprendiz = VentanaModal.Valor(cmbProgramaAprendiz) as int?;
        var programaInstructor = VentanaModal.Valor(cmbProgramaInstructor) as int?;

        if (rol == "user")
        {
            if ((txtFicha.Text?.Trim() ?? string.Empty).Length == 0) { MostrarError("El número de ficha es obligatorio."); return; }
            if (programaAprendiz == null && programas.Count > 0) { MostrarError("Selecciona tu programa de formación."); return; }
        }
        if (rol == "admin")
        {
            if ((txtCargo.Text?.Trim() ?? string.Empty).Length == 0) { MostrarError("El cargo es obligatorio."); return; }
            if ((txtMotivo.Text?.Trim() ?? string.Empty).Length == 0) { MostrarError("Describe el motivo de la solicitud."); return; }
        }
        if (password.Length < 8) { MostrarError("La contraseña debe tener al menos 8 caracteres."); return; }
        if (password != txtConfirmar.Text) { MostrarError("Las contraseñas no coinciden."); return; }
        if (biometria.Values.Any(v => v) && !consentimiento)
        {
            MostrarError("Acepta el aviso de privacidad para guardar tus datos biométricos.");
            return;
        }

        enviando = true;
        if (btnPrincipal != null)
        {
            btnPrincipal.IsEnabled = false;
            btnPrincipal.Content = "Creando cuenta...";
        }

        var programaId = rol == "user" ? programaAprendiz : programaInstructor;
        var fichasACargo = (txtFichasACargo.Text ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        var r = await AuthService.RegistrarAsync(new
        {
            nombre = txtNombre.Text?.Trim(),
            apellido = txtApellido.Text?.Trim(),
            identificacion = txtIdentificacion.Text?.Trim(),
            telefono = txtTelefono.Text?.Trim(),
            correo = txtCorreo.Text?.Trim(),
            password,
            rolSolicitado = rol switch { "instructor" => "Instructor", "admin" => "Administrador", _ => "Aprendiz" },
            programaFormacionId = programaId,
            ficha = rol == "user" ? txtFicha.Text?.Trim() : null,
            codigoInvitacion = rol == "user" ? Nulo(txtCodigoInvitacion.Text) : null,
            codigoInstructor = rol == "instructor" ? Nulo(txtCodigoInstructor.Text) : null,
            fichasACargo = rol == "instructor" ? fichasACargo : null,
            cargo = rol == "admin" ? txtCargo.Text?.Trim() : null,
            motivo = rol == "admin" ? txtMotivo.Text?.Trim() : null,
            fotosRostro = fotosRostro.Length > 0 ? fotosRostro : null,
            metodosBiometricos = biometria.Where(x => x.Value).Select(x => x.Key).ToList(),
        });

        enviando = false;
        if (!r.Ok)
        {
            if (btnPrincipal != null)
            {
                btnPrincipal.IsEnabled = true;
                btnPrincipal.Content = "Crear cuenta";
            }
            MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo crear la cuenta." : r.Mensaje);
            return;
        }

        correoRegistrado = txtCorreo.Text?.Trim() ?? string.Empty;
        aprobada = rol == "user";
        fichaRegistrada = rol == "user" ? txtFicha.Text?.Trim() ?? string.Empty : string.Empty;
        programaRegistrado = programas.FirstOrDefault(p => p.Id == programaId)?.Nombre ?? string.Empty;
        exito = true;
        Pintar();
    }

    private static string? Nulo(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private void PintarExito()
    {
        var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Stretch };

        var caja = new Border
        {
            Width = 80,
            Height = 80,
            CornerRadius = new CornerRadius(16),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 24),
            Background = UiDron.C(aprobada ? "#EBF3ED" : "#FFF3E0"),
            Child = new Viewbox
            {
                Width = 36,
                Height = 36,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = new LucideIcon
                {
                    Kind = UiDron.Kind(aprobada ? "CircleCheck" : "Clock"),
                    Size = 24,
                    StrokeWidth = 2,
                    Foreground = UiDron.Tc(aprobada ? UiDron.Primario : "#F16C07"),
                },
            },
        };
        panel.Children.Add(caja);

        var titulo = UiDron.T(aprobada ? "¡Tu cuenta está lista!" : "Solicitud enviada", 24, UiDron.Texto, FontWeight.Bold);
        titulo.HorizontalAlignment = HorizontalAlignment.Center;
        titulo.TextAlignment = TextAlignment.Center;
        panel.Children.Add(titulo);

        var detalle = UiDron.T(aprobada
            ? "Tu cuenta ha sido creada exitosamente. Ya puedes ingresar a AgroSoft."
            : "Te avisaremos por correo cuando un administrador apruebe tu solicitud.", 14, UiDron.Muted);
        detalle.TextAlignment = TextAlignment.Center;
        detalle.Margin = new Thickness(0, 8, 0, 24);
        panel.Children.Add(detalle);

        string Marca(string metodo) => biometria[metodo] ? "✔" : "—";
        var metodos = new StackPanel { Spacing = 6 };
        metodos.Children.Add(UiDron.T("Cuenta creada", 14, UiDron.Texto, FontWeight.SemiBold));
        metodos.Children.Add(UiDron.T(
            $"Métodos de acceso: Contraseña ✔ · Rostro {Marca("face")} · Postura {Marca("posture")} · Voz {Marca("voice")}", 12, UiDron.Muted));
        panel.Children.Add(Tarjeta(metodos));

        if (aprobada && programaRegistrado.Length > 0)
        {
            var datos = new StackPanel { Spacing = 8 };
            datos.Children.Add(FilaDato("Rol", "Aprendiz", false));
            if (fichaRegistrada.Length > 0) datos.Children.Add(FilaDato("Ficha", fichaRegistrada, true));
            datos.Children.Add(FilaDato("Programa", programaRegistrado, false));
            panel.Children.Add(Tarjeta(datos));
        }

        var boton = new Button { Content = aprobada ? "Iniciar sesión" : "Volver al inicio", Margin = new Thickness(0, 0, 0, 0) };
        boton.Classes.Add("principal");
        boton.Click += (_, _) => Terminado?.Invoke(correoRegistrado, aprobada);
        panel.Children.Add(boton);

        raiz.Children.Add(panel);
    }

    private static Border Tarjeta(Control hijo) => new()
    {
        Padding = new Thickness(16),
        CornerRadius = new CornerRadius(12),
        Margin = new Thickness(0, 0, 0, 24),
        Background = UiDron.C("#0D2D7A3E"),
        BorderBrush = UiDron.C("#332D7A3E"),
        BorderThickness = new Thickness(1),
        Child = hijo,
    };

    private static Grid FilaDato(string etiqueta, string valor, bool destacado)
    {
        var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        fila.Children.Add(UiDron.T(etiqueta, 14, UiDron.Muted, null, false));
        var lbl = UiDron.T(valor, 14, destacado ? UiDron.Primario : UiDron.Texto, FontWeight.SemiBold);
        lbl.HorizontalAlignment = HorizontalAlignment.Right;
        lbl.TextAlignment = TextAlignment.Right;
        lbl.MaxWidth = 220;
        Grid.SetColumn(lbl, 1);
        fila.Children.Add(lbl);
        return fila;
    }
}
