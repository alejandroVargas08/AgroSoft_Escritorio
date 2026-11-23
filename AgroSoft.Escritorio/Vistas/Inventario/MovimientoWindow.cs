using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Inventario;

public class MovimientoWindow : VentanaModal
{
    private readonly Insumo insumo;
    private readonly string tipo;
    private readonly TextBox txtCantidad = Texto("0");
    private readonly TextBox txtDescripcion = Texto("Motivo o detalle (opcional)", multilinea: true);
    private readonly Button btnGuardar;
    private bool guardando;

    public MovimientoWindow(Insumo insumo, string tipo) : base(tipo == "entrada" ? "Registrar entrada" : "Registrar salida")
    {
        this.insumo = insumo;
        this.tipo = tipo;

        Cuerpo.Children.Add(new Border
        {
            Background = UiDron.C("#0D2D7A3E"),
            BorderBrush = UiDron.C("#1A2D7A3E"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10),
            Child = new StackPanel
            {
                Spacing = 2,
                Children =
                {
                    UiDron.T(insumo.Nombre, 14, UiDron.Texto, FontWeight.SemiBold),
                    UiDron.T($"Stock actual: {UiCultivo.Numero(insumo.StockUso, 2)} {insumo.UnidadUso}", 12, UiDron.Muted),
                },
            },
        });

        Cuerpo.Children.Add(Campo($"Cantidad ({insumo.UnidadUso})", txtCantidad, true));
        Cuerpo.Children.Add(Campo("Descripción", txtDescripcion));

        btnGuardar = UiDron.Btn(tipo == "entrada" ? "Registrar entrada" : "Registrar salida",
            tipo == "entrada" ? "primary" : "danger", tipo == "entrada" ? IcoInventario.Entrada : IcoInventario.Salida,
            clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);

        var cantidad = Numero(txtCantidad.Text);
        if (cantidad is null or <= 0) { MostrarError("Escribe una cantidad mayor a 0."); return; }
        if (tipo == "salida" && cantidad > insumo.StockUso)
        {
            MostrarError($"No hay suficiente stock (disponible: {UiCultivo.Numero(insumo.StockUso, 2)} {insumo.UnidadUso}).");
            return;
        }
        if (SesionActual.Usuario is not { } sesion) { MostrarError("Tu sesión expiró. Vuelve a iniciar sesión."); return; }

        var factor = insumo.FactorConversionUso > 0 ? insumo.FactorConversionUso : 1;
        var descripcion = txtDescripcion.Text?.Trim();

        guardando = true;
        btnGuardar.IsEnabled = false;
        var r = await InventarioService.RegistrarMovimientoAsync(insumo.Id, tipo, cantidad.Value,
            System.Math.Round(cantidad.Value / factor, 4), string.IsNullOrEmpty(descripcion) ? null : descripcion, sesion.Id);
        guardando = false;
        btnGuardar.IsEnabled = true;

        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo registrar el movimiento." : r.Mensaje);
    }
}
