namespace Trabajo_Janier
{
    public class ReportarNovedadForm : Form
    {
        private const int Ancho = 500;
        private const int Margen = 24;

        private static readonly (string Valor, string Titulo, string Subtitulo, Icono Icono)[] Tipos =
        {
            ("insumo_bajo", "Insumo por acabarse", "Producto próximo a agotarse", Icono.Paquete),
            ("herramienta_danada", "Herramienta dañada", "Equipo dañado o perdido", Icono.Llave),
            ("problema_cultivo", "Problema en el cultivo", "Enfermedad, plaga u otro", Icono.Hoja),
            ("otro", "Otro", "Cualquier otra novedad", Icono.Alerta)
        };

        private static readonly (string Valor, string Texto)[] Urgencias =
        {
            ("low", "Baja"), ("medium", "Media"), ("high", "Alta")
        };

        private static readonly string[] EstadosAbiertos = { "ASIGNADA", "EN_PROGRESO", "DEVUELTA" };

        private readonly Label lblTitulo = CrearEtiqueta("Reportar novedad", new Font("Segoe UI", 14F, FontStyle.Bold));
        private readonly Label lblTipo = CrearEtiqueta("Tipo de novedad");
        private readonly Label lblInsumo = CrearEtiqueta("Insumo");
        private readonly Label lblHerramienta = CrearEtiqueta("Herramienta");
        private readonly Label lblDescripcion = CrearEtiqueta("Descripción");
        private readonly Label lblUrgencia = CrearEtiqueta("Urgencia");
        private readonly Label lblTarea = CrearEtiqueta("Tarea relacionada (opcional)");
        private readonly Label lblError = CrearEtiqueta(string.Empty, new Font("Segoe UI", 9F), EstiloInventario.Rojo);

        private readonly ComboBox cmbInsumo = CrearCombo(ComboBoxStyle.DropDownList);
        private readonly ComboBox cmbHerramienta = CrearCombo(ComboBoxStyle.DropDown);
        private readonly ComboBox cmbTarea = CrearCombo(ComboBoxStyle.DropDownList);

        private readonly TextBox txtDescripcion = new()
        {
            Multiline = true,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10F),
            PlaceholderText = "Describe la novedad con el mayor detalle posible...",
            MaxLength = 1000,
            ScrollBars = ScrollBars.Vertical
        };

        private readonly BotonRedondeado btnCerrar = new()
        {
            IconoBoton = Icono.Cerrar,
            ColorFondo = Color.White,
            ColorHover = EstiloInventario.Hover,
            ColorTexto = EstiloInventario.Gris,
            Radio = 8,
            Size = new Size(30, 30)
        };

        private readonly BotonRedondeado btnEnviar = new()
        {
            Text = "Enviar novedad",
            ColorFondo = EstiloInventario.Verde,
            ColorHover = EstiloInventario.VerdeHover,
            ColorTexto = Color.White,
            Font = new Font("Segoe UI Semibold", 10.5F),
            Radio = 10
        };

        private readonly List<OpcionSeleccionable> opcionesTipo = new();
        private readonly List<OpcionSeleccionable> opcionesUrgencia = new();

        private string? tipo;
        private string urgencia = "medium";

