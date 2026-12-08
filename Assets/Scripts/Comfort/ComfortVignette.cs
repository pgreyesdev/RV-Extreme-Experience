using UnityEngine;

/// <summary>
/// Recomendación de diseño RV: reducir el campo de visión periférico (viñeta / "tunneling")
/// mientras el jugador se desplaza para disminuir el mareo (cybersickness).
/// Usa un CanvasGroup con una imagen de viñeta (centro transparente, bordes negros)
/// colocada como hija de la cámara a ~1 m.
/// </summary>
public class ComfortVignette : MonoBehaviour
{
    [SerializeField] private CanvasGroup vignette;
    [SerializeField] private Transform playerRig;
    [SerializeField] private float speedForMaxVignette = 10f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.85f;
    [SerializeField] private float fadeSpeed = 4f;
    [Tooltip("Opción de accesibilidad: se puede desactivar desde el menú.")]
    public bool comfortModeEnabled = true;

    private Vector3 lastPos;

    private void Start() => lastPos = playerRig.position;

    private void LateUpdate()
    {
        float speed = (playerRig.position - lastPos).magnitude / Mathf.Max(Time.deltaTime, 1e-5f);
        lastPos = playerRig.position;

        float target = comfortModeEnabled ? Mathf.Clamp01(speed / speedForMaxVignette) * maxAlpha : 0f;
        vignette.alpha = Mathf.MoveTowards(vignette.alpha, target, fadeSpeed * Time.deltaTime);
    }

    public void SetComfortMode(bool value) => comfortModeEnabled = value;
}
