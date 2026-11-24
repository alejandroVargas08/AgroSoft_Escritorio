using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Trabajo_Janier
{
    public partial class Form1 : Form
    {
        private const int AnchoSidebar = 260;
        private const int AnchoSidebarColapsado = 76;
        private const TextFormatFlags TextoMenu = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

        private static readonly Color VerdeMarca = Color.FromArgb(46, 125, 50);
        private static readonly Color FondoActivo = Color.FromArgb(230, 240, 228);
        private static readonly Color FondoHover = Color.FromArgb(243, 247, 242);
        private static readonly Color RojoCerrar = Color.FromArgb(220, 38, 38);
        private static readonly Color FondoRojo = Color.FromArgb(254, 242, 242);
        private static readonly Color GrisMarca = Color.FromArgb(107, 114, 128);
        private static readonly CultureInfo Colombia = new("es-CO");

        private static readonly HashSet<string> OpcionesInferiores = new() { "Notificaciones", "Perfil", "Configuracion" };

        private readonly Panel sidebar;
        private readonly Panel areaContenido;
        private readonly Panel hostVistas;
        private readonly Label tituloVista;
        private readonly string usuarioActual;
        private readonly Font fuenteIconos;
        private readonly ToolTip toolTipMenu = new();
        private readonly DashboardForm dashboard;
        private readonly AlertaService alertaService;
        private readonly AlertasForm alertasForm;
        private readonly NotificacionesForm notificacionesForm;
        private readonly BotonCampana botonCampana = new();
        private readonly ChipUsuario chipUsuario = new();
        private readonly System.Windows.Forms.Timer temporizadorNotificaciones = new() { Interval = 60000 };
        private readonly List<Button> botonesMenu = new();
        private readonly Dictionary<string, Form> formularios = new();
        private readonly HashSet<Button> botonesEnHover = new();
        private Button? botonActivo;
        private Button? botonAlertas;
        private Button? botonCerrarSesion;
        private Button? botonNotificaciones;
        private Panel? panelMarca;
        private Form? formularioActivo;
        private int alertasNoLeidas;
        private int notificacionesPendientes;
        private bool sidebarColapsado;
        private bool cerrarEnHover;

        public Form1(string usuario = "Admin")
        {
            InitializeComponent();

            usuarioActual = string.IsNullOrWhiteSpace(usuario) ? "Admin" : usuario.Trim();
            Text = "Agrosoft SENA";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Normal;
            ClientSize = new Size(1200, 750);
            BackColor = Tema.FondoGeneral;
            DoubleBuffered = true;
            MinimumSize = new Size(1100, 700);
            fuenteIconos = new Font(ObtenerFuenteIconos(), 16F, FontStyle.Regular);

            sidebar = CrearSidebar();
            areaContenido = CrearAreaContenido(out hostVistas, out tituloVista);

            Controls.Add(areaContenido);
            Controls.Add(sidebar);

            alertaService = new AlertaService();
            dashboard = new DashboardForm(alertaService);
            alertasForm = new AlertasForm(alertaService);
            formularios["Dashboard"] = dashboard;
            formularios["Alertas"] = alertasForm;
            formularios["Inventario"] = new InventarioForm();
            formularios["Conexiones"] = CrearVista("Conexiones", "Conexiones activas y servicios");
            formularios["Perfil"] = new PerfilForm();

            notificacionesForm = new NotificacionesForm();
            notificacionesForm.ConteoCambiado += (_, total) =>
            {
                notificacionesPendientes = total;
                botonNotificaciones?.Invalidate();
            };
            notificacionesForm.SinLeerCambiado += (_, sinLeer) => botonCampana.Conteo = sinLeer;
            notificacionesForm.NavegarSolicitado += (_, clave) => Navegar(clave);
            formularios["Notificaciones"] = notificacionesForm;

            var configuracion = new ConfiguracionForm();
            configuracion.CerrarSesionSolicitado += (_, _) => botonCerrarSesion?.PerformClick();
            configuracion.VincularTelegramSolicitado += async (_, _) =>
            {
                MessageBox.Show(this, "La ventana de vinculación con Telegram se agregará pronto.", "Telegram",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                await configuracion.RefrescarTelegramAsync();
            };
            formularios["Configuracion"] = configuracion;

            alertaService.OnAlerta += AlertaRecibida;

            temporizadorNotificaciones.Tick += async (_, _) =>
            {
                if (formularioActivo != notificacionesForm)
                {
                    await notificacionesForm.RecargarAsync();
                }
            };
            Shown += async (_, _) =>
            {
                temporizadorNotificaciones.Start();
                await CargarUsuarioAsync();
                await notificacionesForm.RecargarAsync();
            };

            AbrirFormulario(formularios["Dashboard"]);
            SeleccionarBoton(botonesMenu[0]);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            temporizadorNotificaciones.Stop();
            try
            {
                dashboard.DesconectarMqttAsync().Wait(TimeSpan.FromSeconds(2));
            }
            catch
            {
            }
            base.OnFormClosing(e);
        }

        private async Task CargarUsuarioAsync()
        {
            try
            {
                var perfil = await ApiPerfil.ObtenerAsync();
                string nombre = $"{perfil.Nombre} {perfil.Apellido}".Trim();
                chipUsuario.Establecer(
                    EnTitulo(nombre.Length > 0 ? nombre : usuarioActual),
                    EnTitulo(string.IsNullOrWhiteSpace(perfil.Rol) ? "Usuario" : perfil.Rol!));
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
            {
                chipUsuario.Establecer(EnTitulo(usuarioActual), "Usuario");
            }
        }

        private static string EnTitulo(string texto) =>
            Colombia.TextInfo.ToTitleCase(texto.Trim().ToLower(Colombia));

        private void Navegar(string clave)
        {
            if (!formularios.TryGetValue(clave, out var formulario))
            {
                MessageBox.Show(this, "Esta pantalla todavía no está disponible en la versión de escritorio.", "Notificaciones",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            AbrirFormulario(formulario);
            var boton = botonesMenu.FirstOrDefault(b => (b.Tag as string) == clave);
            if (boton != null)
            {
                SeleccionarBoton(boton);
            }
        }

        private Panel CrearSidebar()
        {
            var panelSidebar = new PanelConDobleBuffer
            {
                Dock = DockStyle.Left,
                Width = AnchoSidebar,
                BackColor = Tema.Blanco,
                BorderStyle = BorderStyle.None
            };
            panelSidebar.Paint += (_, e) =>
            {
                using var pen = new Pen(Tema.BordeSuave);
                e.Graphics.DrawLine(pen, panelSidebar.ClientSize.Width - 1, 0,
                    panelSidebar.ClientSize.Width - 1, panelSidebar.ClientSize.Height);
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 8,
                BackColor = Tema.Blanco,
                Padding = new Padding(0, 0, 1, 10),
                Margin = new Padding(0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 1F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 13F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));

            panelMarca = CrearPanelMarca();

            var menu = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                BackColor = Tema.Blanco,
                Padding = new Padding(0, 10, 0, 10),
                Margin = new Padding(0)
            };
            menuSidebar = menu;
            menu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            (string Clave, string Texto)[] opciones =
            {
                ("Dashboard", "Inicio"),
                ("Alertas", "Alertas"),
                ("Inventario", "Inventario"),
                ("Conexiones", "Conexiones")
            };
            menu.RowCount = opciones.Length + 1;
            for (int i = 0; i < opciones.Length; i++)
            {
                menu.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
                var boton = CrearBotonMenu(opciones[i].Texto, opciones[i].Clave);
                menu.Controls.Add(boton, 0, i);
                botonesMenu.Add(boton);
            }
            menu.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var separadorSuperior = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Tema.BordeSuave,
                Margin = new Padding(0)
            };

            var separadorInferior = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Tema.Blanco,
                Margin = new Padding(0)
            };
            separadorInferior.Paint += (_, e) =>
            {
                using var pen = new Pen(Tema.BordeSuave);
                int margen = sidebarColapsado ? 12 : 16;
                e.Graphics.DrawLine(pen, margen, 6, separadorInferior.Width - margen, 6);
            };

            var botonNotif = CrearBotonInferior("Notificaciones", "Notificaciones");
            botonNotificaciones = botonNotif;
            var botonPerfil = CrearBotonInferior("Perfil", "Perfil");
            var botonConfiguracion = CrearBotonInferior("Configuración", "Configuracion");
            var botonCerrar = CrearBotonCerrarSesion();

            layout.Controls.Add(panelMarca, 0, 0);
            layout.Controls.Add(menu, 0, 1);
            layout.Controls.Add(separadorSuperior, 0, 2);
            layout.Controls.Add(botonNotif, 0, 3);
            layout.Controls.Add(botonPerfil, 0, 4);
            layout.Controls.Add(botonConfiguracion, 0, 5);
            layout.Controls.Add(separadorInferior, 0, 6);
            layout.Controls.Add(botonCerrar, 0, 7);
            panelSidebar.Controls.Add(layout);

            return panelSidebar;
        }

        private Button CrearBotonInferior(string texto, string clave)
        {
            var boton = CrearBotonMenu(texto, clave);
            boton.Dock = DockStyle.Fill;
            boton.Margin = new Padding(0, 1, 0, 1);
            botonesMenu.Add(boton);
            return boton;
        }

        private Button CrearBotonCerrarSesion()
        {
            var botonCerrar = new BotonSinFoco
            {
                Dock = DockStyle.Fill,
                Text = string.Empty,
                AccessibleName = "Cerrar sesión",
                FlatStyle = FlatStyle.Flat,
                BackColor = Tema.Blanco,
                Cursor = Cursors.Hand,
                TabStop = false,
                UseVisualStyleBackColor = false,
                Margin = new Padding(0)
            };
            botonCerrar.FlatAppearance.BorderSize = 0;
            botonCerrar.FlatAppearance.MouseOverBackColor = FondoRojo;
            botonCerrar.FlatAppearance.MouseDownBackColor = FondoRojo;
            botonCerrar.MouseEnter += (_, _) => { cerrarEnHover = true; botonCerrar.Invalidate(); };
            botonCerrar.MouseLeave += (_, _) => { cerrarEnHover = false; botonCerrar.Invalidate(); };
            botonCerrar.Paint += (_, e) => DibujarBotonCerrar(botonCerrar, e.Graphics);
            botonCerrar.Click += (_, _) =>
            {
                var loginForm = new LoginForm();
                Application.Exit();
            };
            botonCerrarSesion = botonCerrar;
            return botonCerrar;
        }

        private Panel CrearPanelMarca()
        {
            var panel = new PanelConDobleBuffer
            {
                Dock = DockStyle.Fill,
                BackColor = Tema.Blanco,
                Margin = new Padding(0)
            };

            panel.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                const int lado = 42;
                int x = sidebarColapsado ? (panel.Width - lado) / 2 : 22;
                int y = (panel.Height - lado) / 2;

                using (var ruta = Iconos.Redondeado(new RectangleF(x, y, lado, lado), 10))
                using (var fondo = new SolidBrush(VerdeMarca))
                {
                    g.FillPath(fondo, ruta);
                }
                Iconos.Dibujar(g, Icono.Brote, new RectangleF(x + 10, y + 10, 22, 22), Color.White, 2F);

                if (!sidebarColapsado)
                {
                    int textoX = x + lado + 14;
                    using var fuenteNombre = new Font("Segoe UI", 12.5F, FontStyle.Bold);
                    using var fuenteSena = new Font("Segoe UI", 9.5F, FontStyle.Regular);
                    TextRenderer.DrawText(g, "AgroSoft", fuenteNombre, new Rectangle(textoX, y - 5, panel.Width - textoX - 8, 30), Tema.TextoOscuro, Tema.Blanco, TextoMenu);
                    TextRenderer.DrawText(g, "SENA", fuenteSena, new Rectangle(textoX, y + 24, panel.Width - textoX - 8, 20), GrisMarca, Tema.Blanco, TextoMenu);
                }

                using var pen = new Pen(Tema.BordeSuave);
                g.DrawLine(pen, 0, panel.Height - 1, panel.Width, panel.Height - 1);
            };

            return panel;
        }

        private Button CrearBotonMenu(string texto, string claveFormulario)
        {
            var boton = new BotonSinFoco
            {
                Dock = DockStyle.Fill,
                Text = string.Empty,
                AccessibleName = texto,
                Tag = claveFormulario,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Tema.TextoOscuro,
                BackColor = Tema.Blanco,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                TabStop = false,
                Margin = new Padding(0, 1, 0, 1)
            };
            boton.FlatAppearance.BorderSize = 0;
            if (claveFormulario == "Alertas")
            {
                botonAlertas = boton;
            }
            ActualizarEstiloBoton(boton);

            boton.Click += (_, _) =>
            {
                if (formularios.TryGetValue(claveFormulario, out var formHijo))
                {
                    AbrirFormulario(formHijo);
                    SeleccionarBoton(boton);
                }
            };
            boton.MouseEnter += (_, _) =>
            {
                botonesEnHover.Add(boton);
                ActualizarEstiloBoton(boton);
            };
            boton.MouseLeave += (_, _) =>
            {
                botonesEnHover.Remove(boton);
                ActualizarEstiloBoton(boton);
            };
            boton.Paint += (_, e) => DibujarBotonMenu(boton, texto, claveFormulario, e.Graphics);

            return boton;
        }

        private Panel CrearAreaContenido(out Panel host, out Label titulo)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Tema.FondoGeneral,
                BorderStyle = BorderStyle.None
            };

            var barraSuperior = new Panel
            {
                Dock = DockStyle.Top,
                Height = 90,
                BackColor = Tema.Blanco,
                Padding = new Padding(28, 0, 24, 0)
            };
            barraSuperior.Paint += (_, e) =>
            {
                using var pen = new Pen(Tema.BordeSuave);
                e.Graphics.DrawLine(pen, 0, barraSuperior.Height - 1,
                    barraSuperior.Width, barraSuperior.Height - 1);
            };

            var layoutBarra = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                BackColor = Tema.Blanco,
                Margin = new Padding(0)
            };
            layoutBarra.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44F));
            layoutBarra.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layoutBarra.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layoutBarra.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layoutBarra.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layoutBarra.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var hamburguesa = new BotonSinFoco
            {
                Anchor = AnchorStyles.None,
                Size = new Size(36, 36),
                Text = string.Empty,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Tema.TextoOscuro,
                BackColor = Tema.Blanco,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                TabStop = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(0, 0, 8, 0),
                AccessibleName = "Alternar menú lateral"
            };
            hamburguesa.FlatAppearance.BorderSize = 0;
            hamburguesa.FlatAppearance.MouseOverBackColor = Tema.VerdeSuave;
            hamburguesa.FlatAppearance.MouseDownBackColor = Tema.VerdeSuave;
            hamburguesa.Click += (_, _) => AlternarSidebar();
            hamburguesa.Paint += (_, e) =>
            Iconos.Dibujar(e.Graphics, Icono.Menu, new RectangleF(8, 8, 20, 20), Tema.TextoOscuro);
            toolTipMenu.SetToolTip(hamburguesa, "Alternar menú lateral");

            titulo = new Label
            {
                Dock = DockStyle.Fill,
                Text = string.Empty,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Tema.TextoOscuro,
                TextAlign = ContentAlignment.MiddleLeft,
                Visible = false
            };
            var botonReportar = new BotonRedondeado
            {
                Text = "Reportar novedad",
                IconoBoton = Icono.Alerta,
                ColorFondo = Color.FromArgb(255, 243, 224),
                ColorHover = Color.FromArgb(255, 224, 178),
                ColorTexto = Color.FromArgb(234, 88, 12),
                Font = new Font("Segoe UI Semibold", 10.5F),
                Radio = 12,
                Size = new Size(190, 42),
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, 0, 14, 0),
                BackColor = Tema.Blanco
            };
            botonReportar.Click += async (_, _) => await notificacionesForm.ReportarNovedadAsync(this);

            botonCampana.Anchor = AnchorStyles.Right;
            botonCampana.Margin = new Padding(0, 0, 10, 0);
            botonCampana.Click += (_, _) => Navegar("Notificaciones");
            toolTipMenu.SetToolTip(botonCampana, "Notificaciones");

            chipUsuario.Anchor = AnchorStyles.Right;
            chipUsuario.Margin = new Padding(0);
            chipUsuario.Establecer(EnTitulo(usuarioActual), string.Empty);
            chipUsuario.Click += (_, _) => Navegar("Perfil");
            toolTipMenu.SetToolTip(chipUsuario, "Ver perfil");

            layoutBarra.Controls.Add(hamburguesa, 0, 0);
            layoutBarra.Controls.Add(titulo, 1, 0);
            layoutBarra.Controls.Add(botonReportar, 2, 0);
            layoutBarra.Controls.Add(botonCampana, 3, 0);
            layoutBarra.Controls.Add(chipUsuario, 4, 0);
            barraSuperior.Controls.Add(layoutBarra);

            host = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Tema.FondoGeneral,
                BorderStyle = BorderStyle.None
            };

            panel.Controls.Add(host);
            panel.Controls.Add(barraSuperior);
            return panel;
        }

        private Form CrearVista(string titulo, string descripcion)
        {
            var form = new Form
            {
                Text = titulo,
                BackColor = Tema.FondoGeneral,
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.Manual,
                TopLevel = false,
                Dock = DockStyle.Fill,
                Visible = false
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Tema.FondoGeneral,
                Padding = new Padding(28, 24, 28, 28),
                Margin = new Padding(0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var encabezado = new Label
            {
                Dock = DockStyle.Fill,
                Text = titulo,
                ForeColor = Tema.TextoOscuro,
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };
            var subtitulo = new Label
            {
                Dock = DockStyle.Fill,
                Text = descripcion,
                ForeColor = Tema.TextoMuted,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft
            };

            var tarjeta = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Tema.Blanco,
                Padding = new Padding(22),
                Margin = new Padding(0, 12, 0, 0)
            };
            tarjeta.Paint += (_, e) =>
            {
                using var pen = new Pen(Tema.BordeSuave);
                e.Graphics.DrawRectangle(pen, 0, 0,
                    Math.Max(0, tarjeta.ClientSize.Width - 1),
                    Math.Max(0, tarjeta.ClientSize.Height - 1));
            };

            var contenidoTarjeta = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Tema.Blanco,
                Margin = new Padding(0)
            };
            contenidoTarjeta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            contenidoTarjeta.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            contenidoTarjeta.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var tituloTarjeta = new Label
            {
                Dock = DockStyle.Fill,
                Text = titulo,
                ForeColor = Tema.TextoOscuro,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };
            var textoTarjeta = new Label
            {
                Dock = DockStyle.Fill,
                Text = $"Bienvenido a la vista de {titulo}. Aquí se mostrará la información principal relacionada con esta sección.",
                ForeColor = Color.FromArgb(75, 88, 80),
                Font = new Font("Segoe UI", 10.5F, FontStyle.Regular),
                TextAlign = ContentAlignment.TopLeft,
                Padding = new Padding(0, 8, 0, 0)
            };
            contenidoTarjeta.Controls.Add(tituloTarjeta, 0, 0);
            contenidoTarjeta.Controls.Add(textoTarjeta, 0, 1);
            tarjeta.Controls.Add(contenidoTarjeta);

            layout.Controls.Add(encabezado, 0, 0);
            layout.Controls.Add(subtitulo, 0, 1);
            layout.Controls.Add(tarjeta, 0, 2);
            form.Controls.Add(layout);

            return form;
        }

        private void SeleccionarBoton(Button boton)
        {
            botonActivo = boton;
            foreach (var item in botonesMenu)
            {
                ActualizarEstiloBoton(item);
                item.Invalidate();
            }
        }

        public void AbrirFormulario(Form formHijo)
        {
            if (formHijo == alertasForm)
            {
                alertasNoLeidas = 0;
                botonAlertas?.Invalidate();
            }

            if (formularioActivo == formHijo)
            {
                tituloVista.Text = formHijo.Text;
                return;
            }

            if (formularioActivo != null)
            {
                formularioActivo.Hide();
            }

            formHijo.TopLevel = false;
            formHijo.FormBorderStyle = FormBorderStyle.None;
            formHijo.Dock = DockStyle.Fill;

            if (formHijo.Parent != hostVistas)
            {
                hostVistas.Controls.Add(formHijo);
            }

            formHijo.Show();
            formHijo.BringToFront();
            formularioActivo = formHijo;
            tituloVista.Text = formHijo.Text;
        }

        private void AlertaRecibida(Alerta alerta)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(() =>
                {
                    if (IsDisposed || !IsHandleCreated || formularioActivo == alertasForm)
                    {
                        return;
                    }

                    alertasNoLeidas++;
                    botonAlertas?.Invalidate();
                }));
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void ActualizarEstiloBoton(Button b)
        {
            bool esActivo = b == botonActivo;
            bool hover = botonesEnHover.Contains(b);

            b.BackColor = esActivo ? FondoActivo : hover ? FondoHover : Tema.Blanco;
            b.FlatAppearance.MouseOverBackColor = esActivo ? FondoActivo : FondoHover;
            b.FlatAppearance.MouseDownBackColor = FondoActivo;
        }

        private static Icono IconoDe(string clave) => clave switch
        {
            "Dashboard" => Icono.Casa,
            "Alertas" => Icono.Triangulo,
            "Inventario" => Icono.Paquete,
            "Conexiones" => Icono.Enchufe,
            "Notificaciones" => Icono.Campana,
            "Perfil" => Icono.Usuario,
            "Configuracion" => Icono.Engranaje,
            _ => Icono.Ninguno
        };

        private void DibujarBotonMenu(Button boton, string texto, string clave, Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            bool activo = boton == botonActivo;
            bool inferior = OpcionesInferiores.Contains(clave);
            var color = activo ? VerdeMarca : Tema.TextoOscuro;

            const float lado = 20F;
            float x = sidebarColapsado ? (boton.ClientSize.Width - lado) / 2F : (inferior ? 30F : 22F);
            float y = (boton.ClientSize.Height - lado) / 2F;
            Iconos.Dibujar(g, IconoDe(clave), new RectangleF(x, y, lado, lado), color, 1.8F);

            if (!sidebarColapsado)
            {
                int textoX = (int)(x + lado + 16);
                using var fuente = new Font("Segoe UI", 11F, inferior ? FontStyle.Bold : FontStyle.Regular);
                TextRenderer.DrawText(g, texto, fuente,
                    new Rectangle(textoX, 0, boton.ClientSize.Width - textoX - 56, boton.ClientSize.Height),
                    color, boton.BackColor, TextoMenu);
            }

            int conteo = clave == "Alertas" ? alertasNoLeidas : clave == "Notificaciones" ? notificacionesPendientes : 0;
            if (conteo > 0)
            {
                DibujarInsignia(g, boton, conteo);
            }
        }

        private void DibujarInsignia(Graphics g, Button boton, int conteo)
        {
            string texto = conteo > 99 ? "99+" : conteo.ToString(CultureInfo.InvariantCulture);
            using var fuente = new Font("Segoe UI", sidebarColapsado ? 7F : 8F, FontStyle.Bold);
            var medida = TextRenderer.MeasureText(g, texto, fuente, Size.Empty, TextFormatFlags.NoPadding);
            float alto = sidebarColapsado ? 16F : 20F;
            float ancho = Math.Max(alto, medida.Width + 10F);
            float x = sidebarColapsado ? boton.ClientSize.Width / 2F + 2F : boton.ClientSize.Width - ancho - 22F;
            float y = sidebarColapsado ? 6F : (boton.ClientSize.Height - alto) / 2F;

            using (var ruta = Iconos.Redondeado(new RectangleF(x, y, ancho, alto), alto / 2F))
            using (var fondo = new SolidBrush(RojoCerrar))
            {
                g.FillPath(fondo, ruta);
            }
            TextRenderer.DrawText(g, texto, fuente, new Rectangle((int)x, (int)y, (int)ancho, (int)alto), Color.White, RojoCerrar,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void DibujarBotonCerrar(Button boton, Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var fondo = cerrarEnHover ? FondoRojo : Tema.Blanco;
            const float lado = 20F;
            float x = sidebarColapsado ? (boton.ClientSize.Width - lado) / 2F : 30F;
            float y = (boton.ClientSize.Height - lado) / 2F;
            Iconos.Dibujar(g, Icono.Salir, new RectangleF(x, y, lado, lado), RojoCerrar, 1.8F);

            if (sidebarColapsado)
            {
                return;
            }

            int textoX = (int)(x + lado + 16);
            using var fuente = new Font("Segoe UI", 11F, FontStyle.Bold);
            TextRenderer.DrawText(g, "Cerrar sesión", fuente,
                new Rectangle(textoX, 0, boton.ClientSize.Width - textoX - 12, boton.ClientSize.Height),
                RojoCerrar, fondo, TextoMenu);
        }

        private void AlternarSidebar()
        {
            sidebarColapsado = !sidebarColapsado;
            sidebar.Width = sidebarColapsado ? AnchoSidebarColapsado : AnchoSidebar;

            foreach (Button boton in botonesMenu)
            {
                boton.Invalidate();
                toolTipMenu.SetToolTip(boton, sidebarColapsado ? boton.AccessibleName ?? string.Empty : string.Empty);
            }

            if (botonCerrarSesion != null)
            {
                toolTipMenu.SetToolTip(botonCerrarSesion, sidebarColapsado ? "Cerrar sesión" : string.Empty);
                botonCerrarSesion.Invalidate();
            }

            panelMarca?.Invalidate();
            menuSidebar?.PerformLayout();
            sidebar.Invalidate(true);
            hostVistas.PerformLayout();
            hostVistas.Invalidate(true);
        }

        private TableLayoutPanel? menuSidebar;

        private static string ObtenerFuenteIconos()
        {
            using var fuentes = new InstalledFontCollection();
            foreach (FontFamily familia in fuentes.Families)
            {
                if (familia.Name == "Segoe MDL2 Assets")
                {
                    return familia.Name;
                }
            }

            return "Segoe UI Symbol";
        }

        private sealed class PanelConDobleBuffer : Panel
        {
            public PanelConDobleBuffer()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
            }
        }

        private sealed class BotonSinFoco : Button
        {
            protected override bool ShowFocusCues => false;
        }
    }
}