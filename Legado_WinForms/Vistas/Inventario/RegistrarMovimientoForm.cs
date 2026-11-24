using System.Globalization;
using static Trabajo_Janier.EstiloInventario;

namespace Trabajo_Janier
{
    public class RegistrarMovimientoForm : Form
    {
        private const int Ancho = 460;
        private const int Margen = 24;

        private static readonly (string Valor, string Texto)[] Tipos =
        {
            ("entrada", "Entrada"),
            ("salida", "Salida"),
            ("traslado", "Traslado"),
            ("ajuste", "Ajuste")
        };

        private readonly List<InsumoInventario> insumos;
        private readonly List<AlmacenInventario> almacenes;

        private readonly Label lblTitulo = CrearEtiqueta("Registrar Movimiento", new Font("Segoe UI", 14F, FontStyle.Bold), EstiloInventario.Texto);
        private readonly Label lblInsumo = CrearEtiqueta("Insumo");
        private readonly Label lblTipo = CrearEtiqueta("Tipo");
        private readonly Label lblCantidad = CrearEtiqueta("Cantidad");
        private readonly Label lblOrigen = CrearEtiqueta("Almacén origen");
        private readonly Label lblDestino = CrearEtiqueta("Almacén destino");
        private readonly Label lblDescripcion = CrearEtiqueta("Descripción");
        private readonly Label lblEquivale = CrearEtiqueta(string.Empty, new Font("Segoe UI", 9F), EstiloInventario.Verde);
        private readonly Label lblError = CrearEtiqueta(string.Empty, new Font("Segoe UI", 9F), EstiloInventario.Rojo);

        private readonly ComboBox cmbInsumo = CrearCombo();
        private readonly ComboBox cmbTipo = CrearCombo();
        private readonly ComboBox cmbOrigen = CrearCombo();
        private readonly ComboBox cmbDestino = CrearCombo();

        private readonly CampoRedondeado campoCantidad = new(Icono.Ninguno, "0", false);
        private readonly CampoRedondeado campoDescripcion = new(Icono.Ninguno, "Motivo del movimiento (opcional)", false);

        private readonly BotonRedondeado btnRegistrar = new()
        {
            Text = "Registrar",
            ColorFondo = EstiloInventario.Verde,
            ColorHover = EstiloInventario.VerdeHover,
            ColorTexto = Color.White,
            Font = new Font("Segoe UI Semibold", 11F),
            Radio = 12
        };

        private readonly BotonRedondeado btnCancelar = new()
        {
            Text = "Cancelar",
            ColorFondo = Color.White,
            ColorHover = EstiloInventario.Hover,
            ColorBorde = EstiloInventario.Linea,
            ColorTexto = EstiloInventario.Texto,
            Font = new Font("Segoe UI Semibold", 11F),
            Radio = 12
        };

