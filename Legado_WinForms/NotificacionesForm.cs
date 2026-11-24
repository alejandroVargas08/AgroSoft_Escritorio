using System.Text.Json;

namespace Trabajo_Janier
{
    public class NotificacionesForm : Form
    {
        private const int Margen = 24;

        private static readonly (string Valor, string Texto)[] FiltrosLectura =
        {
            ("todas", "Todas"), ("sin_leer", "Sin leer"), ("leidas", "Leídas"), ("alertas", "Alertas")
        };

        private static readonly (string Valor, string Texto)[] FiltrosTipo =
        {
            ("todos", "Todos los tipos"), ("sensor", "Sensor"), ("stock", "Stock"), ("tarea", "Tarea"),
            ("diagnostico", "Diagnóstico"), ("novedad", "Novedad"), ("drone", "Drone")
        };

        private static readonly (string Valor, string Texto)[] FiltrosNovedad =
        {
            ("todas", "Todas"), ("pendiente", "Pendientes"), ("atendida", "Atendidas"), ("descartada", "Descartadas")
        };

        private readonly PanelDoble vista = new() { Dock = DockStyle.Fill, BackColor = EstiloInventario.Fondo, AutoScroll = true };
        private readonly Label titulo = new();
        private readonly Label subtitulo = new();
        private readonly PestanasNotificaciones pestanas = new();
        private readonly BotonRedondeado btnLeidas = CrearBotonContorno("Marcar todas como leídas", Icono.Check);
        private readonly BotonRedondeado btnAtender = CrearBotonContorno("Marcar alertas como atendidas", Icono.Check);
        private readonly BotonRedondeado btnReportar = new()
        {
            Text = "Reportar novedad",
            IconoBoton = Icono.Mas,
            ColorFondo = EstiloInventario.Verde,
            ColorHover = EstiloInventario.VerdeHover,
            ColorTexto = Color.White,
            Font = new Font("Segoe UI Semibold", 9.5F),
            Radio = 10,
            Size = new Size(170, 36)
        };
        private readonly List<ChipFiltro> chipsLectura = new();
        private readonly List<ChipFiltro> chipsTipo = new();
        private readonly List<ChipFiltro> chipsNovedad = new();
        private readonly Panel separadorChips = new() { BackColor = EstiloInventario.Linea, Size = new Size(1, 16) };
        private readonly Panel espacioFinal = new() { BackColor = EstiloInventario.Fondo, Size = new Size(10, 24) };
        private readonly List<Control> dinamicos = new();

        private List<NotificacionUsuario> notificaciones = new();
        private List<ElementoNotificacion> alertas = new();
        private List<NovedadApi> novedades = new();
        private string? errorNotificaciones;
        private string? errorNovedades;
        private string filtroLectura = "todas";
        private string filtroTipo = "todos";
        private string filtroNovedad = "todas";
        private bool cargando;

        public event EventHandler<int>? ConteoCambiado;
        public event EventHandler<int>? SinLeerCambiado;
        public event EventHandler<string>? NavegarSolicitado;

        public NotificacionesForm()
        {
            Text = "Notificaciones";
            BackColor = EstiloInventario.Fondo;
            FormBorderStyle = FormBorderStyle.None;
            TopLevel = false;

            titulo.Text = "Notificaciones";
            titulo.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            titulo.ForeColor = EstiloInventario.Texto;
            titulo.BackColor = EstiloInventario.Fondo;
            titulo.AutoSize = true;

            subtitulo.Font = new Font("Segoe UI", 10F);
            subtitulo.ForeColor = EstiloInventario.Gris;
            subtitulo.BackColor = EstiloInventario.Fondo;
            subtitulo.AutoSize = true;

            btnReportar.BackColor = EstiloInventario.Fondo;
            btnLeidas.Click += async (_, _) => await MarcarTodasLeidasAsync();
            btnAtender.Click += async (_, _) => await MarcarAlertasAtendidasAsync();
            btnReportar.Click += async (_, _) => await ReportarNovedadAsync();

            foreach (var (valor, texto) in FiltrosLectura)
            {
                var chip = new ChipFiltro(texto, valor);
                chip.Click += (_, _) => { filtroLectura = valor; Construir(); };
                chipsLectura.Add(chip);
            }
            foreach (var (valor, texto) in FiltrosTipo)
            {
                var chip = new ChipFiltro(texto, valor);
                chip.Click += (_, _) => { filtroTipo = valor; Construir(); };
                chipsTipo.Add(chip);
            }
            foreach (var (valor, texto) in FiltrosNovedad)
            {
                var chip = new ChipFiltro(texto, valor);
                chip.Click += (_, _) => { filtroNovedad = valor; Construir(); };
                chipsNovedad.Add(chip);
            }

            pestanas.CambioPestana += (_, _) =>
            {
                vista.AutoScrollPosition = Point.Empty;
                Construir();
            };

            vista.Controls.AddRange(new Control[] { titulo, subtitulo, btnLeidas, btnAtender, btnReportar, pestanas, separadorChips, espacioFinal });
            vista.Controls.AddRange(chipsLectura.ToArray<Control>());
            vista.Controls.AddRange(chipsTipo.ToArray<Control>());
            vista.Controls.AddRange(chipsNovedad.ToArray<Control>());
            vista.Resize += (_, _) => Acomodar();
            Controls.Add(vista);

            Construir();

            VisibleChanged += async (_, _) =>
            {
                if (Visible)
                {
                    await RecargarAsync();
                }
            };
        }

