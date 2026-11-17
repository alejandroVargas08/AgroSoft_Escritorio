using System.Drawing.Drawing2D;
using System.Net.Mail;

namespace Trabajo_Janier
{
    public class RegistroForm : Form
    {
        private static readonly Color Fondo = Color.FromArgb(247, 249, 246);
        private static readonly Color Texto = Color.FromArgb(22, 48, 31);
        private static readonly Color Gris = Color.FromArgb(95, 111, 100);
        private static readonly Color Linea = Color.FromArgb(221, 230, 223);
        private static readonly Color Verde = Color.FromArgb(44, 122, 64);
        private static readonly Color VerdeHover = Color.FromArgb(34, 104, 54);
        private static readonly Color FondoAviso = Color.FromArgb(236, 242, 237);

        private const int MargenX = 87;
        private const int AnchoContenido = 387;
        private const int Columna = 187;
        private const int Separacion = 13;

        private readonly PanelMarca panelMarca;
        private readonly PanelDoble derecho;
        private readonly Panel paso1;
        private readonly PanelDoble paso2;
        private readonly Panel grupoAprendiz;
        private readonly Panel grupoInstructor;
        private readonly Panel grupoAdministrador;

        private readonly CampoRedondeado campoNombre = new(Icono.Ninguno, "Carlos", false);
        private readonly CampoRedondeado campoApellido = new(Icono.Ninguno, "Rivera", false);
        private readonly CampoRedondeado campoIdentificacion = new(Icono.Ninguno, "Cédula o TI", false);
        private readonly CampoRedondeado campoTelefono = new(Icono.Ninguno, "3001234567", false);
        private readonly CampoRedondeado campoCorreo = new(Icono.Correo, "usuario@sena.edu.co", false);
        private readonly ComboRedondeado comboTipo = new();
        private readonly ComboRedondeado comboPrograma = new();
        private readonly CampoRedondeado campoCodigo = new(Icono.Ninguno, "Opcional", false);
        private readonly CampoRedondeado campoFichas = new(Icono.Ninguno, "Ej: 2873456, 2901234", false);
        private readonly CampoRedondeado campoCargo = new(Icono.Ninguno, "Ej: Coordinador", false);
        private readonly CampoRedondeado campoMotivo = new(Icono.Ninguno, "¿Por qué necesitas acceso?", false);
        private readonly CampoRedondeado campoPassword = new(Icono.Candado, "Mínimo 8 caracteres", true);
        private readonly CampoRedondeado campoConfirmar = new(Icono.Candado, "Repite la contraseña", true);
        private readonly TarjetaBiometrica tarjetaRostro = new(Icono.Rostro, "Rostro");
        private readonly TarjetaBiometrica tarjetaPostura = new(Icono.Postura, "Postura");
        private readonly TarjetaBiometrica tarjetaVoz = new(Icono.Microfono, "Voz");

        private readonly Label lblSubtitulo = new();
        private readonly Label lblError = new();
        private readonly LinkLabel lnkVolver = new();
        private readonly BotonRedondeado btnPrincipal;

        private int paso = 1;
        private string[]? fotosRostro;
        private bool arrastrando;
        private Point desplazamientoArrastre;

        public RegistroForm()
        {
            Text = "AgroSoft | Crear cuenta";
            ClientSize = new Size(1152, 720);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            ShowIcon = false;
            BackColor = Fondo;
            DoubleBuffered = true;

            panelMarca = new PanelMarca { Location = Point.Empty, Size = new Size(590, 720) };
            derecho = new PanelDoble { Location = new Point(590, 0), Size = new Size(562, 720), BackColor = Fondo };
            paso1 = new Panel { Bounds = new Rectangle(MargenX, 150, AnchoContenido, 392), BackColor = Fondo };
            paso2 = new PanelDoble { Bounds = new Rectangle(MargenX, 150, AnchoContenido, 392), BackColor = Fondo, Visible = false };
            grupoAprendiz = CrearGrupo();
            grupoInstructor = CrearGrupo();
            grupoAdministrador = CrearGrupo();
            btnPrincipal = new BotonRedondeado
            {
                Text = "Continuar",
                ColorFondo = Verde,
                ColorHover = VerdeHover,
                ColorTexto = Color.White,
                Font = new Font("Segoe UI Semibold", 12F),
                Radio = 18
            };

            ConstruirPaso1();
            ConstruirPaso2();
            ConstruirPanelDerecho();

            Controls.Add(panelMarca);
            Controls.Add(derecho);
            Load += async (_, _) => await CargarProgramas();
        }