        public RegistrarMovimientoForm(List<InsumoInventario> insumos, List<AlmacenInventario> almacenes)
        {
            this.insumos = insumos.OrderBy(i => i.Nombre).ToList();
            this.almacenes = almacenes.OrderBy(a => a.Nombre).ToList();

            Text = "Registrar Movimiento";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;

            foreach (var insumo in this.insumos)
            {
                cmbInsumo.Items.Add(new OpcionCombo(insumo.Id, $"{insumo.Nombre} (disp. {Numero(insumo.StockDisponible)} {insumo.UnidadUso})"));
            }
            for (int i = 0; i < Tipos.Length; i++)
            {
                cmbTipo.Items.Add(new OpcionCombo(i, Tipos[i].Texto));
            }
            foreach (var almacen in this.almacenes)
            {
                cmbOrigen.Items.Add(new OpcionCombo(almacen.Id, almacen.Nombre));
                cmbDestino.Items.Add(new OpcionCombo(almacen.Id, almacen.Nombre));
            }

            cmbTipo.SelectedIndex = 0;
            if (cmbInsumo.Items.Count > 0)
            {
                cmbInsumo.SelectedIndex = 0;
            }

            campoCantidad.BackColor = Color.White;
            campoDescripcion.BackColor = Color.White;
            campoCantidad.Caja.MaxLength = 12;
            campoDescripcion.Caja.MaxLength = 200;
            btnRegistrar.BackColor = Color.White;
            btnCancelar.BackColor = Color.White;
            lblError.Visible = false;

            cmbInsumo.SelectedIndexChanged += (_, _) => ActualizarEquivalencia();
            campoCantidad.Caja.TextChanged += (_, _) => ActualizarEquivalencia();
            cmbTipo.SelectedIndexChanged += (_, _) => Acomodar();
            btnRegistrar.Click += async (_, _) => await RegistrarAsync();
            btnCancelar.Click += (_, _) => DialogResult = DialogResult.Cancel;

            Controls.AddRange(new Control[]
            {
                lblTitulo, lblInsumo, cmbInsumo, lblTipo, cmbTipo, lblCantidad, campoCantidad, lblEquivale,
                lblOrigen, cmbOrigen, lblDestino, cmbDestino, lblDescripcion, campoDescripcion, lblError,
                btnRegistrar, btnCancelar
            });

            ActualizarEquivalencia();
            Acomodar();
        }

        private bool EsTraslado => cmbTipo.SelectedIndex >= 0 && Tipos[cmbTipo.SelectedIndex].Valor == "traslado";

        private InsumoInventario? InsumoSeleccionado =>
            cmbInsumo.SelectedItem is OpcionCombo opcion ? insumos.FirstOrDefault(i => i.Id == opcion.Id) : null;

        private static Label CrearEtiqueta(string texto, Font? fuente = null, Color? color = null) => new()
        {
            Text = texto,
            Font = fuente ?? new Font("Segoe UI Semibold", 9.5F),
            ForeColor = color ?? EstiloInventario.Texto,
            BackColor = Color.White,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft
        };