        private IWin32Window Dueno => (IWin32Window?)TopLevelControl ?? this;

        private static BotonRedondeado CrearBotonContorno(string texto, Icono icono)
        {
            var fuente = new Font("Segoe UI Semibold", 9.5F);
            return new BotonRedondeado
            {
                Text = texto,
                IconoBoton = icono,
                ColorFondo = Color.White,
                ColorHover = EstiloInventario.Hover,
                ColorBorde = EstiloInventario.Linea,
                ColorTexto = EstiloInventario.Texto,
                Font = fuente,
                Radio = 10,
                Size = new Size(TextRenderer.MeasureText(texto, fuente).Width + 52, 36),
                BackColor = EstiloInventario.Fondo
            };
        }

        private static bool EsFalloConsulta(Exception ex) =>
            ex is HttpRequestException or TaskCanceledException or InvalidOperationException or JsonException;

        public async Task RecargarAsync()
        {
            if (cargando)
            {
                return;
            }

            cargando = true;
            Construir();

            try
            {
                int usuarioId = await ApiInventario.MiUsuarioIdAsync();
                notificaciones = await ApiNotificaciones.NotificacionesAsync(usuarioId);
                errorNotificaciones = null;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                errorNotificaciones = "No se pudo conectar con el servidor. Verifica que el backend esté encendido.";
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
                errorNotificaciones = ex.Message;
            }

            alertas = await CargarAlertasAsync();

            try
            {
                novedades = await ApiNotificaciones.MisNovedadesAsync();
                errorNovedades = null;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                errorNovedades = "No se pudo conectar con el servidor.";
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
                novedades = new List<NovedadApi>();
                errorNovedades = ex.Message;
            }

            cargando = false;
            Construir();
        }

        private static async Task<List<ElementoNotificacion>> CargarAlertasAsync()
        {
            var lista = new List<ElementoNotificacion>();

            var sensores = new List<SensorApi>();
            try
            {
                sensores = await ApiNotificaciones.SensoresAsync();
            }
            catch (Exception ex) when (EsFalloConsulta(ex))
            {
            }

            try
            {
                foreach (var alerta in await ApiNotificaciones.SensorAlertasAsync())
                {
                    var sensor = sensores.FirstOrDefault(s => s.Id == alerta.SensorId);
                    string nombre = sensor?.NombreSensor ?? $"Sensor #{alerta.SensorId}";
                    string unidad = string.IsNullOrWhiteSpace(sensor?.Unidad) ? string.Empty : " " + sensor!.Unidad;
                    decimal desviacion = alerta.Umbral != 0 ? Math.Abs(alerta.Valor - alerta.Umbral) / Math.Abs(alerta.Umbral) : 0;

                    lista.Add(new ElementoNotificacion
                    {
                        Clave = $"sensor-{alerta.Id}",
                        SensorAlertaId = alerta.Id,
                        Categoria = "sensor",
                        EsAlerta = true,
                        Critica = desviacion > 0.2m,
                        Titulo = $"Lecturas fuera de rango en {nombre}",
                        Mensaje = "El sensor registró valores por fuera de los límites configurados.",
                        Detalle = $"{EstiloInventario.Numero(alerta.Valor)}{unidad} · umbral {EstiloInventario.Numero(alerta.Umbral)}{unidad}",
                        Fecha = alerta.FechaAlerta?.ToLocalTime() ?? DateTime.Now,
                        Destino = "Alertas"
                    });
                }
            }
            catch (Exception ex) when (EsFalloConsulta(ex))
            {
            }

            try
            {
                foreach (var insumo in await ApiNotificaciones.InsumosBajoStockAsync())
                {
                    lista.Add(new ElementoNotificacion
                    {
                        Clave = $"stock-{insumo.Id}",
                        Categoria = "stock",
                        EsAlerta = true,
                        Critica = insumo.StockDisponible <= 0,
                        Titulo = $"Stock bajo de {insumo.Nombre}",
                        Mensaje = "El insumo está por debajo del mínimo configurado.",
                        Detalle = $"Quedan {EstiloInventario.Numero(insumo.StockDisponible)} {insumo.UnidadUso} · mínimo {EstiloInventario.Numero(insumo.StockMinimo)} {insumo.UnidadUso}",
                        Fecha = DateTime.Now,
                        Destino = "Inventario"
                    });
                }
            }
            catch (Exception ex) when (EsFalloConsulta(ex))
            {
            }

            try
            {
                foreach (var tarea in (await ApiNotificaciones.MisTareasAsync()).Where(t => t.Vencida && t.Actividad != null))
                {
                    lista.Add(new ElementoNotificacion
                    {
                        Clave = $"tarea-{tarea.Id}",
                        Categoria = "tarea",
                        EsAlerta = true,
                        Critica = false,
                        Titulo = $"Tarea vencida: {tarea.Actividad!.Nombre}",
                        Mensaje = "La entrega sigue pendiente.",
                        Detalle = tarea.FechaLimite.HasValue ? $"Venció el {EstiloInventario.Fecha(tarea.FechaLimite)}" : "Sin fecha límite",
                        Fecha = tarea.FechaLimite?.ToLocalTime() ?? DateTime.Now,
                        Destino = "MisTareas"
                    });
                }
            }
            catch (Exception ex) when (EsFalloConsulta(ex))
            {
            }

            var atendidas = AlertasAtendidas.Cargar(Sesion.Correo);
            return lista.Where(a => !atendidas.Contains(a.Clave)).ToList();
        }

