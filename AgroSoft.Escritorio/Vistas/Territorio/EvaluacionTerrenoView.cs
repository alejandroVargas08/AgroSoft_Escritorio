using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Territorio;

public class EvaluacionTerrenoView : UserControl
{
    private static readonly (string Clave, string Texto)[] Etapas =
    {
        ("TOPOGRAFIA", "Topografía del terreno"),
        ("CLIMA_Y_SUELO", "Clima y suelo"),
        ("COBERTURA", "Cobertura actual"),
        ("APTITUD", "Aptitud de cultivos"),
        ("DISENO", "Diseño de siembra"),
    };

    private readonly int id;
    private readonly string nombre;
    private readonly Action volver;
    private readonly StackPanel raiz = new() { Spacing = 16 };

    private EvaluacionDetalleDto? evaluacion;
    private string? error;
    private bool desmontado;
    private bool siguiendo;

    public EvaluacionTerrenoView(int id, string nombre, Action volver)
    {
        this.id = id;
        this.nombre = nombre;
        this.volver = volver;
        Content = raiz;
        DetachedFromVisualTree += (_, _) => desmontado = true;

        Pintar();
        _ = SeguirAsync();
    }

    private async Task SeguirAsync()
    {
        if (siguiendo) return;
        siguiendo = true;

        while (!desmontado)
        {
            var r = await EvaluacionTerrenoService.ObtenerAsync(id);
            if (desmontado) break;

            if (r.Ok && r.Dato != null)
            {
                evaluacion = r.Dato;
                error = null;
            }
            else
            {
                error = string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo consultar la evaluación." : r.Mensaje;
            }

            Pintar();
            if (error != null || evaluacion is { Estado: "COMPLETADO" or "ERROR" }) break;
            await Task.Delay(3000);
        }

        siguiendo = false;
    }

    private void Reintentar()
    {
        error = null;
        Pintar();
        _ = SeguirAsync();
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        raiz.Children.Add(UiDron.Cabecera($"Evaluación de terreno #{id}", nombre, volver));

        if (error != null)
        {
            raiz.Children.Add(UiDron.Aviso(error, "error", UiDron.Btn("Reintentar", "outline", null, true, Reintentar)));
            return;
        }

        if (evaluacion == null)
        {
            raiz.Children.Add(UiDron.Esqueleto(140));
            return;
        }

        switch (evaluacion.Estado)
        {
            case "COMPLETADO":
                PintarResultado(evaluacion);
                break;
            case "ERROR":
                raiz.Children.Add(UiDron.Aviso(
                    string.IsNullOrWhiteSpace(evaluacion.MensajeError) ? "La evaluación falló." : evaluacion.MensajeError,
                    "error"));
                break;
            default:
                PintarProgreso(evaluacion);
                break;
        }
    }

    private void PintarProgreso(EvaluacionDetalleDto e)
    {
        var actual = Array.FindIndex(Etapas, x => x.Clave == e.Etapa);
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(UiDron.T(e.Estado == "PENDIENTE" ? "Evaluación en cola..." : "Evaluando el terreno...", 16, UiDron.Texto, FontWeight.SemiBold));
        panel.Children.Add(UiDron.BarraSimple(e.Progreso, "#2D7A3E"));

        for (var i = 0; i < Etapas.Length; i++)
        {
            var hecha = actual > i;
            var enCurso = actual == i;
            var marca = hecha ? "✓" : enCurso ? "●" : "○";
            var color = hecha ? "#15803D" : enCurso ? UiDron.Texto : UiDron.Muted;
            panel.Children.Add(UiDron.T($"{marca}  {Etapas[i].Texto}", 13, color, enCurso ? FontWeight.SemiBold : FontWeight.Normal));
        }

        panel.Children.Add(UiDron.T("Esta pantalla se actualiza sola. Puedes volver y consultar el resultado más tarde.", 12, UiDron.Muted));
        raiz.Children.Add(UiDron.Card(panel, new Thickness(20)));
    }

    private void PintarResultado(EvaluacionDetalleDto e)
    {
        var ranking = e.Ranking ?? new List<EvalAptitudDto>();

        if (ranking.Count > 0)
        {
            var mejor = ranking[0];
            var destacado = new StackPanel { Spacing = 4 };
            destacado.Children.Add(UiDron.T("Cultivo recomendado", 12, UiDron.Muted));
            destacado.Children.Add(UiDron.T(mejor.Nombre, 22, UiDron.Texto, FontWeight.Bold));
            destacado.Children.Add(UiDron.T($"Aptitud {UiDron.Num(mejor.Puntaje, "0")} de 100 · confianza {UiDron.Num(mejor.ConfianzaPct, "0")}%", 13, UiDron.Muted));
            raiz.Children.Add(UiDron.Card(destacado, new Thickness(20)));
        }

        if (e.Perfil != null) raiz.Children.Add(Seccion("Perfil del terreno", PanelPerfil(e.Perfil)));
        if (ranking.Count > 0) raiz.Children.Add(Seccion("Aptitud por cultivo", PanelRanking(ranking)));

        foreach (var advertencia in e.Advertencias)
        {
            raiz.Children.Add(UiDron.Aviso(advertencia, "info"));
        }
    }

