using System;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia.Controls;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

public class TipoSensorWindow : VentanaModal
{
    private readonly TextBox txtNombre = Texto("Ej: Humedad del suelo");
    private readonly TextBox txtUnidad = Texto("Ej: %");
    private readonly TextBox txtDecimales = Texto("1", "1");
    private readonly TextBox txtTtl = Texto("10", "10");
    private readonly TextBox txtDescripcion = Texto("Descripción (opcional)", multilinea: true);
    private readonly Button btnGuardar;
    private bool guardando;

    public TipoSensorWindow() : base("Nuevo tipo de sensor")
    {
        Cuerpo.Children.Add(Campo("Nombre", txtNombre, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Unidad", txtUnidad, true), Campo("Decimales", txtDecimales, true)));
        Cuerpo.Children.Add(Campo("Minutos sin datos para marcarlo desconectado", txtTtl, true));
        Cuerpo.Children.Add(Campo("Descripción", txtDescripcion));

        btnGuardar = UiDron.Btn("Guardar", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);

        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var unidad = txtUnidad.Text?.Trim() ?? string.Empty;
        var decimales = Numero(txtDecimales.Text);
        var ttl = Numero(txtTtl.Text);
        var descripcion = txtDescripcion.Text?.Trim();

        if (nombre.Length < 2) { MostrarError("El nombre debe tener al menos 2 caracteres."); return; }
        if (unidad.Length == 0) { MostrarError("Escribe la unidad de medida."); return; }
        if (decimales is null or < 0 || decimales != Math.Floor(decimales.Value)) { MostrarError("Los decimales deben ser un entero desde 0."); return; }
        if (ttl is null or < 1 || ttl != Math.Floor(ttl.Value)) { MostrarError("Los minutos deben ser un entero desde 1."); return; }

        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");
        var r = await ConexionesService.CrearTipoAsync(nombre, unidad, (int)decimales.Value, (int)ttl.Value, string.IsNullOrEmpty(descripcion) ? null : descripcion);
        guardando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, "Guardar");

        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo guardar el tipo." : r.Mensaje);
    }
}