        private static Panel CrearGrupo() => new()
        {
            Bounds = new Rectangle(0, 312, AnchoContenido, 78),
            BackColor = Fondo,
            Visible = false
        };

        private static void AgregarCampo(Control contenedor, string etiqueta, Control campo, int x, int y, int ancho, bool requerido)
        {
            contenedor.Controls.Add(new EtiquetaCampo(etiqueta, requerido) { Bounds = new Rectangle(x, y, ancho, 22) });
            campo.SetBounds(x, y + 22, ancho, 42);
            contenedor.Controls.Add(campo);
        }

        private void ConstruirPaso1()
        {
            AgregarCampo(paso1, "Nombre", campoNombre, 0, 0, Columna, true);
            AgregarCampo(paso1, "Apellido", campoApellido, Columna + Separacion, 0, Columna, true);
            AgregarCampo(paso1, "Identificación", campoIdentificacion, 0, 78, Columna, true);
            AgregarCampo(paso1, "Teléfono", campoTelefono, Columna + Separacion, 78, Columna, true);
            AgregarCampo(paso1, "Correo electrónico", campoCorreo, 0, 156, AnchoContenido, true);
            AgregarCampo(paso1, "Tipo de usuario", comboTipo, 0, 234, AnchoContenido, true);

            AgregarCampo(grupoAprendiz, "Programa de formación", comboPrograma, 0, 0, AnchoContenido, true);
            AgregarCampo(grupoInstructor, "Código de instructor", campoCodigo, 0, 0, Columna, false);
            AgregarCampo(grupoInstructor, "Fichas a cargo", campoFichas, Columna + Separacion, 0, Columna, false);
            AgregarCampo(grupoAdministrador, "Cargo", campoCargo, 0, 0, Columna, true);
            AgregarCampo(grupoAdministrador, "Motivo", campoMotivo, Columna + Separacion, 0, Columna, true);

            campoCodigo.Caja.MaxLength = 60;
            campoCargo.Caja.MaxLength = 120;
            campoMotivo.Caja.MaxLength = 500;

            paso1.Controls.AddRange(new Control[] { grupoAprendiz, grupoInstructor, grupoAdministrador });

            comboTipo.Combo.Items.AddRange(new object[] { "Aprendiz", "Instructor", "Administrador" });
            comboTipo.Combo.SelectedIndexChanged += (_, _) => MostrarGrupo();
            comboTipo.Combo.SelectedIndex = 0;
        }

        private void ConstruirPaso2()
        {
            AgregarCampo(paso2, "Contraseña", campoPassword, 0, 0, AnchoContenido, true);
            AgregarCampo(paso2, "Confirmar contraseña", campoConfirmar, 0, 78, AnchoContenido, true);

            var descripcion = new Label
            {
                Text = "Agrega tu rostro para iniciar sesión con tu correo sin escribir la contraseña. Es opcional.",
                Bounds = new Rectangle(0, 196, AnchoContenido, 38),
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Gris,
                BackColor = Fondo
            };

            tarjetaRostro.SetBounds(0, 240, 123, 100);
            tarjetaPostura.SetBounds(132, 240, 123, 100);
            tarjetaVoz.SetBounds(264, 240, 123, 100);
            tarjetaRostro.AgregarClick += (_, _) => CapturarRostro();
            tarjetaPostura.AgregarClick += (_, _) => AvisarPronto();
            tarjetaVoz.AgregarClick += (_, _) => AvisarPronto();

            var aviso = new Label
            {
                Text = "Tus fotos se guardan en el servidor de AgroSoft y solo se usan para reconocerte al iniciar sesión.",
                Bounds = new Rectangle(36, 352, 340, 40),
                Font = new Font("Segoe UI", 8F),
                ForeColor = Gris,
                BackColor = FondoAviso,
                TextAlign = ContentAlignment.MiddleLeft
            };

            paso2.Controls.AddRange(new Control[] { descripcion, tarjetaRostro, tarjetaPostura, tarjetaVoz, aviso });
            paso2.Paint += PintarPaso2;
        }

