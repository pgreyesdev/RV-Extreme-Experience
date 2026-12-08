using UnityEngine;
using UnityEngine.Events;

/// <summary>Botón 3D activable con la mirada. Configura la acción en el inspector (onActivate).</summary>
[RequireComponent(typeof(Collider))]
public class GazeButton : MonoBehaviour, IGazeable
{
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color highlightColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private AudioSource clickSound;
    public UnityEvent onActivate;

    private void Reset() => targetRenderer = GetComponent<Renderer>();

    public void OnGazeEnter() { if (targetRenderer) targetRenderer.material.color = highlightColor; }
    public void OnGazeExit()  { if (targetRenderer) targetRenderer.material.color = normalColor; }

    public void OnGazeActivate()
    {
        if (clickSound) clickSound.Play();
        onActivate?.Invoke();
    }
}
