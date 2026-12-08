using System;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

/// <summary>
/// SENSOR: micrófono (interfaces multimodales).
/// Mide el volumen (RMS -> dB) de la entrada de audio y dispara OnShout cuando el jugador
/// grita por encima de un umbral durante un tiempo mínimo. En el juego, gritar "¡YA!" lanza el salto.
/// </summary>
public class MicrophoneLoudness : MonoBehaviour
{
    [SerializeField] private int sampleWindow = 256;
    [Tooltip("Umbral en dB (0 = máximo). Calíbralo en el dispositivo real; -20 suele funcionar.")]
    [SerializeField] private float shoutThresholdDb = -20f;
    [SerializeField] private float minShoutDuration = 0.25f;

    public event Action OnShout;
    public float CurrentDb { get; private set; } = -80f;

    private AudioClip micClip;
    private string device;
    private float aboveTime;
    private readonly float[] samples = new float[1024];

    private void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            Permission.RequestUserPermission(Permission.Microphone);
#endif
        StartMic();
    }

    private void StartMic()
    {
        if (Microphone.devices.Length == 0) { Debug.LogWarning("[Mic] No hay micrófono disponible."); return; }
        device = Microphone.devices[0];
        micClip = Microphone.Start(device, true, 1, AudioSettings.outputSampleRate);
    }

    private void Update()
    {
        if (micClip == null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // El permiso puede concederse después de Start
            if (Permission.HasUserAuthorizedPermission(Permission.Microphone)) StartMic();
#endif
            return;
        }

        int window = Mathf.Min(sampleWindow, samples.Length);
        int pos = Microphone.GetPosition(device) - window;
        if (pos < 0) return;

        micClip.GetData(samples, pos);
        float sum = 0f;
        for (int i = 0; i < window; i++) sum += samples[i] * samples[i];
        float rms = Mathf.Sqrt(sum / window);
        CurrentDb = 20f * Mathf.Log10(Mathf.Max(rms, 1e-4f));

        if (CurrentDb > shoutThresholdDb)
        {
            aboveTime += Time.deltaTime;
            if (aboveTime >= minShoutDuration)
            {
                OnShout?.Invoke();
                aboveTime = float.NegativeInfinity; // un disparo por grito
            }
        }
        else aboveTime = 0f;
    }

    private void OnDisable()
    {
        if (device != null && Microphone.IsRecording(device)) Microphone.End(device);
    }
}
