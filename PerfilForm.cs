using System.Drawing.Drawing2D;

namespace Trabajo_Janier
{
    public class PerfilForm : Form
    {
        private static readonly Color Fondo = Color.FromArgb(247, 249, 246);
        private static readonly Color Texto = Color.FromArgb(22, 48, 31);
        private static readonly Color Gris = Color.FromArgb(95, 111, 100);
        private static readonly Color Linea = Color.FromArgb(221, 230, 223);
        private static readonly Color Verde = Color.FromArgb(44, 122, 64);
        private static readonly Color VerdeHover = Color.FromArgb(34, 104, 54);
        private static readonly Color VerdeSuave = Color.FromArgb(225, 239, 229);
        private static readonly Color FondoBadge = Color.FromArgb(220, 242, 226);
        private static readonly Color Hover = Color.FromArgb(235, 245, 238);
        private static readonly Color Rojo = Color.FromArgb(185, 28, 28);

        private const TextFormatFlags Centro = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        private const TextFormatFlags Izquierda = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

        private readonly PanelDoble vista = new() { Dock = DockStyle.Fill, BackColor = Fondo };
        private readonly PanelDoble edicion = new() { Dock = DockStyle.Fill, BackColor = Fondo, AutoScroll = true, Visible = false };
        private readonly TarjetaBlanca tarjetaResumen = new();
        private readonly TarjetaBlanca tarjetaInfo = new();
        private readonly TarjetaBlanca tarjetaEdicion = new();
        private readonly Label lblEstadoVista = new();
        private readonly Label lblError = new();

        private readonly BotonRedondeado btnEditar = new()
        {
            Text = "Editar",
            IconoBoton = Icono.Lapiz,
            ColorFondo = Color.White,
            ColorHover = Hover,
            ColorBorde = Linea,
            ColorTexto = Texto,
            Font = new Font("Segoe UI Semibold", 10F),
            Radio = 10,
            Size = new Size(104, 40)
        };

        private readonly BotonRedondeado btnAtras = new()
        {
            IconoBoton = Icono.Atras,
            ColorFondo = Fondo,
            ColorHover = Hover,
            ColorTexto = Texto,
            Radio = 10,
            Size = new Size(36, 36)
        };

        private readonly BotonRedondeado btnGuardar = new()
        {
            Text = "Guardar cambios",
            ColorFondo = Verde,
            ColorHover = VerdeHover,
            ColorTexto = Color.White,
            Font = new Font("Segoe UI Semibold", 11F),
            Radio = 12
        };

        private readonly BotonRedondeado btnCancelar = new()
        {
            Text = "Cancelar",
            ColorFondo = Color.White,
            ColorHover = Hover,
            ColorBorde = Linea,
            ColorTexto = Texto,
            Font = new Font("Segoe UI Semibold", 11F),
            Radio = 12
        };

        private readonly CampoRedondeado campoNombre = new(Icono.Ninguno, "Nombre y apellido", false);
        private readonly CampoRedondeado campoTelefono = new(Icono.Ninguno, "Ingresa tu teléfono", false);
        private readonly CampoRedondeado campoUbicacion = new(Icono.Ninguno, "Ej: Pitalito, Huila", false);
        private readonly TarjetaAccesoBiometrico tarjetaRostro = new(Icono.Rostro, "Rostro", true);
        private readonly TarjetaAccesoBiometrico tarjetaVoz = new(Icono.Microfono, "Voz", false);
        private readonly TarjetaAccesoBiometrico tarjetaPostura = new(Icono.Postura, "Postura", false);

        private PerfilUsuario? perfil;
        private EstadoRostroUsuario estadoRostro = new(false, null);
        private bool cargando;

        public PerfilForm()
        {
            Text = "Perfil";
            BackColor = Fondo;
            FormBorderStyle = FormBorderStyle.None;
            TopLevel = false;

            ConstruirVista();
            ConstruirEdicion();

            Controls.Add(edicion);
            Controls.Add(vista);

            VisibleChanged += async (_, _) =>
            {
                if (Visible)
                {
                    MostrarVista();
                    await CargarAsync();
                }
            };
        }