    private static Control Seccion(string titulo, Control contenido)
    {
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(UiDron.T(titulo, 16, UiDron.Texto, FontWeight.SemiBold));
        panel.Children.Add(contenido);
        return UiDron.Card(panel, new Thickness(20));
    }

    private static Control PanelPerfil(EvalPerfilDto p)
    {
        var datos = new List<Control> { UiDron.Dato("Área", $"{UiDron.Num(p.AreaM2 / 10000.0, "0.00")} ha") };

        if (p.Topografia != null)
        {
            datos.Add(UiDron.Dato("Altitud promedio", $"{UiDron.Num(p.Topografia.AltitudPromedioM, "0")} m"));
            datos.Add(UiDron.Dato("Rango de altitud", $"{UiDron.Num(p.Topografia.AltitudMinM, "0")} – {UiDron.Num(p.Topografia.AltitudMaxM, "0")} m"));
            datos.Add(UiDron.Dato("Pendiente", $"{UiDron.Num(p.Topografia.PendientePct, "0.0")}%"));
        }

        if (p.Clima != null)
        {
            datos.Add(UiDron.Dato("Temperatura media", $"{UiDron.Num(p.Clima.TemperaturaMediaC, "0.0")} °C"));
            datos.Add(UiDron.Dato("Precipitación anual", $"{UiDron.Num(p.Clima.PrecipitacionAnualMm, "0")} mm"));
        }

        if (p.Suelo != null)
        {
            datos.Add(UiDron.Dato("pH del suelo", p.Suelo.Ph.HasValue ? UiDron.Num(p.Suelo.Ph.Value, "0.0") : "—"));
            datos.Add(UiDron.Dato("Textura", string.IsNullOrWhiteSpace(p.Suelo.Textura) ? "—" : Humanizar(p.Suelo.Textura)));
        }

        if (p.Cobertura != null)
        {
            datos.Add(UiDron.Dato("Superficie sembrable", $"{UiDron.Num(p.Cobertura.PorcentajeSembrable, "0")}%"));
            datos.Add(UiDron.Dato("Fuente de cobertura", Humanizar(p.Cobertura.Fuente)));
        }

        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(UiDron.Rejilla(3, 12, datos));
        foreach (var observacion in p.Cobertura?.Observaciones ?? new List<string>())
        {
            panel.Children.Add(UiDron.T(observacion, 12, UiDron.Muted));
        }
        if (p.FuentesFallidas.Count > 0)
        {
            panel.Children.Add(UiDron.T($"Sin datos de: {string.Join(", ", p.FuentesFallidas)}.", 12, UiDron.Muted));
        }
        return panel;
    }

    private static Control PanelRanking(List<EvalAptitudDto> ranking)
    {
        var panel = new StackPanel { Spacing = 10 };
        for (var i = 0; i < ranking.Count; i++)
        {
            var c = ranking[i];
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };

            var textos = new StackPanel { Spacing = 4 };
            textos.Children.Add(UiDron.T(c.Nombre, 14, UiDron.Texto, FontWeight.SemiBold));
            textos.Children.Add(UiDron.BarraSimple(Math.Clamp(c.Puntaje, 0, 100), i == 0 ? "#2D7A3E" : "#9CA3AF"));
            if (c.Limitantes.Count > 0)
            {
                textos.Children.Add(UiDron.T($"Limitantes: {string.Join(", ", c.Limitantes)}", 12, UiDron.Muted));
            }
            fila.Children.Add(textos);

            var derecha = new StackPanel { Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(16, 0, 0, 0) };
            derecha.Children.Add(UiDron.T($"{UiDron.Num(c.Puntaje, "0")}/100", 14, UiDron.Texto, FontWeight.Bold));
            derecha.Children.Add(UiDron.Badge(Humanizar(c.Clase), i == 0 ? "#DCFCE7" : UiDron.MutedFondo, i == 0 ? "#166534" : UiDron.Muted));
            Grid.SetColumn(derecha, 1);
            fila.Children.Add(derecha);

            panel.Children.Add(fila);
        }
        return panel;
    }

    private static string Humanizar(string valor)
    {
        var texto = valor.Replace('_', ' ').ToLowerInvariant();
        return texto.Length == 0 ? texto : char.ToUpperInvariant(texto[0]) + texto[1..];
    }
}