        private static ElementoNotificacion DesdeNotificacion(NotificacionUsuario n)
        {
            string categoria = EstiloNotificaciones.CategoriaDe(n.Tipo);
            return new ElementoNotificacion
            {
                Clave = $"n-{n.Id}",
                NotificacionId = n.Id,
                Categoria = categoria,
                Titulo = n.Titulo,
                Mensaje = n.Mensaje,
                Fecha = n.CreadoEn.ToLocalTime(),
                Leida = n.Leida,
                Destino = EstiloNotificaciones.DestinoDe(categoria)
            };
        }

        private int TotalPendientes() =>
            notificaciones.Count(n => !n.Leida) + alertas.Count + novedades.Count(n => n.Estado == "pendiente");

        private void Construir()
        {
            vista.SuspendLayout();

            foreach (var control in dinamicos)
            {
                vista.Controls.Remove(control);
                control.Dispose();
            }
            dinamicos.Clear();

            int sinLeer = notificaciones.Count(n => !n.Leida);
            int conteoNotificaciones = sinLeer + alertas.Count;
            int pendientes = novedades.Count(n => n.Estado == "pendiente");
            int total = conteoNotificaciones + pendientes;

            pestanas.EstablecerConteos(conteoNotificaciones, pendientes);
            subtitulo.Text = cargando && total == 0 ? "Cargando..." : total == 0 ? "Todo al día" : $"{total} sin leer";

            bool enNotificaciones = pestanas.Seleccionada == 0;
            foreach (var chip in chipsLectura)
            {
                chip.Visible = enNotificaciones;
                chip.Seleccionado = chip.Valor == filtroLectura;
            }
            foreach (var chip in chipsTipo)
            {
                chip.Visible = enNotificaciones;
                chip.Seleccionado = chip.Valor == filtroTipo;
            }
            foreach (var chip in chipsNovedad)
            {
                chip.Visible = !enNotificaciones;
                chip.Seleccionado = chip.Valor == filtroNovedad;
            }
            separadorChips.Visible = enNotificaciones;
            btnLeidas.Visible = enNotificaciones;
            btnAtender.Visible = enNotificaciones;
            btnReportar.Visible = !enNotificaciones;
            btnLeidas.Enabled = sinLeer > 0;
            btnAtender.Enabled = alertas.Count > 0;

            if (cargando && notificaciones.Count == 0 && alertas.Count == 0 && novedades.Count == 0)
            {
                dinamicos.Add(CrearMensaje("Cargando notificaciones..."));
            }
            else if (enNotificaciones)
            {
                ConstruirNotificaciones();
            }
            else
            {
                ConstruirNovedades();
            }

            foreach (var control in dinamicos)
            {
                vista.Controls.Add(control);
            }

            Acomodar();
            vista.ResumeLayout();
            ConteoCambiado?.Invoke(this, total);
            SinLeerCambiado?.Invoke(this, sinLeer);
        }

