namespace Trabajo_Janier
{
    public class ConfiguracionForm : Form
    {
        private static readonly Color Fondo = Color.FromArgb(247, 249, 246);
        private static readonly Color Texto = Color.FromArgb(22, 48, 31);
        private static readonly Color Gris = Color.FromArgb(95, 111, 100);
        private static readonly Color Linea = Color.FromArgb(221, 230, 223);
        private static readonly Color Hover = Color.FromArgb(235, 245, 238);
        private static readonly Color Rojo = Color.FromArgb(185, 28, 28);
        private static readonly Color RojoSuave = Color.FromArgb(254, 242, 242);

        private const TextFormatFlags Izquierda = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        private const int AnchoTarjeta = 640;

        private static readonly (string Pregunta, string Respuesta)[] PreguntasAyuda =
        {
            ("¿Cómo registrar una nueva incidencia?",
             "Ve a Incidencias → Nueva Incidencia. Completa el título, tipo, severidad y unidad afectada."),
            ("¿Cómo funciona el sistema de alertas?",
             "Las alertas se generan automáticamente cuando un sensor supera sus umbrales o cuando el stock cae por debajo del mínimo."),
            ("¿Qué significa cada calidad de cosecha?",
             "Calidad A: producción premium para mercados selectivos. B: comercial estándar. C: industria o transformación."),
            ("¿Cómo vincular Telegram?",
             "Ve a Configuración → Vincular con Telegram. El código generado se ingresa en @AgroSoftSenaBot.")
        };

        private const string TextoPrivacidad =
            "AgroSoft es un sistema desarrollado por el SENA para la gestión agrícola de sus unidades de producción. " +
            "Los datos ingresados son de uso exclusivo para fines académicos y productivos del SENA. " +
            "Toda la información es tratada bajo los lineamientos de la Ley 1581 de 2012 de protección de datos personales de Colombia.\n\n" +
            "•  Los datos personales no son compartidos con terceros sin autorización explícita.\n" +
            "•  Puedes solicitar la eliminación de tus datos contactando al administrador del sistema.\n" +
            "•  El acceso al sistema requiere autenticación segura con soporte de verificación en dos pasos.\n" +
            "•  Las sesiones se cierran automáticamente por inactividad para proteger tu cuenta.";

        private readonly PanelDoble vista = new() { Dock = DockStyle.Fill, BackColor = Fondo, AutoScroll = true };
        private readonly PanelDoble ayuda = new() { Dock = DockStyle.Fill, BackColor = Fondo, AutoScroll = true, Visible = false };
        private readonly PanelDoble privacidad = new() { Dock = DockStyle.Fill, BackColor = Fondo, AutoScroll = true, Visible = false };

        private readonly TarjetaBlanca tarjetaSeguridad = new();
        private readonly TarjetaBlanca tarjetaNotificaciones = new();
        private readonly TarjetaBlanca tarjetaCuenta = new();
        private readonly InterruptorConfiguracion swDosPasos = new();

        private readonly BotonRedondeado btnTelegram = new()
        {
            Text = "Vincular",
            IconoBoton = Icono.Mensaje,
            ColorFondo = Color.White,
            ColorHover = Hover,
            ColorBorde = Linea,
            ColorTexto = Texto,
            Font = new Font("Segoe UI Semibold", 10F),
            Radio = 10,
            Size = new Size(124, 40)
        };

        private readonly FilaNotificacion[] notificaciones =
        {
            new("Alertas de sensores", p => p.Sensores, (p, v) => p.Sensores = v),
            new("Stock bajo", p => p.Stock, (p, v) => p.Stock = v),
            new("Actividades vencidas", p => p.Actividades, (p, v) => p.Actividades = v),
            new("Nuevas incidencias", p => p.Incidencias, (p, v) => p.Incidencias = v)
        };

        private PreferenciasNotificaciones preferencias = new();
        private EstadoTelegram estadoTelegram = new(false, false);
        private bool? dosPasos;
        private bool sinConexion;
        private bool cargando;

        public event EventHandler? VincularTelegramSolicitado;
        public event EventHandler? CerrarSesionSolicitado;

