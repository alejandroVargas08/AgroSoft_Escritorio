using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Territorio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Unidades;

public class UnidadDetalleWindow : VentanaModal
{
    private readonly Lote lote;
    private readonly List<SubLote> sublotes;
    private readonly bool gestionar;
    private readonly StackPanel zonaSublotes = new() { Spacing = 8 };
    private Button? btnEliminar;
    private bool confirmando;
    private bool trabajando;

    public UnidadDetalleWindow(Lote lote, List<SubLote> sublotes, List<ProgramaFormacion> programas, bool gestionar) : base(lote.Nombre)
    {
        this.lote = lote;
        this.sublotes = sublotes;
        this.gestionar = gestionar;
        Width = 620;

        if (!string.IsNullOrWhiteSpace(lote.Descripcion))
            Cuerpo.Children.Add(UiDron.T(lote.Descripcion, 14, UiDron.Muted));

        Cuerpo.Children.Add(UiDron.Rejilla(3, 8, new Control[]
        {
            Dato("Área", $"{UiTerreno.Ha(lote.AreaHa)} ha"),
            Dato("Superficie", $"{UiTerreno.M2(lote.AreaM2)} m²"),
            Dato("Vértices", lote.CantidadVertices > 0 ? lote.CantidadVertices.ToString() : lote.Vertices.Count.ToString()),
        }));

        if (gestionar)
        {
            var cmbEstado = ComboEstado(lote.Estado, nuevo => UnidadesService.CambiarEstadoLoteAsync(lote.Id, nuevo), nuevo => lote.Estado = nuevo);
            Cuerpo.Children.Add(Campo("Estado del lote", cmbEstado));
            Cuerpo.Children.Add(Campo("Programa de formación", ComboPrograma(programas)));
        }
        else
        {
            Cuerpo.Children.Add(UiDron.T("Estado", 12, UiDron.Muted));
            Cuerpo.Children.Add(UiTerreno.Estado(lote.Estado));
            Cuerpo.Children.Add(UiDron.T("Programa de formación", 12, UiDron.Muted));
            Cuerpo.Children.Add(UiDron.T(UiUnidad.Programa(lote.ProgramaFormacionId, programas), 14, UiDron.Texto));
        }

        Cuerpo.Children.Add(UiDron.T($"Sublotes ({sublotes.Count})", 14, UiDron.Texto, FontWeight.SemiBold));
        Cuerpo.Children.Add(zonaSublotes);
        PintarSublotes();

        var btnCerrar = UiDron.Btn("Cerrar", "ghost", clic: () => Close());
        btnCerrar.HorizontalAlignment = HorizontalAlignment.Right;
        Cuerpo.Children.Add(btnCerrar);

        if (gestionar)
        {
            btnEliminar = UiDron.Btn("Eliminar lote", "rojo", Ico.Basura, true, () => _ = EliminarAsync());
            btnEliminar.HorizontalAlignment = HorizontalAlignment.Left;
            Cuerpo.Children.Add(btnEliminar);
        }
    }

    private static Control Dato(string etiqueta, string valor)
    {
        var panel = new StackPanel { Spacing = 0 };
        panel.Children.Add(UiDron.T(valor, 15, UiDron.Texto, FontWeight.Bold));
        panel.Children.Add(UiDron.T(etiqueta, 11, UiDron.Muted));
        return panel;
    }

    private ComboBox ComboEstado(string actual, Func<string, Task<RespuestaApi<object>>> guardar, Action<string> aplicar)
    {
        var combo = Opciones(UiUnidad.Estados.Select(e => (UiUnidad.Etiqueta(e), (object?)e)), actual);
        var vigente = actual;
        var revirtiendo = false;

        combo.SelectionChanged += async (_, _) =>
        {
            if (revirtiendo || Valor(combo) is not string nuevo || nuevo == vigente) return;
            MostrarError(null);
            combo.IsEnabled = false;
            var r = await guardar(nuevo);
            combo.IsEnabled = true;

            if (r.Ok)
            {
                vigente = nuevo;
                aplicar(nuevo);
                return;
            }

            MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo cambiar el estado." : r.Mensaje);
            revirtiendo = true;
            combo.SelectedIndex = Array.IndexOf(UiUnidad.Estados, vigente);
            revirtiendo = false;
        };
        return combo;
    }