        private void ConstruirNotificaciones()
        {
            if (errorNotificaciones != null && notificaciones.Count == 0 && alertas.Count == 0)
            {
                dinamicos.Add(new EstadoVacio(Icono.Alerta, "No se pudieron cargar las notificaciones", errorNotificaciones));
                return;
            }

            var elementos = new List<ElementoNotificacion>();
            if (filtroLectura != "alertas")
            {
                elementos.AddRange(notificaciones
                    .Where(n => filtroLectura switch
                    {
                        "sin_leer" => !n.Leida,
                        "leidas" => n.Leida,
                        _ => true
                    })
                    .Select(DesdeNotificacion));
            }
            if (filtroLectura is "todas" or "alertas")
            {
                elementos.AddRange(alertas);
            }
            if (filtroTipo != "todos")
            {
                elementos = elementos.Where(el => el.Categoria == filtroTipo).ToList();
            }

            if (elementos.Count == 0)
            {
                dinamicos.Add(filtroLectura == "alertas"
                    ? new EstadoVacio(Icono.Verificado, "Sin alertas activas", "Todo está funcionando con normalidad")
                    : new EstadoVacio(Icono.Campana, "Sin notificaciones", "No hay notificaciones que coincidan con los filtros"));
                return;
            }

            string? grupoActual = null;
            foreach (var elemento in elementos.OrderByDescending(el => el.Fecha))
            {
                string grupo = Grupo(elemento.Fecha);
                if (grupo != grupoActual)
                {
                    dinamicos.Add(CrearGrupo(grupo));
                    grupoActual = grupo;
                }

                var tarjeta = new TarjetaNotificacion(elemento);
                tarjeta.Abrir += (_, _) => BeginInvoke(new Action(async () => await AbrirAsync(elemento)));
                tarjeta.Atender += (_, _) => BeginInvoke(new Action(async () => await AtenderAsync(elemento)));
                dinamicos.Add(tarjeta);
            }
        }

        private void ConstruirNovedades()
        {
            if (errorNovedades != null)
            {
                dinamicos.Add(new EstadoVacio(Icono.Alerta, "No se pudieron cargar tus novedades", errorNovedades));
                return;
            }

            var lista = novedades
                .Where(n => filtroNovedad == "todas" || n.Estado == filtroNovedad)
                .OrderByDescending(n => n.CreadoEn)
                .ToList();

            if (lista.Count == 0)
            {
                var vacio = new EstadoVacio(Icono.Alerta, "Sin novedades reportadas",
                    "Aquí aparecerán las novedades que reportes a tu instructor.", "Reportar novedad");
                vacio.Boton!.Click += (_, _) => BeginInvoke(new Action(async () => await ReportarNovedadAsync()));
                dinamicos.Add(vacio);
                return;
            }

            foreach (var novedad in lista)
            {
                dinamicos.Add(new TarjetaNovedad(novedad));
            }
        }

        private static string Grupo(DateTime fecha)
        {
            if (fecha.Date >= DateTime.Today)
            {
                return "HOY";
            }
            return fecha.Date == DateTime.Today.AddDays(-1) ? "AYER" : "ANTERIORES";
        }

        private static Label CrearGrupo(string texto) => new()
        {
            Text = texto,
            Font = new Font("Segoe UI Semibold", 8.5F),
            ForeColor = EstiloInventario.Gris,
            BackColor = EstiloInventario.Fondo,
            AutoSize = false,
            Height = 20,
            TextAlign = ContentAlignment.MiddleLeft
        };

        private static Label CrearMensaje(string texto) => new()
        {
            Text = texto,
            Font = new Font("Segoe UI", 10F),
            ForeColor = EstiloInventario.Gris,
            BackColor = EstiloInventario.Fondo,
            AutoSize = false,
            Height = 40,
            TextAlign = ContentAlignment.MiddleLeft
        };

