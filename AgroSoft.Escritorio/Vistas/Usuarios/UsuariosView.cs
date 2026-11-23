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

namespace AgroSoft.Escritorio.Vistas.Usuarios;

public class UsuariosView : UserControl
{
    private const string Columnas = "2*,150,1.6*,110,110";

    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel barra = new() { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel lista = new();
    private readonly TextBox txtBusqueda = VentanaModal.Texto("Buscar por nombre, correo o identificación...");

    private List<UsuarioAdmin> usuarios = new();
    private List<RolSistema> roles = new();
    private List<FichaFormacion> programas = new();

    private string busqueda = string.Empty;
    private int? filtroRol;
    private string? filtroEstado;
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public UsuariosView()
    {
        Content = raiz;

        txtBusqueda.Width = 320;
        txtBusqueda.PropertyChanged += (_, e) =>
        {
            if (e.Property != TextBox.TextProperty) return;
            busqueda = txtBusqueda.Text ?? string.Empty;
            PintarLista();
        };

        DetachedFromVisualTree += (_, _) => visible = false;
        ArmarFiltros();
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var tUsuarios = UsuariosAdminService.ListarAsync();
        var tRoles = UsuariosAdminService.RolesAsync();
        var tProgramas = UsuariosAdminService.ProgramasAsync();

        var rUsuarios = await tUsuarios;
        var rRoles = await tRoles;
        var rProgramas = await tProgramas;

        usuarios = rUsuarios.Dato ?? new List<UsuarioAdmin>();
        roles = rRoles.Ok ? rRoles.Dato ?? new List<RolSistema>() : new List<RolSistema>();
        programas = rProgramas.Ok ? rProgramas.Dato ?? new List<FichaFormacion>() : new List<FichaFormacion>();

        error = rUsuarios.Ok ? null : string.IsNullOrWhiteSpace(rUsuarios.Mensaje) ? "No se pudieron cargar los usuarios." : rUsuarios.Mensaje;
        cargando = false;
        if (!visible) return;
        ArmarFiltros();
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task NuevoAsync()
    {
        if (Ventana() is not Window ventana) return;
        await new NuevoUsuarioWindow(roles, programas).ShowDialog(ventana);
        await CargarAsync();
    }

    private async Task AbrirAsync(UsuarioAdmin usuario)
    {
        if (Ventana() is not Window ventana) return;
        var esYo = SesionActual.Usuario?.Id == usuario.Id;
        await new UsuarioDetalleWindow(usuario, roles, programas, esYo).ShowDialog(ventana);
        await CargarAsync();
    }

    private void ArmarFiltros()
    {
        barra.Children.Clear();
        barra.Children.Add(txtBusqueda);

        var opcionesRol = new List<(string, object?)> { ("Todos los roles", null) };
        opcionesRol.AddRange(roles.OrderBy(r => r.Nombre).Select(r => (r.Nombre, (object?)r.Id)));
        var comboRol = VentanaModal.Opciones(opcionesRol, filtroRol);
        comboRol.Width = 190;
        comboRol.SelectionChanged += (_, _) =>
        {
            filtroRol = VentanaModal.Valor(comboRol) as int?;
            PintarLista();
        };
        barra.Children.Add(comboRol);

        var opcionesEstado = new List<(string, object?)> { ("Todos los estados", null) };
        opcionesEstado.AddRange(new[] { "activo", "inactivo", "suspendido", "pendiente", "rechazado" }
            .Select(e => (UiUsuario.EtiquetaEstado(e), (object?)e)));
        var comboEstado = VentanaModal.Opciones(opcionesEstado, filtroEstado);
        comboEstado.Width = 190;
        comboEstado.SelectionChanged += (_, _) =>
        {
            filtroEstado = VentanaModal.Valor(comboEstado) as string;
            PintarLista();
        };
        barra.Children.Add(comboEstado);
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var acciones = new Control[] { UiDron.Btn("Nuevo usuario", "primary", Ico.Mas, clic: () => _ = NuevoAsync()) };
        var cabecera = UiDron.Cabecera("Gestión de Usuarios", "Usuarios del sistema, roles y estado de las cuentas", null, acciones);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(Resumen());

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }
        if (cargando)
        {
            var t = UiDron.T("Cargando usuarios...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(barra);
        raiz.Children.Add(lista);
        PintarLista();
    }

    private Control Resumen()
    {
        var activos = usuarios.Count(u => u.Estado == "activo");
        var pendientes = usuarios.Count(u => u.Estado == "pendiente");
        var bloqueados = usuarios.Count(u => u.Estado is "inactivo" or "suspendido" or "rechazado");

        var grid = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(Ico.Info, "Total", UiDron.T(usuarios.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.CheckCirculo, "Activos", UiDron.T(activos.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
            UiDron.StatCard(Ico.Alerta, "Pendientes", UiDron.T(pendientes.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, pendientes > 0 ? "red" : "emerald"),
            UiDron.StatCard(Ico.Info, "Inactivos o suspendidos", UiDron.T(bloqueados.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
        });
        grid.Margin = new Thickness(0, 0, 0, 24);
        return grid;
    }

    private IEnumerable<UsuarioAdmin> Filtrados()
    {
        var q = UiUsuario.Normalizar(busqueda);
        return usuarios
            .Where(u => filtroRol == null || u.RolId == filtroRol)
            .Where(u => filtroEstado == null || u.Estado == filtroEstado)
            .Where(u => q.Length == 0 || UiUsuario.Normalizar($"{u.Nombre} {u.Apellido} {u.Correo} {u.Identificacion}").Contains(q))
            .OrderBy(u => u.Apellido, StringComparer.Create(new CultureInfo("es-CO"), true))
            .ThenBy(u => u.Nombre, StringComparer.Create(new CultureInfo("es-CO"), true));
    }

    private void PintarLista()
    {
        lista.Children.Clear();
        var items = Filtrados().ToList();

        var conteo = UiDron.T($"{items.Count} usuario{(items.Count != 1 ? "s" : string.Empty)}", 14, UiDron.Muted);
        conteo.Margin = new Thickness(0, 0, 0, 12);
        lista.Children.Add(conteo);

        if (!cargando && items.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(Ico.Info,
                usuarios.Count == 0 ? "Sin usuarios" : "Sin resultados",
                usuarios.Count == 0 ? "Todavía no hay usuarios registrados." : "Prueba cambiando la búsqueda o los filtros."));
            return;
        }

        lista.Children.Add(Encabezado());

        var filas = new StackPanel { Spacing = 8 };
        foreach (var usuario in items) filas.Children.Add(Fila(usuario));
        lista.Children.Add(filas);
    }

    private static Control Encabezado()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(Columnas), Margin = new Thickness(12, 0, 12, 6) };
        var titulos = new[] { "Usuario", "Rol", "Ficha", "Estado", "Último ingreso" };
        for (var i = 0; i < titulos.Length; i++)
        {
            var t = UiDron.T(titulos[i], 12, UiDron.Muted, FontWeight.SemiBold);
            Grid.SetColumn(t, i);
            grid.Children.Add(t);
        }
        return grid;
    }

    private Control Fila(UsuarioAdmin usuario)
    {
        var nombre = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        nombre.Children.Add(UiDron.T(usuario.NombreCompleto, 14, UiDron.Texto, FontWeight.SemiBold));
        var correo = UiDron.T(usuario.Correo, 12, UiDron.Muted);
        correo.MaxLines = 1;
        correo.TextTrimming = TextTrimming.CharacterEllipsis;
        nombre.Children.Add(correo);

        var rol = UiUsuario.Rol(UiUsuario.NombreRol(roles, usuario.RolId));
        rol.HorizontalAlignment = HorizontalAlignment.Left;
        rol.VerticalAlignment = VerticalAlignment.Center;

        var ficha = UiDron.T(UiUsuario.NombreFicha(programas, usuario.ProgramaFormacionId, usuario.IdFicha), 12, UiDron.Muted);
        ficha.VerticalAlignment = VerticalAlignment.Center;
        ficha.MaxLines = 1;
        ficha.TextTrimming = TextTrimming.CharacterEllipsis;

        var estado = UiUsuario.Estado(usuario.Estado);
        estado.HorizontalAlignment = HorizontalAlignment.Left;
        estado.VerticalAlignment = VerticalAlignment.Center;

        var ingreso = UiDron.T(UiUsuario.Ingreso(usuario.UltimoIngreso), 12, UiDron.Muted);
        ingreso.VerticalAlignment = VerticalAlignment.Center;

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(Columnas) };
        var celdas = new Control[] { nombre, rol, ficha, estado, ingreso };
        for (var i = 0; i < celdas.Length; i++)
        {
            Grid.SetColumn(celdas[i], i);
            grid.Children.Add(celdas[i]);
        }

        return UiUsuario.Fila(grid, () => _ = AbrirAsync(usuario));
    }
}
