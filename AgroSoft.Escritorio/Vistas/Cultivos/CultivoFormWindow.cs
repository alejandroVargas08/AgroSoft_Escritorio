using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia.Controls;

namespace AgroSoft.Escritorio.Vistas.Cultivos;

public class CultivoFormWindow : VentanaModal
{
    private readonly Cultivo? existente;
    private readonly TextBox txtNombre;
    private readonly ComboBox cmbTipo;
    private readonly ComboBox cmbLote;
    private readonly ComboBox cmbSublote;
    private readonly StackPanel campoSublote;
    private readonly CalendarDatePicker dtSiembra;
    private readonly CalendarDatePicker dtFin;
    private readonly TextBox txtCosto;
    private readonly Button btnGuardar;
    private bool guardando;

    public CultivoFormWindow() : this(new List<Lote>(), null)
    {
    }

    public CultivoFormWindow(List<Lote> lotes, Cultivo? cultivo) : base(cultivo == null ? "Nuevo Cultivo" : "Editar cultivo")
    {
        existente = cultivo;

        txtNombre = Texto("Ej: Tomate Chonto Lote 1", cultivo?.NombreCultivo);
        var tipos = new List<(string, object?)>();
        if (cultivo == null) tipos.Add(("Seleccionar...", null));
        if (cultivo != null && !UiCultivo.Tipos.Contains(cultivo.TipoCultivo) && cultivo.TipoCultivo.Length > 0) tipos.Add((cultivo.TipoCultivo, cultivo.TipoCultivo));
        tipos.AddRange(UiCultivo.Tipos.Select(t => (t, (object?)t)));
        cmbTipo = Opciones(tipos, cultivo?.TipoCultivo);

        var opcionesLote = new List<(string, object?)> { ("Seleccionar lote...", null) };
        opcionesLote.AddRange(lotes.Select(l => (l.Nombre, (object?)l.Id)));
        cmbLote = Opciones(opcionesLote);
        cmbLote.SelectionChanged += async (_, _) => await CargarSublotesAsync(Valor(cmbLote) as int?, null);

        cmbSublote = Opciones(new[] { ("Sin sublote", (object?)null) });
        campoSublote = Campo("Sublote (opcional)", cmbSublote);
        campoSublote.IsVisible = false;

        dtSiembra = Fecha(UiCultivo.FechaLocal(cultivo?.FechaSiembra));
        dtFin = Fecha(UiCultivo.FechaLocal(cultivo?.FechaFinalizacion));
        txtCosto = Texto("2800000", cultivo?.CostoEstimado is double c ? c.ToString("0", CultureInfo.InvariantCulture) : null);

        Cuerpo.Children.Add(Campo("Nombre del cultivo", txtNombre, true));
        Cuerpo.Children.Add(Campo("Tipo de cultivo", cmbTipo));
        if (cultivo == null) Cuerpo.Children.Add(Campo("Lote", cmbLote));
        Cuerpo.Children.Add(campoSublote);
        Cuerpo.Children.Add(DosColumnas(Campo("Fecha siembra", dtSiembra, cultivo == null), Campo("Fecha finalización", dtFin)));
        Cuerpo.Children.Add(Campo("Costo total estimado (COP)", txtCosto));
        if (cultivo != null)
        {
            var lote = lotes.FirstOrDefault(l => l.Id == cultivo.LoteId);
            Cuerpo.Children.Add(UiDron.T($"El lote no se puede cambiar: las cosechas y las actividades de este cultivo apuntan a {(lote != null ? lote.Nombre : "el lote actual")}.", 12, UiDron.Muted));
        }

        btnGuardar = UiDron.Btn(cultivo == null ? "Guardar Cultivo" : "Guardar cambios", "primary", clic: () => _ = GuardarAsync());
        Cuerpo.Children.Add(Botones(btnGuardar, UiDron.Btn("Cancelar", "outline", clic: () => Close(false))));

        if (cultivo != null)
        {
            txtNombre.TextChanged += (_, _) => Validar();
            cmbTipo.SelectionChanged += (_, _) => Validar();
            Validar();
            _ = CargarSublotesAsync(cultivo.LoteId, cultivo.SubLoteId);
        }
    }