        public ReportarNovedadForm()
        {
            Text = "Reportar novedad";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Color.White;
            DoubleBuffered = true;

            foreach (var opcion in Tipos)
            {
                var control = new OpcionSeleccionable(opcion.Valor, opcion.Titulo, opcion.Subtitulo, opcion.Icono, false);
                control.Elegida += (_, _) => ElegirTipo(opcion.Valor);
                opcionesTipo.Add(control);
            }

            foreach (var opcion in Urgencias)
            {
                var control = new OpcionSeleccionable(opcion.Valor, opcion.Texto, null, Icono.Ninguno, true);
                control.Elegida += (_, _) => ElegirUrgencia(opcion.Valor);
                opcionesUrgencia.Add(control);
            }
            ElegirUrgencia("medium");

            cmbTarea.Items.Add(new OpcionNovedad(0, "Ninguna"));
            cmbTarea.SelectedIndex = 0;

            btnCerrar.BackColor = Color.White;
            btnEnviar.BackColor = Color.White;
            btnCerrar.Click += (_, _) => DialogResult = DialogResult.Cancel;
            btnEnviar.Click += async (_, _) => await EnviarAsync();
            lblError.Visible = false;

            Controls.AddRange(new Control[]
            {
                lblTitulo, btnCerrar, lblTipo, lblInsumo, cmbInsumo, lblHerramienta, cmbHerramienta,
                lblDescripcion, txtDescripcion, lblUrgencia, lblTarea, cmbTarea, lblError, btnEnviar
            });
            Controls.AddRange(opcionesTipo.ToArray<Control>());
            Controls.AddRange(opcionesUrgencia.ToArray<Control>());

            Load += async (_, _) => await CargarCatalogosAsync();
            Acomodar();
        }

        private static Label CrearEtiqueta(string texto, Font? fuente = null, Color? color = null) => new()
        {
            Text = texto,
            Font = fuente ?? new Font("Segoe UI Semibold", 10F),
            ForeColor = color ?? EstiloInventario.Texto,
            BackColor = Color.White,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft
        };