        private void ConstruirPanelDerecho()
        {
            lnkVolver.Bounds = new Rectangle(MargenX - 2, 24, 220, 24);
            lnkVolver.Font = new Font("Segoe UI Semibold", 10F);
            lnkVolver.LinkColor = Texto;
            lnkVolver.ActiveLinkColor = Verde;
            lnkVolver.VisitedLinkColor = Texto;
            lnkVolver.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkVolver.LinkClicked += (_, _) => Volver();

            var titulo = new Label
            {
                Text = "Crear cuenta",
                Bounds = new Rectangle(MargenX - 4, 50, AnchoContenido, 46),
                Font = new Font("Segoe UI", 21F, FontStyle.Bold),
                ForeColor = Texto,
                TextAlign = ContentAlignment.MiddleLeft
            };

            lblSubtitulo.Bounds = new Rectangle(MargenX - 2, 96, AnchoContenido, 24);
            lblSubtitulo.Font = new Font("Segoe UI", 11F);
            lblSubtitulo.ForeColor = Gris;

            lblError.Bounds = new Rectangle(MargenX, 544, AnchoContenido, 24);
            lblError.ForeColor = Tema.Rojo;
            lblError.Font = new Font("Segoe UI", 8.5F);
            lblError.TextAlign = ContentAlignment.MiddleCenter;
            lblError.Visible = false;

            btnPrincipal.SetBounds(MargenX, 570, AnchoContenido, 48);
            btnPrincipal.Click += async (_, _) => await Avanzar();

            const string textoLogin = "¿Ya tienes cuenta? Iniciar sesión";
            const string enlaceLogin = "Iniciar sesión";
            var lnkLogin = new LinkLabel
            {
                Text = textoLogin,
                Bounds = new Rectangle(MargenX, 626, AnchoContenido, 26),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11F),
                ForeColor = Gris,
                LinkColor = Verde,
                ActiveLinkColor = VerdeHover,
                VisitedLinkColor = Verde,
                LinkBehavior = LinkBehavior.HoverUnderline,
                LinkArea = new LinkArea(textoLogin.IndexOf(enlaceLogin, StringComparison.Ordinal), enlaceLogin.Length)
            };
            lnkLogin.LinkClicked += (_, _) => Close();

            var pie = new Label
            {
                Text = "© 2024 AgroSoft — SENA Colombia. Todos los derechos reservados.",
                Bounds = new Rectangle(0, 673, 562, 47),
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Gris,
                TextAlign = ContentAlignment.MiddleCenter
            };

            var cerrar = new Label
            {
                Text = "✕",
                Bounds = new Rectangle(522, 8, 32, 30),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11F),
                ForeColor = Gris,
                Cursor = Cursors.Hand
            };
            cerrar.MouseEnter += (_, _) => cerrar.ForeColor = Tema.Rojo;
            cerrar.MouseLeave += (_, _) => cerrar.ForeColor = Gris;
            cerrar.Click += (_, _) => Close();

            derecho.Controls.AddRange(new Control[]
            {
                lnkVolver, titulo, lblSubtitulo, paso1, paso2, lblError, btnPrincipal, lnkLogin, pie, cerrar
            });
            derecho.Paint += PintarDerecho;

