using System.Threading;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Vistas.Login;
using Avalonia.Controls;

namespace AgroSoft.Escritorio.Biometria;

public static class CapturaRostro
{
    public static async Task<ResultadoBiometria> CapturarAsync(Window duenio, string accion)
    {
        var cancelar = new CancellationTokenSource();
        CamaraWindow? camara = null;
        var resultado = await ServidorBiometria.CapturarAsync("rostro", accion, url =>
        {
            camara = new CamaraWindow(url);
            camara.Closed += (_, _) => cancelar.Cancel();
            camara.Show(duenio);
            return true;
        }, cancelar.Token);
        camara?.Close();
        duenio.Activate();
        return resultado;
    }
}