        private static ComboBox CrearCombo() => new()
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10F),
            BackColor = Color.White,
            ForeColor = EstiloInventario.Texto
        };

        private void Acomodar()
        {
            int ancho = Ancho - Margen * 2;
            int mitad = (ancho - 12) / 2;
            int y = 20;

            lblTitulo.SetBounds(Margen, y, ancho, 30);
            y += 44;

            lblInsumo.SetBounds(Margen, y, ancho, 20);
            y += 22;
            cmbInsumo.SetBounds(Margen, y, ancho, 28);
            y += 40;

            lblTipo.SetBounds(Margen, y, mitad, 20);
            lblCantidad.SetBounds(Margen + mitad + 12, y, mitad, 20);
            y += 22;
            cmbTipo.SetBounds(Margen, y + 7, mitad, 28);
            campoCantidad.SetBounds(Margen + mitad + 12, y, mitad, 42);
            y += 48;

            lblEquivale.SetBounds(Margen, y, ancho, 20);
            y += 28;

            bool traslado = EsTraslado;
            lblOrigen.Visible = traslado;
            lblDestino.Visible = traslado;
            cmbOrigen.Visible = traslado;
            cmbDestino.Visible = traslado;
            if (traslado)
            {
                lblOrigen.SetBounds(Margen, y, mitad, 20);
                lblDestino.SetBounds(Margen + mitad + 12, y, mitad, 20);
                y += 22;
                cmbOrigen.SetBounds(Margen, y, mitad, 28);
                cmbDestino.SetBounds(Margen + mitad + 12, y, mitad, 28);
                y += 42;
            }

            lblDescripcion.SetBounds(Margen, y, ancho, 20);
            y += 22;
            campoDescripcion.SetBounds(Margen, y, ancho, 42);
            y += 52;

            if (lblError.Visible)
            {
                lblError.SetBounds(Margen, y, ancho, 36);
                y += 40;
            }

            btnRegistrar.SetBounds(Margen, y, ancho - 142, 44);
            btnCancelar.SetBounds(Margen + ancho - 130, y, 130, 44);
            y += 44 + 24;

            ClientSize = new Size(Ancho, y);
        }

        private bool LeerCantidad(out decimal cantidad) =>
            decimal.TryParse(campoCantidad.Caja.Text.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out cantidad);

        private static decimal Factor(InsumoInventario insumo) => insumo.FactorConversionUso == 0 ? 1 : insumo.FactorConversionUso;

        private void ActualizarEquivalencia()
        {
            var insumo = InsumoSeleccionado;
            lblCantidad.Text = insumo == null || string.IsNullOrWhiteSpace(insumo.PresentacionTipo)
                ? "Cantidad"
                : $"Cantidad ({insumo.PresentacionTipo})";

            if (insumo == null || !LeerCantidad(out decimal cantidad))
            {
                lblEquivale.Text = string.Empty;
                return;
            }

            lblEquivale.Text = $"Equivale a {Numero(cantidad * Factor(insumo))} {insumo.UnidadUso} · factor {Numero(Factor(insumo))}";
        }

        private void MostrarError(string mensaje)
        {
            lblError.Text = mensaje;
            lblError.Visible = true;
            Acomodar();
        }

        private void EstablecerOcupado(bool ocupado)
        {
            btnRegistrar.Enabled = !ocupado;
            btnCancelar.Enabled = !ocupado;
            btnRegistrar.Text = ocupado ? "Registrando..." : "Registrar";
            UseWaitCursor = ocupado;
        }

        private async Task RegistrarAsync()
        {
            lblError.Visible = false;
            Acomodar();

            var insumo = InsumoSeleccionado;
            if (insumo == null)
            {
                MostrarError("Selecciona un insumo.");
                return;
            }

            if (!LeerCantidad(out decimal cantidad) || cantidad <= 0)
            {
                MostrarError("Escribe una cantidad mayor que cero.");
                return;
            }

            string tipo = Tipos[cmbTipo.SelectedIndex].Valor;
            decimal cantidadUso = cantidad * Factor(insumo);
            int? origen = null;
            int? destino = null;

            if (tipo == "traslado")
            {
                if (cmbOrigen.SelectedItem is not OpcionCombo opcionOrigen || cmbDestino.SelectedItem is not OpcionCombo opcionDestino)
                {
                    MostrarError("Selecciona el almacén de origen y el de destino.");
                    return;
                }
                if (opcionOrigen.Id == opcionDestino.Id)
                {
                    MostrarError("El almacén de origen y el de destino deben ser diferentes.");
                    return;
                }
                origen = opcionOrigen.Id;
                destino = opcionDestino.Id;
            }

            if (tipo == "salida" && cantidadUso > insumo.StockDisponible)
            {
                MostrarError($"Solo hay {Numero(insumo.StockDisponible)} {insumo.UnidadUso} disponibles.");
                return;
            }

            string descripcion = campoDescripcion.Caja.Text.Trim();

            EstablecerOcupado(true);
            ResultadoOperacion resultado;
            try
            {
                int usuarioId = await ApiInventario.MiUsuarioIdAsync();
                resultado = await ApiInventario.RegistrarMovimientoAsync(new
                {
                    insumoId = insumo.Id,
                    tipo,
                    cantidadPresentacion = cantidad,
                    cantidadUso,
                    descripcion = descripcion.Length > 0 ? descripcion : null,
                    usuarioId,
                    almacenOrigenId = origen,
                    almacenDestinoId = destino
                });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                resultado = new ResultadoOperacion(false, "No se pudo conectar con el servidor.");
            }
            catch (InvalidOperationException ex)
            {
                resultado = new ResultadoOperacion(false, ex.Message);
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

        private sealed record OpcionCombo(int Id, string Texto)
        {
            public override string ToString() => Texto;
        }
    }
}