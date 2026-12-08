using System.Collections;
using UnityEngine;

/// <summary>
/// Montacargas abierto: al entrar en el estado Elevator sube la plataforma (y al jugador con ella)
/// con aceleración y frenada suaves (SmoothStep, recomendación de confort) y al llegar arriba
/// llama a GameManager.ReachBeam().
/// </summary>
public class ElevatorLift : MonoBehaviour
{
    [SerializeField] private Transform platform;
    [SerializeField] private Transform playerRig;
    [SerializeField] private float travelHeight = 60f;
    [SerializeField] private float duration = 15f;
    [SerializeField] private float startDelay = 1f;
    [SerializeField] private AudioSource motorAudio;

    private bool running;

    private void Start()
    {
        if (GameManager.Instance) GameManager.Instance.OnStateChanged += HandleState;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance) GameManager.Instance.OnStateChanged -= HandleState;
    }

    private void HandleState(GameManager.GameState s)
    {
        if (s == GameManager.GameState.Elevator && !running) StartCoroutine(Ride());
    }

    private IEnumerator Ride()
    {
        running = true;
        yield return new WaitForSeconds(startDelay);
        if (motorAudio && motorAudio.clip) motorAudio.Play();

        Vector3 start = platform.position;
        Vector3 end = start + Vector3.up * travelHeight;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            MoveTo(Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t / duration)));
            yield return null;
        }
        MoveTo(end);

        if (motorAudio) motorAudio.Stop();
        running = false;
        GameManager.Instance.ReachBeam();
    }

    private void MoveTo(Vector3 target)
    {
        Vector3 delta = target - platform.position;
        platform.position = target;
        playerRig.position += delta;
    }
}
