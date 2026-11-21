using System.Globalization;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Tareas;

public class EntregarTareaWindow : VentanaModal
{
    private const int MaximoComentario = 1000;

    private readonly TareaAsignada tarea;
    private readonly TextBox txtHoras;
    private readonly TextBox txtComentario = Texto("Cuéntale a tu instructor qué hiciste", multilinea: true);
    private readonly TextBlock lblConteo = UiDron.T(string.Empty, 12, UiDron.Muted, envolver: false);
    private readonly Button btnEntregar;
    private bool guardando;

    public EntregarTareaWindow() : this(new TareaAsignada(), 0)
    {
    }

    public EntregarTareaWindow(TareaAsignada tarea, int fotos) : base("Entregar tarea")
    {
        this.tarea = tarea;

        Cuerpo.Children.Add(new Border
        {
            Background = UiDron.C("#0D2D7A3E"),
            BorderBrush = UiDron.C("#1A2D7A3E"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10),
            Child = UiDron.Fila(8, UiDron.I(Ico.Hoja, UiDron.Primario, 14), UiDron.T(tarea.NombreActividad, 14, UiDron.Texto, FontWeight.SemiBold)),
        });

        Cuerpo.Children.Add(fotos == 0
            ? UiDron.Aviso("Aún no has subido fotos de evidencia. Puedes entregar igual, pero tu instructor revisará la tarea sin fotos.", "aviso", icono: Ico.Alerta)
            : UiDron.Aviso($"Se enviarán {fotos} foto(s) de evidencia con tu entrega.", "exito", icono: Ico.CheckCirculo));

        var horas = tarea.HorasTrabajadas is double h && h > 0 ? h.ToString("0.##", CultureInfo.InvariantCulture) : null;
        txtHoras = Texto("Ej: 2.5", horas);
        Cuerpo.Children.Add(Campo("Horas trabajadas", txtHoras, true));

        txtComentario.MaxLength = MaximoComentario;
        txtComentario.MinHeight = 96;
        var comentario = new StackPanel { Spacing = 4 };
        comentario.Children.Add(Campo("Comentario para el instructor", txtComentario));
        lblConteo.HorizontalAlignment = HorizontalAlignment.Right;
        comentario.Children.Add(lblConteo);
        Cuerpo.Children.Add(comentario);

        btnEntregar = UiDron.Btn("Entregar", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        Cuerpo.Children.Add(Botones(btnEntregar, UiDron.Btn("Cancelar", "outline", clic: () => Close(false))));

        txtHoras.TextChanged += (_, _) => Actualizar();
        txtComentario.TextChanged += (_, _) => Actualizar();
        Actualizar();
    }

    private double? Horas => Numero(txtHoras.Text);

    private bool Valido => Horas is double h && h >= 0.1 && h <= 24;

    private void Actualizar()
    {
        lblConteo.Text = $"{(txtComentario.Text ?? string.Empty).Length}/{MaximoComentario}";
        btnEntregar.IsEnabled = Valido && !guardando;
    }

    private async Task GuardarAsync()
    {
        if (!Valido || guardando || Horas is not double horas) return;
        MostrarError(null);
        guardando = true;
        TextoBoton(btnEntregar, "Entregando...");
        Actualizar();

        var r = await TareasService.EntregarAsync(tarea.Id, horas, txtComentario.Text);
        guardando = false;
        TextoBoton(btnEntregar, "Entregar");
        if (r.Ok)
        {
            Close(true);
            return;
        }
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo entregar la tarea." : r.Mensaje);
        Actualizar();
    }
}