        private IWin32Window Dueno => (IWin32Window?)TopLevelControl ?? this;

        private void ConstruirVista()
        {
            var titulo = new Label
            {
                Text = "Mi Perfil",
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Texto,
                BackColor = Fondo,
                AutoSize = true,
                Location = new Point(24, 24)
            };

            btnEditar.BackColor = Fondo;
            btnEditar.Click += (_, _) => AbrirEdicion();

            lblEstadoVista.AutoSize = false;
            lblEstadoVista.Font = new Font("Segoe UI", 10F);
            lblEstadoVista.ForeColor = Rojo;
            lblEstadoVista.BackColor = Fondo;
            lblEstadoVista.Visible = false;

            tarjetaResumen.Paint += PintarResumen;
            tarjetaInfo.Paint += PintarInfo;

            vista.Controls.AddRange(new Control[] { titulo, btnEditar, tarjetaResumen, tarjetaInfo, lblEstadoVista });
            vista.Resize += (_, _) => AcomodarVista();
            AcomodarVista();
        }

        private void AcomodarVista()
        {
            const int margen = 28;
            const int anchoResumen = 360;
            int ancho = vista.ClientSize.Width;
            btnEditar.Location = new Point(Math.Max(margen, ancho - margen - btnEditar.Width), 24);
            tarjetaResumen.SetBounds(margen, 86, anchoResumen, 280);
            int x = margen + anchoResumen + 18;
            tarjetaInfo.SetBounds(x, 86, Math.Max(320, ancho - x - margen), 280);
            lblEstadoVista.SetBounds(margen, 380, Math.Max(200, ancho - margen * 2), 40);
        }

        private void ConstruirEdicion()
        {
            btnAtras.Location = new Point(24, 26);
            btnAtras.BackColor = Fondo;
            btnAtras.Click += (_, _) => MostrarVista();

            var titulo = new Label
            {
                Text = "Editar Perfil",
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Texto,
                BackColor = Fondo,
                AutoSize = true,
                Location = new Point(66, 24)
            };

            tarjetaEdicion.SetBounds(60, 84, 480, 712);
            tarjetaEdicion.Paint += PintarEdicion;

            AgregarCampo("Nombre completo", true, campoNombre, 112);
            AgregarCampo("Teléfono", false, campoTelefono, 190);
            AgregarCampo("Ubicación", false, campoUbicacion, 268);
            campoNombre.Caja.MaxLength = 160;
            campoTelefono.Caja.MaxLength = 20;
            campoUbicacion.Caja.MaxLength = 150;

            tarjetaRostro.SetBounds(20, 442, 140, 168);
            tarjetaVoz.SetBounds(170, 442, 140, 168);
            tarjetaPostura.SetBounds(320, 442, 140, 168);
            tarjetaRostro.CambiarClick += async (_, _) => await CapturarRostroAsync();
            tarjetaRostro.EliminarClick += async (_, _) => await EliminarRostroAsync();

            lblError.SetBounds(20, 618, 440, 24);
            lblError.Font = new Font("Segoe UI", 9F);
            lblError.ForeColor = Rojo;
            lblError.BackColor = Color.White;
            lblError.TextAlign = ContentAlignment.MiddleCenter;
            lblError.Visible = false;

            btnGuardar.SetBounds(20, 648, 300, 44);
            btnGuardar.BackColor = Color.White;
            btnGuardar.Click += async (_, _) => await GuardarAsync();

            btnCancelar.SetBounds(330, 648, 130, 44);
            btnCancelar.BackColor = Color.White;
            btnCancelar.Click += (_, _) => MostrarVista();

            tarjetaEdicion.Controls.AddRange(new Control[] { tarjetaRostro, tarjetaVoz, tarjetaPostura, lblError, btnGuardar, btnCancelar });

            var espacioFinal = new Panel { Bounds = new Rectangle(0, 796, 10, 28), BackColor = Fondo };
            edicion.Controls.AddRange(new Control[] { btnAtras, titulo, tarjetaEdicion, espacioFinal });
        }

