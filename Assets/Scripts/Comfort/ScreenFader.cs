using System.Collections;
using UnityEngine;

/// <summary>
/// Fundido a negro para transiciones de escena/fase (evita cortes bruscos de cámara,
/// una de las recomendaciones básicas de confort en RV). Se dispara en Fallen y Landed.
/// </summary>
public class ScreenFader : MonoBehaviour
{
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private float duration = 1f;

    private void OnEnable()  { if (GameManager.Instance) GameManager.Instance.OnStateChanged += HandleState; }
    private void OnDisable() { if (GameManager.Instance) GameManager.Instance.OnStateChanged -= HandleState; }

    private void HandleState(GameManager.GameState s)
    {
        if (s == GameManager.GameState.Fallen) StartCoroutine(FadeAndRestart());
    }

    private IEnumerator FadeAndRestart()
    {
        yield return Fade(0f, 1f);
        yield return new WaitForSeconds(0.5f);
        GameManager.Instance.Restart();
    }

    public IEnumerator Fade(float from, float to)
    {
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            fadeGroup.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        fadeGroup.alpha = to;
    }
}
