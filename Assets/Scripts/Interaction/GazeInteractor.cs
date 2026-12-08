using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interacción por mirada (gaze + dwell time) pensada para Cardboard, donde no hay mandos.
/// Va en la cámara principal. Lanza un rayo hacia delante y, si el objeto implementa IGazeable,
/// rellena un retículo circular y lo activa al completarse.
/// También acepta el botón del visor (toque de pantalla) como activación inmediata.
/// </summary>
public class GazeInteractor : MonoBehaviour
{
    [SerializeField] private float maxDistance = 20f;
    [SerializeField] private float dwellTime = 1.5f;
    [SerializeField] private LayerMask interactableLayers = ~0;
    [Tooltip("Image con Fill Method = Radial360 que actúa de retículo de progreso.")]
    [SerializeField] private Image reticleFill;

    private IGazeable current;
    private float timer;

    private void Update()
    {
        IGazeable hitTarget = null;
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, maxDistance, interactableLayers))
            hitTarget = hit.collider.GetComponentInParent<IGazeable>();

        // Si el objeto mirado se destruyó (p. ej. un Collectible recogido), lo olvidamos sin llamar a OnGazeExit.
        if (current is Object destroyed && destroyed == null) current = null;

        if (hitTarget != current)
        {
            current?.OnGazeExit();
            current = hitTarget;
            current?.OnGazeEnter();
            timer = 0f;
        }

        if (current == null) { SetFill(0f); return; }

        timer += Time.deltaTime;
        SetFill(timer / dwellTime);

        bool triggerPressed = Input.GetMouseButtonDown(0) ||
                              (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

        if (timer >= dwellTime || triggerPressed)
        {
            current.OnGazeActivate();
            timer = float.NegativeInfinity; // evita activaciones repetidas hasta salir del objeto
        }
    }

    private void SetFill(float value)
    {
        if (reticleFill != null) reticleFill.fillAmount = Mathf.Clamp01(value);
    }
}