        private void AgregarCampo(string etiqueta, bool requerido, CampoRedondeado campo, int y)
        {
            tarjetaEdicion.Controls.Add(new EtiquetaCampo(etiqueta, requerido)
            {
                Bounds = new Rectangle(20, y, 440, 22),
                BackColor = Color.White
            });
            campo.BackColor = Color.White;
            campo.SetBounds(20, y + 24, 440, 42);
            tarjetaEdicion.Controls.Add(campo);
        }

        private string Inicial()
        {
            string nombre = perfil?.Nombre.Trim() ?? string.Empty;
            return nombre.Length > 0 ? nombre[..1].ToUpperInvariant() : "?";
        }

        private void DibujarAvatar(Graphics g, Rectangle circulo, float tamanoLetra)
        {
            using (var brocha = new SolidBrush(VerdeSuave))
            {
                g.FillEllipse(brocha, circulo);
            }
            using var fuente = new Font("Segoe UI", tamanoLetra, FontStyle.Bold);
            TextRenderer.DrawText(g, Inicial(), fuente, circulo, Verde, VerdeSuave, Centro);
        }

        private void PintarResumen(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = tarjetaResumen.Width;

            DibujarAvatar(g, new Rectangle((w - 88) / 2, 22, 88, 88), 26F);

            string nombre = perfil == null
                ? (cargando ? "Cargando..." : "—")
                : $"{perfil.Nombre} {perfil.Apellido}".Trim();

            using (var fuente = new Font("Segoe UI", 15F, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, nombre, fuente, new Rectangle(12, 120, w - 24, 32), Texto, Color.White, Centro);
            }

            if (perfil == null)
            {
                return;
            }

            using (var fuente = new Font("Segoe UI", 10F))
            {
                TextRenderer.DrawText(g, perfil.Correo, fuente, new Rectangle(12, 152, w - 24, 22), Gris, Color.White, Centro);
            }

            string rol = string.IsNullOrWhiteSpace(perfil.Rol) ? "Usuario" : perfil.Rol!;
            using (var fuenteBadge = new Font("Segoe UI Semibold", 9F))
            {
                var medida = TextRenderer.MeasureText(g, rol, fuenteBadge);
                var badge = new Rectangle((w - medida.Width - 22) / 2, 184, medida.Width + 22, 24);
                using (var ruta = Iconos.Redondeado(badge, 12))
                using (var brocha = new SolidBrush(FondoBadge))
                {
                    g.FillPath(brocha, ruta);
                }
                TextRenderer.DrawText(g, rol, fuenteBadge, badge, Verde, FondoBadge, Centro);
            }

            string verificacion = perfil.CorreoVerificado ? "Correo verificado" : "Correo sin verificar";
            var colorVerificacion = perfil.CorreoVerificado ? Verde : Gris;
            using (var fuente = new Font("Segoe UI", 9F))
            {
                var medida = TextRenderer.MeasureText(g, verificacion, fuente);
                int x = (w - medida.Width - 18) / 2;
                Iconos.Dibujar(g, Icono.Verificado, new RectangleF(x, 223, 14, 14), colorVerificacion, 2F);
                TextRenderer.DrawText(g, verificacion, fuente, new Rectangle(x + 18, 220, medida.Width + 4, 20), colorVerificacion, Color.White, Izquierda);
            }
        }

