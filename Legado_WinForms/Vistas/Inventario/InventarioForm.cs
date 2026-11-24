using System.Text.Json;
using static Trabajo_Janier.EstiloInventario;

namespace Trabajo_Janier
{
    public class InventarioForm : Form
    {
        private const int Margen = 24;

        private readonly PanelDoble vista = new() { Dock = DockStyle.Fill, BackColor = EstiloInventario.Fondo, AutoScroll = true };
        private readonly Label titulo = new();
        private readonly Label subtitulo = new();
        private readonly PestanasInventario pestanas = new("Insumos", "Almacenes", "Movimientos");
        private readonly CampoRedondeado campoBusqueda = new(Icono.Buscar, "Buscar insumos...", false);
        private readonly Label lblEstado = new();
        private readonly Panel espacioFinal = new() { BackColor = EstiloInventario.Fondo, Size = new Size(10, 24) };
        private readonly List<Control> tarjetas = new();

        private readonly BotonRedondeado btnRegistrar = new()
        {
            Text = "Registrar Movimiento",
            IconoBoton = Icono.Mas,
            ColorFondo = Color.White,
            ColorHover = EstiloInventario.Hover,
            ColorBorde = EstiloInventario.Linea,
            ColorTexto = EstiloInventario.Texto,
            Font = new Font("Segoe UI Semibold", 10F),
            Radio = 10
        };

        private List<InsumoInventario> insumos = new();
        private List<AlmacenInventario> almacenes = new();
        private List<CatalogoInventario> categorias = new();
        private List<CatalogoInventario> proveedores = new();
        private List<MovimientoInventario> movimientos = new();
        private Dictionary<int, string> usuarios = new();
        private string? error;
        private bool cargando;

        public InventarioForm()
        {
            Text = "Inventario";
            BackColor = EstiloInventario.Fondo;
            FormBorderStyle = FormBorderStyle.None;
            TopLevel = false;

            titulo.Text = "Inventario";
            titulo.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            titulo.ForeColor = EstiloInventario.Texto;
            titulo.BackColor = EstiloInventario.Fondo;
            titulo.AutoSize = true;

            subtitulo.Text = "Insumos, herramientas y almacenes";
            subtitulo.Font = new Font("Segoe UI", 10F);
            subtitulo.ForeColor = EstiloInventario.Gris;
            subtitulo.BackColor = EstiloInventario.Fondo;
            subtitulo.AutoSize = true;

            lblEstado.Font = new Font("Segoe UI", 10F);
            lblEstado.BackColor = EstiloInventario.Fondo;
            lblEstado.TextAlign = ContentAlignment.MiddleLeft;

            campoBusqueda.BackColor = EstiloInventario.Fondo;
            campoBusqueda.Caja.TextChanged += (_, _) => ConstruirTarjetas();

            btnRegistrar.BackColor = EstiloInventario.Fondo;
            btnRegistrar.Click += async (_, _) => await RegistrarMovimientoAsync();

            pestanas.CambioPestana += (_, _) =>
            {
                vista.AutoScrollPosition = Point.Empty;
                ConstruirTarjetas();
            };

            vista.Controls.AddRange(new Control[] { titulo, subtitulo, pestanas, campoBusqueda, lblEstado, btnRegistrar, espacioFinal });
            vista.Resize += (_, _) => Acomodar();
            Controls.Add(vista);

            VisibleChanged += async (_, _) =>
            {
                if (Visible)
                {
                    await CargarAsync();
                }
            };
        }

        private IWin32Window Dueno => (IWin32Window?)TopLevelControl ?? this;

        private async Task CargarAsync()
        {
            if (cargando)
            {
                return;
            }

            cargando = true;
            error = null;
            ConstruirTarjetas();

            try
            {
                var tareaInsumos = ApiInventario.InsumosAsync();
                var tareaAlmacenes = ApiInventario.AlmacenesAsync();
                var tareaCategorias = ApiInventario.CategoriasAsync();
                var tareaProveedores = ApiInventario.ProveedoresAsync();
                var tareaMovimientos = ApiInventario.MovimientosAsync();
                await Task.WhenAll(tareaInsumos, tareaAlmacenes, tareaCategorias, tareaProveedores, tareaMovimientos);

                insumos = tareaInsumos.Result;
                almacenes = tareaAlmacenes.Result;
                categorias = tareaCategorias.Result;
                proveedores = tareaProveedores.Result;
                movimientos = tareaMovimientos.Result;
                usuarios = await ApiInventario.NombresUsuariosAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                error = "No se pudo conectar con el servidor. Verifica que el backend esté encendido.";
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
                error = $"No se pudo cargar el inventario: {ex.Message}";
            }
            finally
            {
                cargando = false;
            }

            ConstruirTarjetas();
        }

        private string NombreCategoria(int id) => categorias.FirstOrDefault(c => c.Id == id)?.Nombre ?? "Sin categoría";

        private string NombreAlmacen(int? id) => almacenes.FirstOrDefault(a => a.Id == id)?.Nombre ?? "Sin almacén";