    private ComboBox ComboPrograma(List<ProgramaFormacion> programas)
    {
        var opciones = new List<(string, object?)> { ("Sin programa", null) };
        opciones.AddRange(programas.Select(p => (p.Etiqueta, (object?)p.Id)));
        if (lote.ProgramaFormacionId is int actualId && programas.All(p => p.Id != actualId))
            opciones.Add(($"Programa #{actualId}", actualId));

        var combo = Opciones(opciones, lote.ProgramaFormacionId == null ? null : (object?)lote.ProgramaFormacionId);
        var vigente = lote.ProgramaFormacionId;
        var revirtiendo = false;

        combo.SelectionChanged += async (_, _) =>
        {
            if (revirtiendo) return;
            int? nuevo = Valor(combo) is int id ? id : null;
            if (nuevo == vigente) return;

            MostrarError(null);
            combo.IsEnabled = false;
            var r = await UnidadesService.AsignarProgramaAsync(lote.Id, nuevo);
            combo.IsEnabled = true;

            if (r.Ok)
            {
                vigente = nuevo;
                lote.ProgramaFormacionId = nuevo;
                return;
            }

            MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo asignar el programa." : r.Mensaje);
            revirtiendo = true;
            var indice = opciones.FindIndex(o => Equals(o.Item2, vigente));
            combo.SelectedIndex = indice < 0 ? 0 : indice;
            revirtiendo = false;
        };
        return combo;
    }

    private void PintarSublotes()
    {
        zonaSublotes.Children.Clear();
        if (sublotes.Count == 0)
        {
            zonaSublotes.Children.Add(UiDron.T("Este lote no tiene sublotes registrados.", 12, UiDron.Muted));
            return;
        }
        foreach (var s in sublotes) zonaSublotes.Children.Add(FilaSublote(s));
    }

    private Control FilaSublote(SubLote sublote)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,160,Auto"), ColumnSpacing = 8 };

        var texto = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texto.Children.Add(UiDron.T(sublote.Nombre, 13, UiDron.Texto, FontWeight.SemiBold));
        texto.Children.Add(UiDron.T($"{UiTerreno.Ha(sublote.AreaHa)} ha", 12, UiDron.Muted));
        grid.Children.Add(texto);

        if (gestionar)
        {
            var combo = ComboEstado(sublote.Estado, nuevo => UnidadesService.CambiarEstadoSubloteAsync(sublote.Id, nuevo), nuevo => sublote.Estado = nuevo);
            combo.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(combo, 1);
            grid.Children.Add(combo);

            var confirmar = false;
            Button? boton = null;
            boton = UiDron.Btn("Eliminar", "rojo", Ico.Basura, true, async () =>
            {
                if (trabajando || boton == null) return;
                if (!confirmar)
                {
                    confirmar = true;
                    TextoBoton(boton, "¿Confirmar?");
                    return;
                }

                MostrarError(null);
                trabajando = true;
                boton.IsEnabled = false;
                var r = await UnidadesService.EliminarSubloteAsync(sublote.Id);
                trabajando = false;
                boton.IsEnabled = true;

                if (r.Ok)
                {
                    sublotes.Remove(sublote);
                    PintarSublotes();
                    return;
                }

                confirmar = false;
                TextoBoton(boton, "Eliminar");
                MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar el sublote." : r.Mensaje);
            });
            boton.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(boton, 2);
            grid.Children.Add(boton);
        }
        else
        {
            var estado = UiTerreno.Estado(sublote.Estado);
            estado.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(estado, 2);
            grid.Children.Add(estado);
        }

        return new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8),
            Child = grid,
        };
    }

    private async Task EliminarAsync()
    {
        if (trabajando || btnEliminar == null) return;
        if (!confirmando)
        {
            confirmando = true;
            TextoBoton(btnEliminar, "Confirmar eliminación");
            return;
        }

        MostrarError(null);
        trabajando = true;
        btnEliminar.IsEnabled = false;
        var r = await UnidadesService.EliminarLoteAsync(lote.Id);
        trabajando = false;
        btnEliminar.IsEnabled = true;

        if (r.Ok)
        {
            Close();
            return;
        }

        confirmando = false;
        TextoBoton(btnEliminar, "Eliminar lote");
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar el lote." : r.Mensaje);
    }
}
