using Google.XR.Cardboard;
using UnityEngine;

// Same as the Cardboard sample's CardboardStartup:
// - first launch: asks to scan the Cardboard viewer QR code
// - gear button: scan a viewer QR code again
// - X button: quit the app
// - keeps the screen awake and applies new viewer settings
public class LunaCardboardStartup : MonoBehaviour
{
    void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.brightness = 1.0f;

        if (!Api.HasDeviceParams())
        {
            Api.ScanDeviceParams();
        }
    }

    void Update()
    {
        if (Api.IsGearButtonPressed)
        {
            Api.ScanDeviceParams();
        }

        if (Api.IsCloseButtonPressed)
        {
            Application.Quit();
        }

        // Recenter is done by GlobalTriggerHold (hold 3 s), as the course Part 3 notes recommend.

        if (Api.HasNewDeviceParams())
        {
            Api.ReloadDeviceParams();
        }

        Api.UpdateScreenParams();
    }
}
