using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Roles;

public class RolesPermisosView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly TextBlock lblError = UiDron.T(string.Empty, 14, "#DC2626");
    private readonly Dictionary<int, TextBlock> contadores = new();
    private readonly Dictionary<int, HashSet<int>> asignados = new();

    private List<RolSistema> roles = new();
    private List<PermisoSistema> permisos = new();

    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public RolesPermisosView()
    {
        Content = raiz;
        lblError.Margin = new Thickness(0, 0, 0, 16);
        lblError.IsVisible = false;
        DetachedFromVisualTree += (_, _) => visible = false;
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var tRoles = UsuariosAdminService.RolesAsync();
        var tPermisos = RolesService.PermisosAsync();

        var rRoles = await tRoles;
        var rPermisos = await tPermisos;

        roles = (rRoles.Dato ?? new List<RolSistema>()).OrderBy(r => r.Id).ToList();
        permisos = (rPermisos.Dato ?? new List<PermisoSistema>())
            .Where(p => string.IsNullOrEmpty(p.Estado) || p.Estado == "activo")
            .OrderBy(p => p.Nombre, StringComparer.Ordinal)
            .ToList();

        var tareas = roles.Select(async r => (r.Id, Resp: await RolesService.PermisosDeRolAsync(r.Id))).ToList();
        var resultados = await Task.WhenAll(tareas);

        asignados.Clear();
        string? falla = null;
        foreach (var (id, resp) in resultados)
        {
            if (!resp.Ok) falla ??= resp.Mensaje;
            asignados[id] = (resp.Dato ?? new List<RolPermisoDto>()).Select(x => x.PermisoId).ToHashSet();
        }

        if (!rRoles.Ok) falla = rRoles.Mensaje;
        else if (!rPermisos.Ok) falla = rPermisos.Mensaje;

        var huboFalla = !rRoles.Ok || !rPermisos.Ok || falla != null;
        error = huboFalla ? string.IsNullOrWhiteSpace(falla) ? "No se pudieron cargar los roles y permisos." : falla : null;
        cargando = false;
        if (!visible) return;
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task AbrirRolAsync(RolSistema? rol)
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new RolFormWindow(rol).ShowDialog<bool>(ventana);
        if (guardado) await CargarAsync();
    }

    private static string Modulo(string nombre)
    {
        var punto = nombre.IndexOf('.');
        var modulo = punto > 0 ? nombre[..punto] : "general";
        modulo = modulo.Replace('-', ' ').Replace('_', ' ');
        return char.ToUpperInvariant(modulo[0]) + modulo[1..];
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var acciones = new Control[] { UiDron.Btn("Nuevo rol", "primary", Ico.Mas, clic: () => _ = AbrirRolAsync(null)) };
        var cabecera = UiDron.Cabecera("Roles y Permisos", "Permisos de cada rol por módulo", null, acciones);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        var resumen = UiDron.Rejilla(3, 12, new Control[]
        {
            UiDron.StatCard(Ico.Info, "Roles", UiDron.T(roles.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
            UiDron.StatCard(Ico.Info, "Permisos", UiDron.T(permisos.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.Info, "Módulos", UiDron.T(permisos.Select(p => Modulo(p.Nombre)).Distinct().Count().ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
        });
        resumen.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(resumen);

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }
        if (cargando)
        {
            var t = UiDron.T("Cargando roles y permisos...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(lblError);

        if (!cargando && roles.Count > 0 && permisos.Count > 0)
        {
            var nota = UiDron.T("Marca o desmarca una casilla para dar o quitar el permiso al instante. Toca el nombre de un rol para editarlo.", 12, UiDron.Muted);
            nota.Margin = new Thickness(0, 0, 0, 12);
            raiz.Children.Add(nota);
            raiz.Children.Add(Matriz());
        }
        else if (!cargando && error == null)
        {
            raiz.Children.Add(UiCultivo.Vacio(Ico.Info, "Sin datos", "No hay roles o permisos registrados."));
        }
    }

    private Control Matriz()
    {
        contadores.Clear();
        var columnas = "*" + string.Concat(roles.Select(_ => ",130"));

        var contenido = new StackPanel();

        var encabezado = new Grid { ColumnDefinitions = new ColumnDefinitions(columnas), Margin = new Thickness(0, 0, 0, 8) };
        var titulo = UiDron.T("Permiso", 12, UiDron.Muted, FontWeight.SemiBold);
        titulo.VerticalAlignment = VerticalAlignment.Center;
        encabezado.Children.Add(titulo);
        for (var i = 0; i < roles.Count; i++)
        {
            var cabecera = CabeceraRol(roles[i]);
            Grid.SetColumn(cabecera, i + 1);
            encabezado.Children.Add(cabecera);
        }
        contenido.Children.Add(encabezado);

        foreach (var grupo in permisos.GroupBy(p => Modulo(p.Nombre)).OrderBy(g => g.Key, StringComparer.Create(new CultureInfo("es-CO"), true)))
        {
            var moduloTitulo = UiDron.T(grupo.Key, 13, UiDron.Primario, FontWeight.Bold);
            moduloTitulo.Margin = new Thickness(0, 14, 0, 6);
            contenido.Children.Add(moduloTitulo);

            foreach (var permiso in grupo) contenido.Children.Add(FilaPermiso(permiso, columnas));
        }

        return new Border
        {
            Background = Brushes.White,
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            Child = contenido,
        };
    }

    private Control CabeceraRol(RolSistema rol)
    {
        var panel = new StackPanel { Spacing = 2, HorizontalAlignment = HorizontalAlignment.Center };

        var nombre = UiDron.T(rol.Nombre, 13, UiDron.Texto, FontWeight.SemiBold);
        nombre.HorizontalAlignment = HorizontalAlignment.Center;
        nombre.TextAlignment = TextAlignment.Center;
        panel.Children.Add(nombre);

        if (rol.EsSistema)
        {
            var sistema = UiDron.Badge("Sistema", UiDron.MutedFondo, UiDron.Muted);
            sistema.HorizontalAlignment = HorizontalAlignment.Center;
            panel.Children.Add(sistema);
        }

        var cantidad = asignados.TryGetValue(rol.Id, out var set) ? set.Count : 0;
        var contador = UiDron.T($"{cantidad} permisos", 11, UiDron.Muted);
        contador.HorizontalAlignment = HorizontalAlignment.Center;
        contadores[rol.Id] = contador;
        panel.Children.Add(contador);

        var borde = new Border { Padding = new Thickness(4), Child = panel };
        return UiCultivo.Clic(borde, () => _ = AbrirRolAsync(rol));
    }

    private Control FilaPermiso(PermisoSistema permiso, string columnas)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(columnas), MinHeight = 44 };

        var texto = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 8, 4) };
        texto.Children.Add(UiDron.T(permiso.Nombre, 13, UiDron.Texto, FontWeight.Medium));
        if (!string.IsNullOrWhiteSpace(permiso.Descripcion))
            texto.Children.Add(UiDron.T(permiso.Descripcion, 12, UiDron.Muted));
        grid.Children.Add(texto);

        for (var i = 0; i < roles.Count; i++)
        {
            var rol = roles[i];
            var caja = new CheckBox
            {
                IsChecked = asignados.TryGetValue(rol.Id, out var set) && set.Contains(permiso.Id),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MinWidth = 0,
                Padding = new Thickness(0),
            };
            caja.Click += (_, _) => _ = AlternarAsync(caja, rol, permiso);
            Grid.SetColumn(caja, i + 1);
            grid.Children.Add(caja);
        }

        return new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = grid,
        };
    }

    private async Task AlternarAsync(CheckBox caja, RolSistema rol, PermisoSistema permiso)
    {
        var asignar = caja.IsChecked == true;
        lblError.IsVisible = false;
        caja.IsEnabled = false;

        bool ok;
        string? mensaje;
        if (asignar)
        {
            var r = await RolesService.AsignarAsync(rol.Id, permiso.Id);
            ok = r.Ok;
            mensaje = r.Mensaje;
        }
        else
        {
            var r = await RolesService.QuitarAsync(rol.Id, permiso.Id);
            ok = r.Ok;
            mensaje = r.Mensaje;
        }

        caja.IsEnabled = true;

        if (!ok)
        {
            caja.IsChecked = !asignar;
            lblError.Text = string.IsNullOrWhiteSpace(mensaje) ? "No se pudo actualizar el permiso." : mensaje;
            lblError.IsVisible = true;
            return;
        }

        if (!asignados.TryGetValue(rol.Id, out var set))
        {
            set = new HashSet<int>();
            asignados[rol.Id] = set;
        }
        if (asignar) set.Add(permiso.Id);
        else set.Remove(permiso.Id);

        if (contadores.TryGetValue(rol.Id, out var contador)) contador.Text = $"{set.Count} permisos";
    }
}