        public ConfiguracionForm()
        {
            Text = "Configuración";
            BackColor = Fondo;
            FormBorderStyle = FormBorderStyle.None;
            TopLevel = false;

            ConstruirVista();
            ConstruirSubpantalla(ayuda, "Centro de Ayuda",
                PreguntasAyuda.Select(p => new TarjetaTexto(p.Pregunta, p.Respuesta)).ToList());
            ConstruirSubpantalla(privacidad, "Privacidad y Seguridad",
                new List<TarjetaTexto> { new("AgroSoft — Política de Privacidad", TextoPrivacidad, "Última actualización: Enero 2024") });

            Controls.Add(privacidad);
            Controls.Add(ayuda);
            Controls.Add(vista);

            VisibleChanged += async (_, _) =>
            {
                if (Visible)
                {
                    MostrarPanel(vista);
                    await CargarAsync();
                }
            };
        }

        private IWin32Window Dueno => (IWin32Window?)TopLevelControl ?? this;

        private void ConstruirVista()
        {
            var titulo = new Label
            {
                Text = "Configuración",
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Texto,
                BackColor = Fondo,
                AutoSize = true,
                Location = new Point(24, 24)
            };

            tarjetaSeguridad.SetBounds(28, 84, AnchoTarjeta, 206);
            tarjetaSeguridad.Paint += PintarSeguridad;
            Colocar(tarjetaSeguridad, swDosPasos, 70);
            swDosPasos.Enabled = false;
            swDosPasos.CambioPorUsuario += async (_, _) => await CambiarDosPasosAsync();

            btnTelegram.BackColor = Color.White;
            btnTelegram.Location = new Point(AnchoTarjeta - 22 - btnTelegram.Width, 141);
            btnTelegram.Click += async (_, _) => await PulsarTelegramAsync();
            tarjetaSeguridad.Controls.Add(btnTelegram);

            tarjetaNotificaciones.SetBounds(28, 310, AnchoTarjeta, 268);
            tarjetaNotificaciones.Paint += PintarNotificaciones;
            for (int i = 0; i < notificaciones.Length; i++)
            {
                var fila = notificaciones[i];
                Colocar(tarjetaNotificaciones, fila.Interruptor, 64 + i * 52);
                fila.Interruptor.CambioPorUsuario += (_, _) => GuardarNotificacion(fila);
            }

            tarjetaCuenta.SetBounds(28, 598, AnchoTarjeta, 236);
            tarjetaCuenta.Paint += (_, e) => PintarTituloTarjeta(e.Graphics, "Cuenta");
            var filas = new[]
            {
                new FilaEnlaceConfiguracion(Icono.Ayuda, "Centro de ayuda", Texto, Hover, true),
                new FilaEnlaceConfiguracion(Icono.Escudo, "Política de privacidad", Texto, Hover, true),
                new FilaEnlaceConfiguracion(Icono.Salir, "Cerrar sesión", Rojo, RojoSuave, false)
            };
            filas[0].Click += (_, _) => MostrarPanel(ayuda);
            filas[1].Click += (_, _) => MostrarPanel(privacidad);
            filas[2].Click += (_, _) => CerrarSesionSolicitado?.Invoke(this, EventArgs.Empty);
            for (int i = 0; i < filas.Length; i++)
            {
                filas[i].SetBounds(12, 62 + i * 52, AnchoTarjeta - 24, 48);
                tarjetaCuenta.Controls.Add(filas[i]);
            }

            var espacioFinal = new Panel { Bounds = new Rectangle(0, 834, 10, 28), BackColor = Fondo };
            vista.Controls.AddRange(new Control[] { titulo, tarjetaSeguridad, tarjetaNotificaciones, tarjetaCuenta, espacioFinal });
        }

        private static void Colocar(Control tarjeta, InterruptorConfiguracion interruptor, int y)
        {
            interruptor.Location = new Point(AnchoTarjeta - 22 - interruptor.Width, y);
            tarjeta.Controls.Add(interruptor);
        }