    private void Validar()
    {
        if (existente == null) return;
        btnGuardar.IsEnabled = !guardando && !string.IsNullOrWhiteSpace(txtNombre.Text) && Valor(cmbTipo) is string;
    }

    private async Task CargarSublotesAsync(int? loteId, int? seleccion)
    {
        cmbSublote.Items.Clear();
        cmbSublote.Items.Add(new ComboBoxItem { Content = "Sin sublote", Tag = null });
        cmbSublote.SelectedIndex = 0;
        campoSublote.IsVisible = false;
        if (loteId is not int id) return;
        var r = await TerritorioService.SublotesDeLoteAsync(id);
        var sublotes = r.Dato ?? new List<SubLote>();
        if (sublotes.Count == 0) return;
        foreach (var s in sublotes)
        {
            cmbSublote.Items.Add(new ComboBoxItem { Content = s.Nombre, Tag = s.Id });
            if (s.Id == seleccion) cmbSublote.SelectedIndex = cmbSublote.ItemCount - 1;
        }
        campoSublote.IsVisible = true;
    }

    private static string? Corta(string? fecha) => fecha == null ? null : fecha.Length > 10 ? fecha[..10] : fecha;

    private static string? Dia(CalendarDatePicker selector) => selector.SelectedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private async Task GuardarAsync()
    {
        MostrarError(null);
        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var tipo = Valor(cmbTipo) as string;
        var costoTexto = txtCosto.Text?.Trim() ?? string.Empty;
        var costo = Numero(costoTexto);
        if (nombre.Length == 0)
        {
            MostrarError("Escribe el nombre del cultivo.");
            return;
        }
        if (tipo == null)
        {
            MostrarError("Selecciona el tipo de cultivo.");
            return;
        }
        if (costoTexto.Length > 0 && costo == null)
        {
            MostrarError("El costo debe ser un número.");
            return;
        }

        RespuestaApi<Cultivo> r;
        if (existente == null)
        {
            if (Valor(cmbLote) is not int loteId)
            {
                MostrarError("Selecciona el lote.");
                return;
            }
            var siembra = Dia(dtSiembra);
            if (siembra == null)
            {
                MostrarError("Selecciona la fecha de siembra.");
                return;
            }
            Ocupado(true);
            r = await CultivosService.CrearAsync(nombre, tipo, loteId, Valor(cmbSublote) as int?, siembra, Dia(dtFin), costo);
        }
        else
        {
            var cambios = new Dictionary<string, object>();
            if (nombre != existente.NombreCultivo) cambios["nombreCultivo"] = nombre;
            if (tipo != existente.TipoCultivo) cambios["tipoCultivo"] = tipo;
            var siembra = Dia(dtSiembra);
            if (siembra != null && siembra != Corta(existente.FechaSiembra)) cambios["fechaSiembra"] = siembra;
            var fin = Dia(dtFin);
            if (fin != null && fin != Corta(existente.FechaFinalizacion)) cambios["fechaFinalizacion"] = fin;
            if (Valor(cmbSublote) is int sub && sub != existente.SubLoteId) cambios["subLoteId"] = sub;
            if (costo is double nuevoCosto && nuevoCosto != existente.CostoEstimado) cambios["costoEstimado"] = nuevoCosto;
            if (cambios.Count == 0)
            {
                Close(false);
                return;
            }
            Ocupado(true);
            r = await CultivosService.ActualizarAsync(existente.Id, cambios);
        }
        Ocupado(false);
        if (r.Ok)
        {
            Close(true);
            return;
        }
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje)
            ? existente == null ? "No se puede crear el cultivo" : "No se pudo guardar el cultivo."
            : r.Mensaje);
    }

    private void Ocupado(bool valor)
    {
        guardando = valor;
        btnGuardar.IsEnabled = !valor;
        TextoBoton(btnGuardar, valor ? "Guardando..." : existente == null ? "Guardar Cultivo" : "Guardar cambios");
        if (!valor) Validar();
    }
}