        private void PintarInfo(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = tarjetaInfo.Width;

            using (var fuente = new Font("Segoe UI", 14F, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, "Información personal", fuente, new Rectangle(22, 22, w - 44, 30), Texto, Color.White, Izquierda);
            }

            var filas = new (Icono Icono, string Etiqueta, string Valor)[]
            {
                (Icono.Correo, "Correo", perfil?.Correo ?? "—"),
                (Icono.Telefono, "Teléfono", string.IsNullOrWhiteSpace(perfil?.Telefono) ? "No registrado" : perfil!.Telefono),
                (Icono.Ubicacion, "Ubicación", string.IsNullOrWhiteSpace(perfil?.Ubicacion) ? "No registrada" : perfil!.Ubicacion!)
            };

            using var fuenteEtiqueta = new Font("Segoe UI", 9F);
            using var fuenteValor = new Font("Segoe UI", 11F);
            using var pen = new Pen(Linea);

            for (int i = 0; i < filas.Length; i++)
            {
                int y = 72 + i * 66;
                Iconos.Dibujar(g, filas[i].Icono, new RectangleF(22, y + 13, 18, 18), Gris, 1.8F);
                TextRenderer.DrawText(g, filas[i].Etiqueta, fuenteEtiqueta, new Rectangle(52, y, w - 74, 18), Gris, Color.White, Izquierda);
                TextRenderer.DrawText(g, filas[i].Valor, fuenteValor, new Rectangle(52, y + 18, w - 74, 26), Texto, Color.White, Izquierda);
                if (i < filas.Length - 1)
                {
                    g.DrawLine(pen, 22, y + 56, w - 22, y + 56);
                }
            }
        }