        private void ConstruirSubpantalla(PanelDoble panel, string titulo, List<TarjetaTexto> tarjetas)
        {
            var atras = new BotonRedondeado
            {
                IconoBoton = Icono.Atras,
                ColorFondo = Fondo,
                ColorHover = Hover,
                ColorTexto = Texto,
                Radio = 10,
                Size = new Size(36, 36),
                Location = new Point(24, 26),
                BackColor = Fondo
            };
            atras.Click += (_, _) => MostrarPanel(vista);

            var etiqueta = new Label
            {
                Text = titulo,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Texto,
                BackColor = Fondo,
                AutoSize = true,
                Location = new Point(66, 24)
            };

            var espacioFinal = new Panel { BackColor = Fondo, Size = new Size(10, 28) };
            panel.Controls.Add(atras);
            panel.Controls.Add(etiqueta);
            panel.Controls.AddRange(tarjetas.ToArray<Control>());
            panel.Controls.Add(espacioFinal);

            void Acomodar()
            {
                int ancho = Math.Clamp(panel.ClientSize.Width - 88, 360, 840);
                int y = 84 + panel.AutoScrollPosition.Y;
                foreach (var tarjeta in tarjetas)
                {
                    tarjeta.Ajustar(ancho);
                    tarjeta.Location = new Point(60, y);
                    y += tarjeta.Height + 14;
                }
                espacioFinal.Location = new Point(0, y);
            }

            panel.Resize += (_, _) => Acomodar();
            Acomodar();
        }

        private static void PintarTituloTarjeta(Graphics g, string titulo)
        {
            using var fuente = new Font("Segoe UI", 14F, FontStyle.Bold);
            TextRenderer.DrawText(g, titulo, fuente, new Rectangle(22, 20, AnchoTarjeta - 44, 30), Texto, Color.White, Izquierda);
        }

        private void PintarSeguridad(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            PintarTituloTarjeta(g, "Privacidad y Seguridad");

            string subDosPasos = cargando ? "Consultando..."
                : sinConexion ? "Sin conexión con el servidor"
                : dosPasos.HasValue ? "Código por correo al iniciar sesión"
                : "No disponible en este servidor";

            string subTelegram = cargando ? "Consultando..."
                : sinConexion ? "Sin conexión con el servidor"
                : !estadoTelegram.Disponible ? "El bot no está activo en este servidor"
                : estadoTelegram.Vinculado ? "Tu cuenta está vinculada al bot"
                : "Recibe notificaciones en Telegram";

            int ancho = AnchoTarjeta - 190;
            using var fuenteFila = new Font("Segoe UI", 11F);
            using var fuenteSub = new Font("Segoe UI", 9F);
            using var pen = new Pen(Linea);

            TextRenderer.DrawText(g, "Verificación en dos pasos", fuenteFila, new Rectangle(22, 64, ancho, 22), Texto, Color.White, Izquierda);
            TextRenderer.DrawText(g, subDosPasos, fuenteSub, new Rectangle(22, 86, ancho, 18), Gris, Color.White, Izquierda);
            g.DrawLine(pen, 22, 124, AnchoTarjeta - 22, 124);
            TextRenderer.DrawText(g, "Vincular con Telegram", fuenteFila, new Rectangle(22, 140, ancho, 22), Texto, Color.White, Izquierda);
            TextRenderer.DrawText(g, subTelegram, fuenteSub, new Rectangle(22, 162, ancho, 18), Gris, Color.White, Izquierda);
        }

        private void PintarNotificaciones(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            PintarTituloTarjeta(g, "Notificaciones");
            using var fuente = new Font("Segoe UI", 11F);
            for (int i = 0; i < notificaciones.Length; i++)
            {
                TextRenderer.DrawText(g, notificaciones[i].Texto, fuente,
                    new Rectangle(22, 64 + i * 52, AnchoTarjeta - 120, 28), Texto, Color.White, Izquierda);
            }
        }

        private async Task CargarAsync()
        {
            if (cargando)
            {
                return;
            }

            cargando = true;
            sinConexion = false;
            preferencias = PreferenciasNotificaciones.Cargar(Sesion.Correo);
            foreach (var fila in notificaciones)
            {
                fila.Interruptor.Activo = fila.Leer(preferencias);
            }
            swDosPasos.Enabled = false;
            btnTelegram.Enabled = false;
            tarjetaSeguridad.Invalidate();

            try
            {
                var tareaTelegram = ApiConfiguracion.EstadoTelegramAsync();
                var tareaDosPasos = ApiConfiguracion.EstadoDosPasosAsync();
                estadoTelegram = await tareaTelegram;
                dosPasos = await tareaDosPasos;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                sinConexion = true;
                estadoTelegram = new EstadoTelegram(false, false);
                dosPasos = null;
            }
            finally
            {
                cargando = false;
            }

            ActualizarSeguridad();
        }

