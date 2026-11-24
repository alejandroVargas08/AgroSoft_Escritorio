namespace Trabajo_Janier
{
    public class LoginForm : Form
    {
        private static readonly Color Fondo = Color.FromArgb(247, 249, 246);
        private static readonly Color Texto = Color.FromArgb(22, 48, 31);
        private static readonly Color Gris = Color.FromArgb(95, 111, 100);
        private static readonly Color Linea = Color.FromArgb(221, 230, 223);
        private static readonly Color Verde = Color.FromArgb(44, 122, 64);
        private static readonly Color VerdeHover = Color.FromArgb(34, 104, 54);

        private const int MargenX = 87;
        private const int AnchoContenido = 387;
        private const int FotosReferenciaRecomendadas = 120;

        private readonly CampoRedondeado campoCorreo;
        private readonly CampoRedondeado campoPassword;
        private readonly Label lblError;
        private readonly BotonRedondeado btnIngresar;
        private readonly BotonRedondeado btnRostro;
        private readonly BotonRedondeado btnPostura;
        private readonly BotonRedondeado btnVoz;
        private bool arrastrando;
        private Point desplazamientoArrastre;

        public LoginForm()
        {
            Text = "AgroSoft | Iniciar sesión";
            ClientSize = new Size(1152, 640);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            BackColor = Fondo;
            DoubleBuffered = true;

            campoCorreo = new CampoRedondeado(Icono.Correo, "usuario@sena.edu.co", false);
            campoPassword = new CampoRedondeado(Icono.Candado, "Contraseña", true);
            lblError = new Label();
            btnIngresar = new BotonRedondeado
            {
                Text = "Iniciar Sesión",
                ColorFondo = Verde,
                ColorHover = VerdeHover,
                ColorTexto = Color.White,
                Font = new Font("Segoe UI Semibold", 12F),
                Radio = 18
            };
            btnRostro = CrearBotonBiometrico("Rostro", Icono.Rostro);
            btnPostura = CrearBotonBiometrico("Postura", Icono.Postura);
            btnVoz = CrearBotonBiometrico("Voz", Icono.Microfono);

            ConstruirInterfaz();
        }

        private static BotonRedondeado CrearBotonBiometrico(string texto, Icono icono)
        {
            return new BotonRedondeado
            {
                Text = texto,
                IconoBoton = icono,
                ColorFondo = Color.White,
                ColorHover = Color.FromArgb(235, 245, 238),
                ColorBorde = Color.FromArgb(221, 230, 223),
                ColorTexto = Color.FromArgb(22, 48, 31),
                Font = new Font("Segoe UI Semibold", 10.5F),
                Radio = 14
            };
        }

        private void ConstruirInterfaz()
        {
            var izquierdo = new PanelMarca { Location = Point.Empty, Size = new Size(590, 640) };

            var derecho = new PanelDoble { Location = new Point(590, 0), Size = new Size(562, 640), BackColor = Fondo };
            derecho.Paint += PintarPanelDerecho;

            var titulo = CrearLabel("Bienvenido", new Font("Segoe UI", 21F, FontStyle.Bold), Texto, new Rectangle(MargenX - 4, 20, AnchoContenido, 46));
            var subtitulo = CrearLabel("Inicia sesión en tu cuenta", new Font("Segoe UI", 11F), Gris, new Rectangle(MargenX - 2, 66, AnchoContenido, 26));
            var etiquetaCorreo = CrearLabel("Correo electrónico", new Font("Segoe UI Semibold", 10.5F), Texto, new Rectangle(MargenX - 2, 115, AnchoContenido, 24));
            var etiquetaPassword = CrearLabel("Contraseña", new Font("Segoe UI Semibold", 10.5F), Texto, new Rectangle(MargenX - 2, 208, AnchoContenido, 24));

            campoCorreo.SetBounds(MargenX, 144, AnchoContenido, 46);
            campoPassword.SetBounds(MargenX, 235, AnchoContenido, 46);

            var lnkOlvido = new LinkLabel
            {
                Text = "¿Olvidaste tu contraseña?",
                Bounds = new Rectangle(MargenX, 298, AnchoContenido, 26),
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10.5F),
                LinkColor = Verde,
                ActiveLinkColor = VerdeHover,
                VisitedLinkColor = Verde,
                LinkBehavior = LinkBehavior.HoverUnderline
            };
            lnkOlvido.LinkClicked += (_, _) => MessageBox.Show(this,
                "Comunícate con el administrador del sistema para restablecer tu contraseña.",
                "Recuperación de acceso", MessageBoxButtons.OK, MessageBoxIcon.Information);

            btnIngresar.SetBounds(MargenX, 342, AnchoContenido, 52);
            btnIngresar.Click += async (_, _) => await IngresarConPassword();

            lblError.Bounds = new Rectangle(MargenX, 397, AnchoContenido, 32);
            lblError.ForeColor = Tema.Rojo;
            lblError.Font = new Font("Segoe UI", 8.5F);
            lblError.TextAlign = ContentAlignment.MiddleCenter;
            lblError.Visible = false;

            const int separacion = 12;
            int anchoBoton = (AnchoContenido - separacion * 2) / 3;
            btnRostro.SetBounds(MargenX, 452, anchoBoton, 46);
            btnPostura.SetBounds(MargenX + anchoBoton + separacion, 452, anchoBoton, 46);
            btnVoz.SetBounds(MargenX + (anchoBoton + separacion) * 2, 452, anchoBoton, 46);
            btnRostro.Click += async (_, _) => await IngresarBiometrico(ModoBiometrico.Rostro);
            btnPostura.Click += async (_, _) => await IngresarBiometrico(ModoBiometrico.Postura);
            btnVoz.Click += async (_, _) => await IngresarBiometrico(ModoBiometrico.Voz);

            const string textoRegistro = "¿No tienes cuenta? Regístrate aquí";
            const string enlaceRegistro = "Regístrate aquí";
            var lnkRegistro = new LinkLabel
            {
                Text = textoRegistro,
                Bounds = new Rectangle(MargenX, 520, AnchoContenido, 28),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11F),
                ForeColor = Gris,
                LinkColor = Verde,
                ActiveLinkColor = VerdeHover,
                VisitedLinkColor = Verde,
                LinkBehavior = LinkBehavior.HoverUnderline,
                LinkArea = new LinkArea(textoRegistro.IndexOf(enlaceRegistro, StringComparison.Ordinal), enlaceRegistro.Length)
            };
            lnkRegistro.LinkClicked += (_, _) => AbrirRegistro();

            var pie = CrearLabel("© 2024 AgroSoft — SENA Colombia. Todos los derechos reservados.",
                new Font("Segoe UI", 9.5F), Gris, new Rectangle(0, 595, 562, 40));
            pie.TextAlign = ContentAlignment.MiddleCenter;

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
                titulo, subtitulo, etiquetaCorreo, campoCorreo, etiquetaPassword, campoPassword, lnkOlvido,
                btnIngresar, lblError, btnRostro, btnPostura, btnVoz, lnkRegistro, pie, cerrar
            });

            Controls.Add(izquierdo);
            Controls.Add(derecho);

            campoCorreo.Caja.TextChanged += (_, _) => lblError.Visible = false;
            campoPassword.Caja.TextChanged += (_, _) => lblError.Visible = false;
            campoCorreo.Caja.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    campoPassword.Caja.Focus();
                }
            };
            campoPassword.Caja.KeyDown += async (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await IngresarConPassword();
                }
            };

            HabilitarArrastre(izquierdo);
            HabilitarArrastre(derecho);
            HabilitarArrastre(titulo);
            HabilitarArrastre(subtitulo);
        }

        private static Label CrearLabel(string texto, Font fuente, Color color, Rectangle limites)
        {
            return new Label
            {
                Text = texto,
                Font = fuente,
                ForeColor = color,
                Bounds = limites,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

        private void PintarPanelDerecho(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            const string texto = "o inicia sesión con";
            using var fuente = new Font("Segoe UI", 9.5F);
            var medida = TextRenderer.MeasureText(g, texto, fuente);
            int centro = MargenX + AnchoContenido / 2;
            const int y = 438;

            using var pen = new Pen(Linea);
            g.DrawLine(pen, MargenX, y, centro - medida.Width / 2 - 10, y);
            g.DrawLine(pen, centro + medida.Width / 2 + 10, y, MargenX + AnchoContenido, y);
            g.DrawLine(pen, 0, 594, 562, 594);
            TextRenderer.DrawText(g, texto, fuente, new Point(centro - medida.Width / 2, y - medida.Height / 2), Gris);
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

        private void AbrirRegistro()
        {
            lblError.Visible = false;
            Hide();
            using (var registro = new RegistroForm())
            {
                registro.ShowDialog();
            }
            Show();
        }

        private async Task IngresarConPassword()
        {
            if (!btnIngresar.Enabled)
            {
                return;
            }

            string correo = campoCorreo.Caja.Text.Trim();
            string password = campoPassword.Caja.Text;

            if (correo.Length == 0 || password.Length == 0)
            {
                MostrarError("Ingresa tu correo y contraseña.");
                return;
            }

            await ProcesarLogin(() => ApiAuth.LoginAsync(correo, password), true);
        }

        private async Task IngresarBiometrico(ModoBiometrico modo)
        {
            if (!btnIngresar.Enabled)
            {
                return;
            }

            if (modo != ModoBiometrico.Rostro)
            {
                MostrarError("Este método de acceso estará disponible pronto.");
                return;
            }

            string correo = campoCorreo.Caja.Text.Trim();
            if (correo.Length == 0)
            {
                MostrarError("Escribe tu correo para iniciar sesión con rostro.");
                campoCorreo.Caja.Focus();
                return;
            }

            if (!System.Net.Mail.MailAddress.TryCreate(correo, out var direccion) || direccion.Address != correo)
            {
                MostrarError("Escribe un correo electrónico válido.");
                campoCorreo.Caja.Focus();
                return;
            }

            lblError.Visible = false;
            string[] fotos;

            using (var dialogo = new BiometriaForm(modo, AccionCaptura.Login))
            {
                var resultado = dialogo.ShowDialog(this);

                if (resultado == DialogResult.Abort)
                {
                    MostrarError(dialogo.MensajeError);
                    return;
                }

                if (resultado != DialogResult.OK || dialogo.Fotos.Length == 0)
                {
                    return;
                }

                fotos = dialogo.Fotos;
            }

            await ProcesarLogin(() => ApiAuth.LoginRostroAsync(correo, fotos), false);
        }

        private async Task ProcesarLogin(Func<Task<ResultadoLogin>> accion, bool conPassword)
        {
            lblError.Visible = false;
            EstablecerOcupado(true);
            ResultadoLogin resultado;

            try
            {
                resultado = await accion();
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
                if (conPassword)
                {
                    campoPassword.Caja.Clear();
                    campoPassword.Caja.Focus();
                }
                return;
            }

            Sesion.Token = resultado.Token;
            Sesion.Nombre = resultado.Nombre;
            Sesion.Correo = resultado.Correo;
            campoPassword.Caja.Clear();

            if (conPassword)
            {
                await OfrecerRegistroRostro();
            }

            var principal = new Form1(resultado.Nombre);
            principal.Show();
            Hide();
        }

        private async Task OfrecerRegistroRostro()
        {
            try
            {
                if (await ApiAuth.TieneRostroAsync())
                {
                    return;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                return;
            }

            var respuesta = MessageBox.Show(this,
                "Tu cuenta no tiene rostro registrado. ¿Quieres registrarlo ahora para iniciar sesión con tu correo y tu rostro?",
                "Acceso con rostro", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (respuesta != DialogResult.Yes)
            {
                return;
            }

            var fotos = CapturarFotos(AccionCaptura.Registro);
            if (fotos == null)
            {
                return;
            }

            var envio = await EnviarFotos(() => ApiAuth.GuardarRostroAsync(fotos));
            MessageBox.Show(this,
                envio.Exitoso
                    ? "Tu rostro quedó registrado. En unos segundos podrás entrar con tu correo y el botón Rostro."
                    : envio.Mensaje,
                "Acceso con rostro", MessageBoxButtons.OK, envio.Exitoso ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private async Task ConfigurarReferencias()
        {
            EstadoReconocimiento estado;
            try
            {
                estado = await ApiAuth.EstadoReconocimientoAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or KeyNotFoundException)
            {
                return;
            }

            if (!estado.EsAdministrador || estado.FotosReferencia >= FotosReferenciaRecomendadas)
            {
                return;
            }

            string mensaje =
                "Para que el inicio con rostro sea seguro, AgroSoft necesita caras de referencia: personas que NO sean usuarios.\n\n" +
                $"Hay {estado.FotosReferencia} de {FotosReferenciaRecomendadas} fotos recomendadas (unas 3 personas). ¿Quieres capturar una persona ahora?";

            while (MessageBox.Show(this, mensaje, "Caras de referencia", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                var fotos = CapturarFotos(AccionCaptura.Referencia);
                if (fotos == null)
                {
                    return;
                }

                var envio = await EnviarFotos(() => ApiAuth.AgregarReferenciaAsync(fotos));
                if (!envio.Exitoso)
                {
                    MessageBox.Show(this, envio.Mensaje, "Caras de referencia", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                int total = estado.FotosReferencia;
                try
                {
                    total = (await ApiAuth.EstadoReconocimientoAsync()).FotosReferencia;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or KeyNotFoundException)
                {
                }

                mensaje = total >= FotosReferenciaRecomendadas
                    ? $"Ya hay {total} fotos de referencia, suficiente para empezar. ¿Quieres capturar otra persona para mejorar la seguridad?"
                    : $"Hay {total} de {FotosReferenciaRecomendadas} fotos de referencia recomendadas. ¿Quieres capturar otra persona?";
            }
        }

        private string[]? CapturarFotos(AccionCaptura accion)
        {
            using var dialogo = new BiometriaForm(ModoBiometrico.Rostro, accion);
            var resultado = dialogo.ShowDialog(this);

            if (resultado == DialogResult.Abort)
            {
                MessageBox.Show(this, dialogo.MensajeError, "Cámara", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }

            return resultado == DialogResult.OK && dialogo.Fotos.Length > 0 ? dialogo.Fotos : null;
        }

        private async Task<ResultadoOperacion> EnviarFotos(Func<Task<ResultadoOperacion>> envio)
        {
            UseWaitCursor = true;
            try
            {
                return await envio();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return new ResultadoOperacion(false, "No se pudo conectar con el servidor.");
            }
            finally
            {
                UseWaitCursor = false;
            }
        }

        private void EstablecerOcupado(bool ocupado)
        {
            btnIngresar.Enabled = !ocupado;
            btnRostro.Enabled = !ocupado;
            btnPostura.Enabled = !ocupado;
            btnVoz.Enabled = !ocupado;
            btnIngresar.Text = ocupado ? "Validando..." : "Iniciar Sesión";
        }

        private void MostrarError(string mensaje)
        {
            lblError.Text = mensaje;
            lblError.Visible = true;
        }
    }
}