        private void Acomodar()
        {
            int ancho = Math.Max(640, vista.ClientSize.Width - Margen * 2);
            int y = 22 + vista.AutoScrollPosition.Y;
            int derecha = Margen + ancho;

            titulo.Location = new Point(Margen - 3, y);
            if (pestanas.Seleccionada == 0)
            {
                btnAtender.Location = new Point(derecha - btnAtender.Width, y + 2);
                btnLeidas.Location = new Point(btnAtender.Left - 8 - btnLeidas.Width, y + 2);
            }
            else
            {
                btnReportar.Location = new Point(derecha - btnReportar.Width, y + 2);
            }
            y += 38;
            subtitulo.Location = new Point(Margen - 1, y);
            y += 34;

            pestanas.SetBounds(Margen, y, ancho, 38);
            y += 38 + 14;

            int x = Margen;
            if (pestanas.Seleccionada == 0)
            {
                foreach (var chip in chipsLectura)
                {
                    chip.Location = new Point(x, y);
                    x += chip.Width + 8;
                }
                separadorChips.Location = new Point(x + 2, y + 6);
                x += 13;
                foreach (var chip in chipsTipo)
                {
                    chip.Location = new Point(x, y);
                    x += chip.Width + 8;
                }
            }
            else
            {
                foreach (var chip in chipsNovedad)
                {
                    chip.Location = new Point(x, y);
                    x += chip.Width + 8;
                }
            }
            y += 28 + 16;

            foreach (var control in dinamicos)
            {
                if (control is TarjetaNovedad tarjetaNovedad)
                {
                    tarjetaNovedad.Ajustar(ancho);
                }
                control.SetBounds(Margen, y, ancho, control.Height);
                y += control.Height + (control is Label ? 6 : 10);
            }

            espacioFinal.Location = new Point(0, y);
        }

        private async Task AbrirAsync(ElementoNotificacion elemento)
        {
            if (elemento.NotificacionId is int id && !elemento.Leida)
            {
                int indice = notificaciones.FindIndex(n => n.Id == id);
                if (indice >= 0)
                {
                    notificaciones[indice] = notificaciones[indice] with { Leida = true };
                }
                Construir();

                try
                {
                    var resultado = await ApiNotificaciones.MarcarLeidaAsync(id);
                    if (!resultado.Exitoso)
                    {
                        await RecargarAsync();
                    }
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                }
            }

            IrA(elemento.Destino);
        }

        private void IrA(string? destino)
        {
            if (destino == null)
            {
                return;
            }

            if (destino == "#novedades")
            {
                pestanas.Seleccionada = 1;
                vista.AutoScrollPosition = Point.Empty;
                Construir();
                return;
            }

            NavegarSolicitado?.Invoke(this, destino);
        }

        private async Task AtenderAsync(ElementoNotificacion elemento)
        {
            alertas.Remove(elemento);
            Construir();
            await AtenderEnServidorAsync(new List<ElementoNotificacion> { elemento });
        }

        private async Task MarcarAlertasAtendidasAsync()
        {
            if (alertas.Count == 0)
            {
                return;
            }

            var lista = alertas.ToList();
            alertas.Clear();
            Construir();
            await AtenderEnServidorAsync(lista);
        }

        private async Task AtenderEnServidorAsync(List<ElementoNotificacion> lista)
        {
            AlertasAtendidas.Agregar(Sesion.Correo, lista.Where(a => a.SensorAlertaId == null).Select(a => a.Clave));

            bool fallo = false;
            foreach (var alerta in lista.Where(a => a.SensorAlertaId != null))
            {
                try
                {
                    var resultado = await ApiNotificaciones.AtenderSensorAlertaAsync(alerta.SensorAlertaId!.Value);
                    fallo |= !resultado.Exitoso;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                    fallo = true;
                }
            }

            if (fallo)
            {
                MessageBox.Show(Dueno, "Algunas alertas de sensores no se pudieron marcar como atendidas.", "Notificaciones",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                await RecargarAsync();
            }
        }

        private async Task MarcarTodasLeidasAsync()
        {
            var pendientes = notificaciones.Where(n => !n.Leida).Select(n => n.Id).ToList();
            if (pendientes.Count == 0)
            {
                return;
            }

            notificaciones = notificaciones.Select(n => n with { Leida = true }).ToList();
            Construir();

            try
            {
                var resultados = await Task.WhenAll(pendientes.Select(ApiNotificaciones.MarcarLeidaAsync));
                if (resultados.Any(r => !r.Exitoso))
                {
                    await RecargarAsync();
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                await RecargarAsync();
            }
        }

        public async Task ReportarNovedadAsync(IWin32Window? dueno = null)
        {
            using (var dialogo = new ReportarNovedadForm())
            {
                if (dialogo.ShowDialog(dueno ?? Dueno) != DialogResult.OK)
                {
                    return;
                }
            }

            MessageBox.Show(dueno ?? Dueno, "Tu novedad fue enviada a tu instructor.", "Reportar novedad",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            pestanas.Seleccionada = 1;
            filtroNovedad = "todas";
            await RecargarAsync();
        }
    }
}