        private static ComboBox CrearCombo(ComboBoxStyle estilo) => new()
        {
            DropDownStyle = estilo,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10F),
            BackColor = Color.White,
            ForeColor = EstiloInventario.Texto
        };

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(EstiloInventario.Linea);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            e.Graphics.DrawLine(pen, 0, 64, Width, 64);
        }

        private async Task CargarCatalogosAsync()
        {
            try
            {
                var insumos = await ApiInventario.InsumosAsync();
                foreach (var insumo in insumos.Where(i => i.TipoInsumo != "herramienta").OrderBy(i => i.Nombre))
                {
                    cmbInsumo.Items.Add(new OpcionNovedad(insumo.Id, insumo.Nombre));
                }
                foreach (var herramienta in insumos.Where(i => i.TipoInsumo == "herramienta").OrderBy(i => i.Nombre))
                {
                    cmbHerramienta.Items.Add(herramienta.Nombre);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
            {
            }

            try
            {
                var tareas = (await ApiNotificaciones.MisTareasAsync())
                    .Where(t => t.Actividad != null && EstadosAbiertos.Contains(t.Estado.ToUpperInvariant()))
                    .GroupBy(t => t.Actividad!.Id)
                    .Select(g => g.First().Actividad!);
                foreach (var actividad in tareas.OrderBy(a => a.Nombre))
                {
                    cmbTarea.Items.Add(new OpcionNovedad(actividad.Id, actividad.Nombre));
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
            {
            }
        }

        private void ElegirTipo(string valor)
        {
            tipo = valor;
            foreach (var opcion in opcionesTipo)
            {
                opcion.Seleccionada = opcion.Valor == valor;
            }
            Acomodar();
        }

        private void ElegirUrgencia(string valor)
        {
            urgencia = valor;
            foreach (var opcion in opcionesUrgencia)
            {
                opcion.Seleccionada = opcion.Valor == valor;
            }
        }

        private void Acomodar()
        {
            int ancho = Ancho - Margen * 2;
            int y = 18;

            lblTitulo.SetBounds(Margen, y, ancho - 40, 30);
            btnCerrar.Location = new Point(Ancho - Margen - btnCerrar.Width, y);
            y = 80;

            lblTipo.SetBounds(Margen, y, ancho, 22);
            y += 26;
            int anchoOpcion = (ancho - 10) / 2;
            for (int i = 0; i < opcionesTipo.Count; i++)
            {
                int fila = i / 2;
                int columna = i % 2;
                opcionesTipo[i].SetBounds(Margen + columna * (anchoOpcion + 10), y + fila * 84, anchoOpcion, 74);
            }
            y += 84 * 2 + 6;

            bool esInsumo = tipo == "insumo_bajo";
            bool esHerramienta = tipo == "herramienta_danada";
            lblInsumo.Visible = esInsumo;
            cmbInsumo.Visible = esInsumo;
            lblHerramienta.Visible = esHerramienta;
            cmbHerramienta.Visible = esHerramienta;
            if (esInsumo || esHerramienta)
            {
                var etiqueta = esInsumo ? lblInsumo : lblHerramienta;
                var combo = esInsumo ? cmbInsumo : cmbHerramienta;
                etiqueta.SetBounds(Margen, y, ancho, 22);
                y += 26;
                combo.SetBounds(Margen, y, ancho, 28);
                y += 42;
            }

            lblDescripcion.SetBounds(Margen, y, ancho, 22);
            y += 26;
            txtDescripcion.SetBounds(Margen, y, ancho, 70);
            y += 84;

            lblUrgencia.SetBounds(Margen, y, ancho, 22);
            y += 26;
            int anchoUrgencia = (ancho - 20) / 3;
            for (int i = 0; i < opcionesUrgencia.Count; i++)
            {
                opcionesUrgencia[i].SetBounds(Margen + i * (anchoUrgencia + 10), y, anchoUrgencia, 34);
            }
            y += 48;

            lblTarea.SetBounds(Margen, y, ancho, 22);
            y += 26;
            cmbTarea.SetBounds(Margen, y, ancho, 28);
            y += 44;

            if (lblError.Visible)
            {
                lblError.SetBounds(Margen, y, ancho, 36);
                y += 40;
            }

            btnEnviar.SetBounds(Margen, y, ancho, 42);
            y += 42 + 22;

            ClientSize = new Size(Ancho, y);
            Invalidate();
        }

        private void MostrarError(string mensaje)
        {
            lblError.Text = mensaje;
            lblError.Visible = true;
            Acomodar();
        }

        private void EstablecerOcupado(bool ocupado)
        {
            btnEnviar.Enabled = !ocupado;
            btnCerrar.Enabled = !ocupado;
            btnEnviar.Text = ocupado ? "Enviando..." : "Enviar novedad";
            UseWaitCursor = ocupado;
        }

        private async Task EnviarAsync()
        {
            lblError.Visible = false;
            Acomodar();

            if (tipo == null)
            {
                MostrarError("Elige el tipo de novedad.");
                return;
            }

            string descripcion = txtDescripcion.Text.Trim();
            if (descripcion.Length < 10)
            {
                MostrarError("Describe la novedad con al menos 10 caracteres.");
                return;
            }

            var cuerpo = new Dictionary<string, object?>
            {
                ["tipo"] = tipo,
                ["urgencia"] = urgencia,
                ["descripcion"] = descripcion
            };

            if (tipo == "insumo_bajo")
            {
                if (cmbInsumo.SelectedItem is not OpcionNovedad insumo)
                {
                    MostrarError("Elige el insumo que se está acabando.");
                    return;
                }
                cuerpo["insumoId"] = insumo.Id;
            }

            if (tipo == "herramienta_danada")
            {
                string herramienta = cmbHerramienta.Text.Trim();
                if (herramienta.Length == 0)
                {
                    MostrarError("Escribe o elige la herramienta dañada.");
                    return;
                }
                cuerpo["nombreHerramienta"] = herramienta;
            }

            if (cmbTarea.SelectedItem is OpcionNovedad tarea && tarea.Id > 0)
            {
                cuerpo["actividadId"] = tarea.Id;
            }

            EstablecerOcupado(true);
            ResultadoOperacion resultado;
            try
            {
                resultado = await ApiNotificaciones.ReportarNovedadAsync(cuerpo);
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

            DialogResult = DialogResult.OK;
        }

        private sealed record OpcionNovedad(int Id, string Texto)
        {
            public override string ToString() => Texto;
        }
    }
}