            HabilitarArrastre(panelMarca);
            HabilitarArrastre(derecho);
            HabilitarArrastre(titulo);
            IrPaso(1);
        }

        private void PintarDerecho(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            const float ancho = (AnchoContenido - 6) / 2F;

            using (var barra1 = Iconos.Redondeado(new RectangleF(MargenX, 132, ancho, 5), 2.5F))
            using (var brocha1 = new SolidBrush(Verde))
            {
                g.FillPath(brocha1, barra1);
            }

            using (var barra2 = Iconos.Redondeado(new RectangleF(MargenX + ancho + 6, 132, ancho, 5), 2.5F))
            using (var brocha2 = new SolidBrush(paso == 2 ? Verde : Linea))
            {
                g.FillPath(brocha2, barra2);
            }

            using var pen = new Pen(Linea);
            g.DrawLine(pen, 0, 672, derecho.Width, 672);
        }

        private void PintarPaso2(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.NoPadding;

            using (var pen = new Pen(Linea))
            {
                g.DrawLine(pen, 0, 160, AnchoContenido, 160);
            }

            using var fuenteTitulo = new Font("Segoe UI Semibold", 10.5F);
            var medida = TextRenderer.MeasureText(g, "Acceso biométrico", fuenteTitulo, Size.Empty, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "Acceso biométrico", fuenteTitulo, new Point(0, 172), Texto, Fondo, flags);

            var colorBadge = Color.FromArgb(232, 240, 234);
            var badge = new Rectangle(medida.Width + 8, 171, 58, 20);
            using (var rutaBadge = Iconos.Redondeado(badge, 9))
            using (var brochaBadge = new SolidBrush(colorBadge))
            {
                g.FillPath(brochaBadge, rutaBadge);
            }

            using var fuenteBadge = new Font("Segoe UI", 7.5F);
            TextRenderer.DrawText(g, "Opcional", fuenteBadge, badge, Gris, colorBadge,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            using (var rutaAviso = Iconos.Redondeado(new RectangleF(0, 352, AnchoContenido, 40), 10))
            using (var brochaAviso = new SolidBrush(FondoAviso))
            {
                g.FillPath(brochaAviso, rutaAviso);
            }

            Iconos.Dibujar(g, Icono.Escudo, new RectangleF(12, 364, 16, 16), Gris, 1.8F);
        }

        private string TipoSeleccionado() => comboTipo.Combo.SelectedIndex switch
        {
            1 => "instructor",
            2 => "administrador",
            _ => "aprendiz"
        };

        private void MostrarGrupo()
        {
            string tipo = TipoSeleccionado();
            grupoAprendiz.Visible = tipo == "aprendiz";
            grupoInstructor.Visible = tipo == "instructor";
            grupoAdministrador.Visible = tipo == "administrador";
            lblError.Visible = false;
        }

        private void IrPaso(int numero)
        {
            paso = numero;
            paso1.Visible = numero == 1;
            paso2.Visible = numero == 2;
            lblSubtitulo.Text = numero == 1 ? "Paso 1 de 2 — Datos personales y formación" : "Paso 2 de 2 — Seguridad";
            btnPrincipal.Text = numero == 1 ? "Continuar" : "Crear cuenta";
            lnkVolver.Text = numero == 1 ? "‹  Volver al login" : "‹  Paso anterior";
            lblError.Visible = false;
            derecho.Invalidate();
            (numero == 1 ? campoNombre.Caja : campoPassword.Caja).Focus();
        }

        private void Volver()
        {
            if (paso == 2)
            {
                IrPaso(1);
                return;
            }
            Close();
        }

        private async Task Avanzar()
        {
            if (!btnPrincipal.Enabled)
            {
                return;
            }

            if (paso == 1)
            {
                string? problema = ValidarPaso1();
                if (problema != null)
                {
                    MostrarError(problema);
                    return;
                }
                IrPaso(2);
                return;
            }

            await CrearCuenta();
        }

        private static string Valor(CampoRedondeado campo) => campo.Caja.Text.Trim();

        private static bool Vacio(CampoRedondeado campo) => Valor(campo).Length == 0;

        private static bool EsCorreo(string valor) =>
            MailAddress.TryCreate(valor, out var direccion) && direccion.Address == valor;

        private string? ValidarPaso1()
        {
            if (Vacio(campoNombre) || Vacio(campoApellido) || Vacio(campoIdentificacion) || Vacio(campoTelefono) || Vacio(campoCorreo))
            {
                return "Completa todos los campos obligatorios.";
            }

            if (!EsCorreo(Valor(campoCorreo)))
            {
                return "Escribe un correo electrónico válido.";
            }

            string tipo = TipoSeleccionado();
            if (tipo == "aprendiz" && comboPrograma.Combo.SelectedItem is not ProgramaFormacion)
            {
                return comboPrograma.Combo.Items.OfType<ProgramaFormacion>().Any()
                    ? "Selecciona tu programa de formación."
                    : "No hay programas de formación disponibles. Pide al administrador que registre uno.";
            }

            if (tipo == "administrador" && (Vacio(campoCargo) || Vacio(campoMotivo)))
            {
                return "Escribe tu cargo y el motivo de la solicitud.";
            }

            return null;
        }

        private string? ValidarPaso2()
        {
            if (campoPassword.Caja.Text.Length < 8)
            {
                return "La contraseña debe tener mínimo 8 caracteres.";
            }

            if (campoPassword.Caja.Text != campoConfirmar.Caja.Text)
            {
                return "Las contraseñas no coinciden.";
            }

            return null;
        }

        private async Task CargarProgramas()
        {
            comboPrograma.Combo.Items.Clear();
            comboPrograma.Combo.Items.Add("Cargando programas...");
            comboPrograma.Combo.SelectedIndex = 0;

            try
            {
                var programas = await ApiAuth.ObtenerProgramasAsync();
                comboPrograma.Combo.Items.Clear();

                if (programas.Count == 0)
                {
                    comboPrograma.Combo.Items.Add("No hay programas activos registrados");
                    comboPrograma.Combo.SelectedIndex = 0;
                    return;
                }

                comboPrograma.Combo.Items.AddRange(programas.Cast<object>().ToArray());
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                comboPrograma.Combo.Items.Clear();
                comboPrograma.Combo.Items.Add("No se pudieron cargar los programas");
                comboPrograma.Combo.SelectedIndex = 0;
            }
        }

        private void CapturarRostro()
        {
            lblError.Visible = false;
            using var dialogo = new BiometriaForm(ModoBiometrico.Rostro, AccionCaptura.Registro);
            var resultado = dialogo.ShowDialog(this);

            if (resultado == DialogResult.Abort)
            {
                MostrarError(dialogo.MensajeError);
                return;
            }

            if (resultado == DialogResult.OK && dialogo.Fotos.Length > 0)
            {
                fotosRostro = dialogo.Fotos;
                tarjetaRostro.Agregado = true;
            }
        }

        private void AvisarPronto()
        {
            MessageBox.Show(this, "Este método estará disponible pronto.", "Acceso biométrico",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task CrearCuenta()
        {
            string? problema = ValidarPaso2();
            if (problema != null)
            {
                MostrarError(problema);
                return;
            }

            string tipo = TipoSeleccionado();
            var datos = new Dictionary<string, object?>
            {
                ["nombre"] = Valor(campoNombre),
                ["apellido"] = Valor(campoApellido),
                ["identificacion"] = Valor(campoIdentificacion),
                ["telefono"] = Valor(campoTelefono),
                ["email"] = Valor(campoCorreo),
                ["password"] = campoPassword.Caja.Text,
                ["tipoUsuario"] = tipo
            };

            if (tipo == "aprendiz" && comboPrograma.Combo.SelectedItem is ProgramaFormacion programa)
            {
                datos["programaFormacionId"] = programa.Id;
                datos["idFicha"] = programa.Ficha;
            }

            if (tipo == "instructor")
            {
                if (!Vacio(campoCodigo))
                {
                    datos["codigoInstructor"] = Valor(campoCodigo);
                }

                var fichas = Valor(campoFichas).Split(new[] { ',', ';', ' ' },
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (fichas.Length > 0)
                {
                    datos["fichasACargo"] = fichas;
                }
            }

            if (tipo == "administrador")
            {
                datos["cargo"] = Valor(campoCargo);
                datos["motivoSolicitud"] = Valor(campoMotivo);
            }

            if (fotosRostro != null)
            {
                datos["fotosRostro"] = fotosRostro;
            }

            lblError.Visible = false;
            EstablecerOcupado(true);
            ResultadoRegistro resultado;

            try
            {
                resultado = await ApiAuth.RegistrarAsync(datos);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                MostrarError("No se pudo conectar con el servidor. Verifica tu conexión.");
                return;
            }
            finally
            {
                EstablecerOcupado(false);
            }

            if (!resultado.Exitoso)
            {
                MostrarError(resultado.Mensaje);
                return;
            }

            string mensaje = resultado.RequiereAprobacion
                ? "Tu solicitud quedó pendiente. Un administrador debe aprobarla antes de que puedas iniciar sesión."
                : fotosRostro != null
                    ? "Tu cuenta fue creada. Ya puedes entrar con tu contraseña y, en unos segundos, también con tu correo y tu rostro."
                    : "Tu cuenta fue creada. Ya puedes iniciar sesión.";

            MessageBox.Show(this, mensaje, "Registro", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }

        private void EstablecerOcupado(bool ocupado)
        {
            btnPrincipal.Enabled = !ocupado;
            UseWaitCursor = ocupado;
            btnPrincipal.Text = ocupado
                ? (fotosRostro != null ? "Procesando tu rostro..." : "Creando cuenta...")
                : paso == 1 ? "Continuar" : "Crear cuenta";
        }

        private void MostrarError(string mensaje)
        {
            lblError.Text = mensaje;
            lblError.Visible = true;
        }

        private void HabilitarArrastre(Control control)
        {
            control.MouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    arrastrando = true;
                    desplazamientoArrastre = new Point(Cursor.Position.X - Left, Cursor.Position.Y - Top);
                }
            };
            control.MouseMove += (_, _) =>
            {
                if (arrastrando && MouseButtons == MouseButtons.Left)
                {
                    Location = new Point(Cursor.Position.X - desplazamientoArrastre.X,
                        Cursor.Position.Y - desplazamientoArrastre.Y);
                }
            };
            control.MouseUp += (_, _) => arrastrando = false;
        }
    }
}