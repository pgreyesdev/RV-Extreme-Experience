using Google.XR.Cardboard;
using UnityEngine;

/// <summary>
/// Inicializa el Cardboard XR Plugin (de la Práctica 5, basado en el sample "Hello Cardboard").
/// - Primera ejecución: si no hay parámetros del visor guardados, abre el escáner del QR.
/// - Botón del engranaje: vuelve a escanear el QR. Botón X: sale de la aplicación.
/// - Mantener pulsado el botón del visor: recentra la vista.
/// Api.UpdateScreenParams() necesita el cargador de Cardboard, que solo arranca en el móvil;
/// por eso, como en la Práctica 5, se excluye del editor con una directiva de compilación.
/// </summary>
public class CardboardStartup : MonoBehaviour
{
    private void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.brightness = 1f;

        if (!Api.HasDeviceParams())
            Api.ScanDeviceParams();
    }

    private void Update()
    {
        if (Api.IsGearButtonPressed) Api.ScanDeviceParams();
        if (Api.IsCloseButtonPressed) Application.Quit();
        if (Api.IsTriggerHeldPressed) Api.Recenter();
        if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();

#if !UNITY_EDITOR
        Api.UpdateScreenParams();
#endif
    }
}
