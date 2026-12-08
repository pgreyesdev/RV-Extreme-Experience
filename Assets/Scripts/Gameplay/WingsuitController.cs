using UnityEngine;

/// <summary>
/// Planeo con traje de alas. Se dirige con la cabeza (giroscopio del móvil a través del
/// tracking del visor): mirar a izquierda/derecha gira, mirar abajo acelera y pierde altura,
/// mirar al frente planea. Se activa cuando el GameManager entra en Gliding.
/// </summary>
public class WingsuitController : MonoBehaviour
{
    [SerializeField] private Transform playerRig;
    [SerializeField] private Transform head;
    [SerializeField] private float baseSpeed = 12f;
    [SerializeField] private float maxSpeed = 25f;
    [SerializeField] private float sinkRate = 3f;
    [SerializeField] private float turnSmoothing = 1.5f;
    [SerializeField] private AudioSource windAudio;

    private bool active;
    private Vector3 velocityDir;
    private float speed;

    private void OnEnable()
    {
        if (GameManager.Instance) GameManager.Instance.OnStateChanged += HandleState;
    }
    private void OnDisable()
    {
        if (GameManager.Instance) GameManager.Instance.OnStateChanged -= HandleState;
    }

    private void HandleState(GameManager.GameState s)
    {
        active = s == GameManager.GameState.Gliding;
        if (active)
        {
            velocityDir = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            speed = baseSpeed;
            if (windAudio) windAudio.Play();
        }
        else if (windAudio) windAudio.Stop();
    }

    private void Update()
    {
        if (!active) return;

        // Inclinación de la cabeza: pitch negativo = mirar abajo
        float pitch = Vector3.Dot(head.forward, Vector3.down); // 0 al frente, 1 mirando abajo
        float targetSpeed = Mathf.Lerp(baseSpeed, maxSpeed, Mathf.Clamp01(pitch * 2f));
        speed = Mathf.Lerp(speed, targetSpeed, Time.deltaTime);

        Vector3 desired = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        velocityDir = Vector3.Slerp(velocityDir, desired, Time.deltaTime * turnSmoothing).normalized;

        Vector3 move = velocityDir * speed + Vector3.down * (sinkRate + pitch * 8f);
        playerRig.position += move * Time.deltaTime;

        if (windAudio) windAudio.pitch = Mathf.Lerp(0.8f, 1.5f, (speed - baseSpeed) / (maxSpeed - baseSpeed));
    }
}