        private void PintarEdicion(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = tarjetaEdicion.Width;

            DibujarAvatar(g, new Rectangle((w - 76) / 2, 20, 76, 76), 22F);

            using (var pen = new Pen(Linea))
            {
                g.DrawLine(pen, 20, 348, w - 20, 348);
            }

            using (var fuente = new Font("Segoe UI", 13F, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, "Acceso biométrico", fuente, new Rectangle(20, 360, w - 40, 28), Texto, Color.White, Izquierda);
            }

            using (var fuente = new Font("Segoe UI", 9.5F))
            {
                TextRenderer.DrawText(g,
                    "Administra los datos que usas para iniciar sesión con tu rostro, voz o postura.",
                    fuente, new Rectangle(20, 392, w - 40, 40), Gris, Color.White,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            }
        }

        private async Task CargarAsync()
        {
            if (cargando)
            {
                return;
            }

            cargando = true;
            lblEstadoVista.Visible = false;
            RefrescarTodo();

            try
            {
                perfil = await ApiPerfil.ObtenerAsync();
                estadoRostro = await ApiPerfil.EstadoRostroAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                MostrarErrorVista("No se pudo conectar con el servidor. Verifica que el backend esté encendido.");
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.Text.Json.JsonException)
            {
                MostrarErrorVista($"No se pudo cargar tu perfil: {ex.Message}");
            }
            finally
            {
                cargando = false;
            }

            tarjetaRostro.Actualizar(estadoRostro.Configurado, estadoRostro.ActualizadoEn);
            RefrescarTodo();
        }

        private void RefrescarTodo()
        {
            tarjetaResumen.Invalidate();
            tarjetaInfo.Invalidate();
            tarjetaEdicion.Invalidate();
        }

        private void MostrarErrorVista(string mensaje)
        {
            lblEstadoVista.Text = mensaje;
            lblEstadoVista.Visible = true;
        }

        private void AbrirEdicion()
        {
            if (perfil == null)
            {
                return;
            }

            campoNombre.Caja.Text = $"{perfil.Nombre} {perfil.Apellido}".Trim();
            campoTelefono.Caja.Text = perfil.Telefono ?? string.Empty;
            campoUbicacion.Caja.Text = perfil.Ubicacion ?? string.Empty;
            tarjetaRostro.Actualizar(estadoRostro.Configurado, estadoRostro.ActualizadoEn);
            lblError.Visible = false;

            vista.Visible = false;
            edicion.Visible = true;
            edicion.AutoScrollPosition = Point.Empty;
            campoNombre.Caja.Focus();
        }

        private void MostrarVista()
        {
            edicion.Visible = false;
            vista.Visible = true;
            RefrescarTodo();
        }

        private void MostrarError(string mensaje)
        {
            lblError.Text = mensaje;
            lblError.Visible = true;
        }

        private void EstablecerOcupado(bool ocupado, string textoGuardar = "Guardando...")
        {
            btnGuardar.Enabled = !ocupado;
            btnCancelar.Enabled = !ocupado;
            btnAtras.Enabled = !ocupado;
            tarjetaRostro.Enabled = !ocupado;
            btnGuardar.Text = ocupado ? textoGuardar : "Guardar cambios";
            UseWaitCursor = ocupado;
        }

        private async Task GuardarAsync()
        {
            lblError.Visible = false;

            var partes = campoNombre.Caja.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (partes.Length < 2)
            {
                MostrarError("Escribe tu nombre y tu apellido.");
                return;
            }

            int cantidadNombres = partes.Length >= 4 ? 2 : 1;
            string nombre = string.Join(' ', partes.Take(cantidadNombres));
            string apellido = string.Join(' ', partes.Skip(cantidadNombres));
            string telefono = campoTelefono.Caja.Text.Trim();
            string ubicacion = campoUbicacion.Caja.Text.Trim();

            if (telefono.Any(c => !char.IsDigit(c) && c != ' ' && c != '+' && c != '-'))
            {
                MostrarError("El teléfono solo puede tener números.");
                return;
            }

            EstablecerOcupado(true);
            ResultadoOperacion resultado;
            try
            {
                resultado = await ApiPerfil.ActualizarAsync(nombre, apellido, telefono, ubicacion);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                resultado = new ResultadoOperacion(false, "No se pudo conectar con el servidor.");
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

            Sesion.Nombre = $"{nombre} {apellido}";
            MostrarVista();
            await CargarAsync();
            MessageBox.Show(Dueno, "Tus datos se actualizaron correctamente.", "Perfil", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task CapturarRostroAsync()
        {
            lblError.Visible = false;
            string[] fotos;

            using (var dialogo = new BiometriaForm(ModoBiometrico.Rostro, AccionCaptura.Registro))
            {
                var resultadoDialogo = dialogo.ShowDialog(Dueno);
                if (resultadoDialogo == DialogResult.Abort)
                {
                    MostrarError(dialogo.MensajeError);
                    return;
                }

                if (resultadoDialogo != DialogResult.OK || dialogo.Fotos.Length == 0)
                {
                    return;
                }

                fotos = dialogo.Fotos;
            }

            EstablecerOcupado(true, "Procesando rostro...");
            ResultadoOperacion resultado;
            try
            {
                resultado = await ApiAuth.GuardarRostroAsync(fotos);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                resultado = new ResultadoOperacion(false, "No se pudo conectar con el servidor.");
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

            await ActualizarEstadoRostroAsync();
            MessageBox.Show(Dueno, "Tu rostro quedó registrado. En unos segundos podrás iniciar sesión con tu correo y tu rostro.",
                "Acceso con rostro", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task EliminarRostroAsync()
        {
            var confirmacion = MessageBox.Show(Dueno,
                "¿Seguro que quieres eliminar tu rostro? Ya no podrás iniciar sesión con él hasta que lo registres otra vez.",
                "Eliminar rostro", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirmacion != DialogResult.Yes)
            {
                return;
            }

            lblError.Visible = false;
            EstablecerOcupado(true, "Eliminando...");
            ResultadoOperacion resultado;
            try
            {
                resultado = await ApiPerfil.EliminarRostroAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                resultado = new ResultadoOperacion(false, "No se pudo conectar con el servidor.");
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

            await ActualizarEstadoRostroAsync();
        }

        private async Task ActualizarEstadoRostroAsync()
        {
            try
            {
                estadoRostro = await ApiPerfil.EstadoRostroAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
            }
            tarjetaRostro.Actualizar(estadoRostro.Configurado, estadoRostro.ActualizadoEn);
        }
    }
}