        private string? NombreProveedor(int? id) => proveedores.FirstOrDefault(p => p.Id == id)?.Nombre;

        private string NombreInsumo(int id) => insumos.FirstOrDefault(i => i.Id == id)?.Nombre ?? $"Insumo #{id}";

        private string NombreUsuario(int id) => usuarios.TryGetValue(id, out var nombre) && !string.IsNullOrWhiteSpace(nombre) ? nombre : $"Usuario #{id}";

        private void ConstruirTarjetas()
        {
            vista.SuspendLayout();

            foreach (var tarjeta in tarjetas)
            {
                vista.Controls.Remove(tarjeta);
                tarjeta.Dispose();
            }
            tarjetas.Clear();

            string vacio = string.Empty;

            if (error == null && !cargando)
            {
                switch (pestanas.Seleccionada)
                {
                    case 0:
                        string termino = campoBusqueda.Caja.Text.Trim();
                        var filtrados = insumos
                            .Where(i => termino.Length == 0
                                || i.Nombre.Contains(termino, StringComparison.OrdinalIgnoreCase)
                                || NombreCategoria(i.CategoriaId).Contains(termino, StringComparison.OrdinalIgnoreCase)
                                || NombreAlmacen(i.AlmacenId).Contains(termino, StringComparison.OrdinalIgnoreCase))
                            .OrderBy(i => i.Nombre);
                        foreach (var insumo in filtrados)
                        {
                            tarjetas.Add(new TarjetaInsumo(insumo,
                                $"{NombreCategoria(insumo.CategoriaId)} · {NombreAlmacen(insumo.AlmacenId)}",
                                NombreProveedor(insumo.ProveedorId)));
                        }
                        vacio = termino.Length > 0 ? "Ningún insumo coincide con la búsqueda." : "Aún no hay insumos registrados.";
                        break;

                    case 1:
                        foreach (var almacen in almacenes.OrderBy(a => a.Nombre))
                        {
                            var propios = insumos.Where(i => i.AlmacenId == almacen.Id).ToList();
                            tarjetas.Add(new TarjetaAlmacen(almacen, propios.Count, propios.Sum(i => i.ValorInventario)));
                        }
                        vacio = "Aún no hay almacenes registrados.";
                        break;

                    default:
                        foreach (var movimiento in movimientos.OrderByDescending(m => m.Fecha ?? DateTime.MinValue).ThenByDescending(m => m.Id))
                        {
                            string? traslado = movimiento.Tipo == "traslado"
                                ? $"{NombreAlmacen(movimiento.AlmacenOrigenId)} → {NombreAlmacen(movimiento.AlmacenDestinoId)}"
                                : null;
                            tarjetas.Add(new TarjetaMovimiento(movimiento, NombreInsumo(movimiento.InsumoId), NombreUsuario(movimiento.UsuarioId), traslado));
                        }
                        vacio = "Aún no hay movimientos registrados.";
                        break;
                }
            }

            lblEstado.ForeColor = error != null ? EstiloInventario.Rojo : EstiloInventario.Gris;
            lblEstado.Text = cargando ? "Cargando inventario..." : error ?? (tarjetas.Count == 0 ? vacio : string.Empty);

            foreach (var tarjeta in tarjetas)
            {
                vista.Controls.Add(tarjeta);
            }

            Acomodar();
            vista.ResumeLayout();
        }

        private void Acomodar()
        {
            int ancho = Math.Max(420, vista.ClientSize.Width - Margen * 2);
            int y = 22 + vista.AutoScrollPosition.Y;

            titulo.Location = new Point(Margen - 3, y);
            y += 38;
            subtitulo.Location = new Point(Margen - 1, y);
            y += 34;
            pestanas.SetBounds(Margen, y, ancho, 36);
            y += 36 + 14;

            campoBusqueda.Visible = pestanas.Seleccionada == 0;
            if (campoBusqueda.Visible)
            {
                campoBusqueda.SetBounds(Margen, y, ancho, 40);
                y += 40 + 12;
            }

            lblEstado.Visible = lblEstado.Text.Length > 0;
            if (lblEstado.Visible)
            {
                lblEstado.SetBounds(Margen, y, ancho, 36);
                y += 44;
            }

            foreach (var tarjeta in tarjetas)
            {
                tarjeta.SetBounds(Margen, y, ancho, tarjeta.Height);
                y += tarjeta.Height + 12;
            }

            btnRegistrar.Visible = pestanas.Seleccionada == 2 && !cargando && error == null;
            if (btnRegistrar.Visible)
            {
                btnRegistrar.SetBounds(Margen, y, ancho, 38);
                y += 38 + 12;
            }

            espacioFinal.Location = new Point(0, y);
        }

        private async Task RegistrarMovimientoAsync()
        {
            if (insumos.Count == 0)
            {
                MessageBox.Show(Dueno, "Primero debe existir al menos un insumo en el inventario.", "Registrar movimiento",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dialogo = new RegistrarMovimientoForm(insumos, almacenes))
            {
                if (dialogo.ShowDialog(Dueno) != DialogResult.OK)
                {
                    return;
                }
            }

            await CargarAsync();
        }
    }
}