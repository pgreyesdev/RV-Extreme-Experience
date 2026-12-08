using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Orienta la cámara con el tracking de cabeza 3DoF del visor (giroscopio a través de XR).
/// Solo rotación: la cámara nunca se mueve sin que el jugador mueva la cabeza.
/// En el editor, sin visor, se mira con el ratón manteniendo Alt o el botón derecho.
/// </summary>
public class HeadTracking : MonoBehaviour
{
    [SerializeField] private bool mouseLookInEditor = true;
    [SerializeField] private float mouseSensitivity = 2f;

    private static readonly List<InputDevice> devices = new List<InputDevice>();
    private float yaw, pitch;

    private void OnEnable()  => Application.onBeforeRender += OnBeforeRender;
    private void OnDisable() => Application.onBeforeRender -= OnBeforeRender;

    // Se vuelve a aplicar justo antes de renderizar para reducir la latencia.
    private void OnBeforeRender() => TryApplyXRRotation();

    private void Update()
    {
        if (TryApplyXRRotation()) return;
        if (!Application.isEditor || !mouseLookInEditor) return;

        bool look = Input.GetMouseButton(1) || Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        if (!look) return;
        yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -85f, 85f);
        transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private bool TryApplyXRRotation()
    {
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, devices);
        foreach (var device in devices)
        {
            if (device.TryGetFeatureValue(CommonUsages.centerEyeRotation, out Quaternion rot) ||
                device.TryGetFeatureValue(CommonUsages.deviceRotation, out rot))
            {
                transform.localRotation = rot;
                return true;
            }
        }
        return false;
    }
}