        private void ActualizarSeguridad()
        {
            swDosPasos.Activo = dosPasos == true;
            swDosPasos.Enabled = dosPasos.HasValue;
            btnTelegram.Text = estadoTelegram.Vinculado ? "Desvincular" : "Vincular";
            
            btnTelegram.Enabled = estadoTelegram.Disponible;
            btnTelegram.Invalidate();
            tarjetaSeguridad.Invalidate();
        }

        private async Task CambiarDosPasosAsync()
        {
            bool activar = swDosPasos.Activo;
            if (activar)
            {
                var confirmacion = MessageBox.Show(Dueno,
                    "Cada vez que inicies sesión te enviaremos un código a tu correo. ¿Activar la verificación en dos pasos?",
                    "Verificación en dos pasos", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (confirmacion != DialogResult.Yes)
                {
                    swDosPasos.Activo = false;
                    return;
                }
            }

            swDosPasos.Enabled = false;
            ResultadoOperacion resultado;
            try
            {
                resultado = await ApiConfiguracion.CambiarDosPasosAsync(activar);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                resultado = new ResultadoOperacion(false, "No se pudo conectar con el servidor.");
            }

            if (resultado.Exitoso)
            {
                dosPasos = activar;
            }
            else
            {
                MessageBox.Show(Dueno, resultado.Mensaje, "Verificación en dos pasos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            ActualizarSeguridad();
        }

        private async Task PulsarTelegramAsync()
        {
            if (!estadoTelegram.Vinculado)
            {
                VincularTelegramSolicitado?.Invoke(this, EventArgs.Empty);
                return;
            }

            var confirmacion = MessageBox.Show(Dueno,
                "¿Desvincular tu cuenta de Telegram? Dejarás de recibir notificaciones en el chat.",
                "Telegram", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirmacion != DialogResult.Yes)
            {
                return;
            }

            btnTelegram.Enabled = false;
            ResultadoOperacion resultado;
            try
            {
                resultado = await ApiConfiguracion.DesvincularTelegramAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                resultado = new ResultadoOperacion(false, "No se pudo conectar con el servidor.");
            }

            if (!resultado.Exitoso)
            {
                MessageBox.Show(Dueno, resultado.Mensaje, "Telegram", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            await RefrescarTelegramAsync();
        }

        public async Task RefrescarTelegramAsync()
        {
            try
            {
                estadoTelegram = await ApiConfiguracion.EstadoTelegramAsync();
                sinConexion = false;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                sinConexion = true;
            }
            ActualizarSeguridad();
        }

        private void GuardarNotificacion(FilaNotificacion fila)
        {
            fila.Escribir(preferencias, fila.Interruptor.Activo);
            try
            {
                preferencias.Guardar(Sesion.Correo);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                fila.Interruptor.Activo = !fila.Interruptor.Activo;
                fila.Escribir(preferencias, fila.Interruptor.Activo);
                MessageBox.Show(Dueno, "No se pudo guardar el cambio en este equipo.", "Notificaciones", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void MostrarPanel(PanelDoble panel)
        {
            vista.Visible = panel == vista;
            ayuda.Visible = panel == ayuda;
            privacidad.Visible = panel == privacidad;
            panel.AutoScrollPosition = Point.Empty;
        }

        private sealed class FilaNotificacion
        {
            public FilaNotificacion(string texto, Func<PreferenciasNotificaciones, bool> leer, Action<PreferenciasNotificaciones, bool> escribir)
            {
                Texto = texto;
                Leer = leer;
                Escribir = escribir;
            }

            public string Texto { get; }
            public Func<PreferenciasNotificaciones, bool> Leer { get; }
            public Action<PreferenciasNotificaciones, bool> Escribir { get; }
            public InterruptorConfiguracion Interruptor { get; } = new();
        }
    }
}