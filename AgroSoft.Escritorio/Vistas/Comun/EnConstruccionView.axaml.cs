using Avalonia.Controls;

namespace AgroSoft.Escritorio.Vistas.Comun;

public partial class EnConstruccionView : UserControl
{
    public EnConstruccionView() : this(string.Empty, string.Empty)
    {
    }

    public EnConstruccionView(string titulo, string descripcion)
    {
        InitializeComponent();
        LblTitulo.Text = titulo;
        LblDescripcion.Text = descripcion;
        LblDescripcion.IsVisible = descripcion.Length > 0;
    }
}
