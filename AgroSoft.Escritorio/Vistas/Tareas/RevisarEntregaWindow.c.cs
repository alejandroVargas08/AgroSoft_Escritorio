using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Tareas;

public class RevisarEntregaWindow : VentanaModal
{
    private const int MaximoComentario = 1000;

    private readonly TareaAsignada tarea;
    private readonly bool aprobar;
    private readonly TextBox txtComentario;
    private readonly TextBlock lblConteo = UiDron.T(string.Empty, 12, UiDron.Muted, envolver: false);
    private readonly Button btnConfirmar;
    private bool guardando;

    public RevisarEntregaWindow() : this(new TareaAsignada(), true)
    {
    }

    public RevisarEntregaWindow(TareaAsignada tarea, bool aprobar) : base(aprobar ? "Aprobar entrega" : "Devolver entrega")
    {
        this.tarea = tarea;
        this.aprobar = aprobar;

        var resumen = new StackPanel { Spacing = 2 };
        resumen.Children.Add(UiDron.T(tarea.NombreAprendiz, 14, UiDron.Texto, FontWeight.SemiBold));
        resumen.Children.Add(UiDron.T(tarea.NombreActividad, 13, UiDron.Muted));
        Cuerpo.Children.Add(new Border
        {
            Background = UiDron.C(UiDron.MutedFondo),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10),
            Child = resumen,
        });

        Cuerpo.Children.Add(aprobar
            ? UiDron.Aviso("La tarea quedará aprobada y el aprendiz verá tu comentario.", "exito", icono: Ico.CheckCirculo)
            : UiDron.Aviso("El aprendiz verá el motivo, podrá corregir y volver a entregar.", "aviso", icono: Ico.Alerta));

        txtComentario = Texto(aprobar ? "Buen trabajo, sigue así" : "Explica qué debe corregir", multilinea: true);
        txtComentario.MaxLength = MaximoComentario;
        txtComentario.MinHeight = 96;
        var comentario = new StackPanel { Spacing = 4 };
        comentario.Children.Add(Campo(aprobar ? "Comentario (opcional)" : "Motivo de la devolución", txtComentario, !aprobar));
        lblConteo.HorizontalAlignment = HorizontalAlignment.Right;
        comentario.Children.Add(lblConteo);
        Cuerpo.Children.Add(comentario);

        btnConfirmar = aprobar
            ? UiDron.Btn("Aprobar", "primary", Ico.Check, clic: () => _ = GuardarAsync())
            : UiDron.Btn("Devolver", "danger", Ico.X, clic: () => _ = GuardarAsync());
        Cuerpo.Children.Add(Botones(btnConfirmar, UiDron.Btn("Cancelar", "outline", clic: () => Close(false))));

        txtComentario.TextChanged += (_, _) => Actualizar();
        Actualizar();
    }

    private string Comentario => (txtComentario.Text ?? string.Empty).Trim();

    private bool Valido => aprobar || Comentario.Length >= 3;

    private void Actualizar()
    {
        lblConteo.Text = $"{(txtComentario.Text ?? string.Empty).Length}/{MaximoComentario}";
        btnConfirmar.IsEnabled = Valido && !guardando;
    }

    private async Task GuardarAsync()
    {
        if (!Valido || guardando) return;
        MostrarError(null);
        guardando = true;
        TextoBoton(btnConfirmar, aprobar ? "Aprobando..." : "Devolviendo...");
        Actualizar();

        var r = aprobar
            ? await TareasService.AprobarAsync(tarea.Id, Comentario)
            : await TareasService.DevolverAsync(tarea.Id, Comentario);
        guardando = false;
        TextoBoton(btnConfirmar, aprobar ? "Aprobar" : "Devolver");
        if (r.Ok)
        {
            Close(true);
            return;
        }
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo guardar la revisión." : r.Mensaje);
        Actualizar();
    }
}
