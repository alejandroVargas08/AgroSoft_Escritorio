using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Usuarios;

public static class UiUsuario
{
    public static string EtiquetaEstado(string estado) => estado switch
    {
        "activo" => "Activo",
        "inactivo" => "Inactivo",
        "suspendido" => "Suspendido",
        "pendiente" => "Pendiente",
        "rechazado" => "Rechazado",
        _ => estado,
    };

    public static Border Estado(string estado) => estado switch
    {
        "activo" => UiDron.Badge("Activo", "#569058", "#FFFFFF"),
        "pendiente" => UiDron.Badge("Pendiente", "#FEF3C7", "#B45309"),
        "suspendido" or "rechazado" => UiDron.Badge(EtiquetaEstado(estado), "#FEE2E2", "#B91C1C"),
        _ => UiDron.Badge(EtiquetaEstado(estado), UiDron.MutedFondo, UiDron.Muted),
    };

    public static Border Rol(string nombre) => nombre switch
    {
        "Administrador" => UiDron.Badge(nombre, "#EDE9FE", "#6D28D9"),
        "Instructor" => UiDron.Badge(nombre, "#DBEAFE", "#1D4ED8"),
        "Aprendiz" => UiDron.Badge(nombre, "#D1FAE5", "#047857"),
        _ => UiDron.Badge(nombre, UiDron.MutedFondo, UiDron.Muted),
    };

    public static string NombreRol(IEnumerable<RolSistema> roles, int id) =>
        roles.FirstOrDefault(r => r.Id == id)?.Nombre ?? $"Rol #{id}";

    public static string NombreFicha(IEnumerable<FichaFormacion> programas, int? id, string? idFicha)
    {
        if (id is not int programaId) return "—";
        var programa = programas.FirstOrDefault(p => p.Id == programaId);
        if (programa != null) return $"Ficha {programa.Ficha}";
        return string.IsNullOrWhiteSpace(idFicha) ? $"Programa #{programaId}" : $"Ficha {idFicha}";
    }

    public static string Ingreso(string? valor) => string.IsNullOrWhiteSpace(valor) ? "Nunca" : UiCultivo.Fecha(valor);

    public static string Normalizar(string? texto)
    {
        var d = (texto ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(d.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }

    public static Border Fila(Control contenido, Action? clic)
    {
        var borde = new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12),
            Child = contenido,
        };
        if (clic == null) return borde;
        borde.PointerEntered += (_, _) => borde.Background = UiDron.C("#F9FAFB");
        borde.PointerExited += (_, _) => borde.Background = UiDron.C("#FFFFFF");
        return (Border)UiCultivo.Clic(borde, clic);
    }
}
