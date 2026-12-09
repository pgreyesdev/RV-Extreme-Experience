using UnityEngine;

/// <summary>
/// SENSOR: acelerómetro (interfaces multimodales).
/// "Walk-in-place": detecta pasos reales del jugador (picos en la aceleración vertical)
/// y avanza al jugador en la dirección horizontal de la mirada. Así se camina por la viga
/// sin joystick y con menos mareo que el movimiento continuo.
/// Alternativa accesible (Práctica 5, "andar con la vista"): si GazeWalk está activo, se avanza
/// mientras se mira al suelo con una inclinación entre minPitch y maxPitch. Al levantar la vista,
/// o al mirarse los pies, se para.
/// </summary>
public class StepDetector : MonoBehaviour
{
    [SerializeField] private Transform playerRig;          // raíz que se mueve
    [SerializeField] private Transform head;               // cámara
    [SerializeField] private float stepThreshold = 0.25f;  // en g, por encima de la gravedad
    [SerializeField] private float minTimeBetweenSteps = 0.35f;
    [SerializeField] private float stepLength = 0.5f;
    [SerializeField] private float stepDuration = 0.3f;
    [SerializeField] private bool keyboardInEditor = true;

    [Header("Andar con la vista (Práctica 5)")]
    [SerializeField] private float minPitch = 30f;
    [SerializeField] private float maxPitch = 70f;
    [SerializeField] private float gazeWalkSpeed = 0.8f;

    public bool Enabled { get; set; } = true;
    /// <summary>Modo de locomoción alternativo, se elige en el menú.</summary>
    public bool GazeWalk { get; set; }
    public float CurrentSpeed { get; private set; }

    private float lastStepTime;
    private float filteredMagnitude = 1f;
    private float remaining;

    private void Update()
    {
        if (Enabled && DetectStep()) remaining += stepLength;
        if (Enabled && GazeWalk && LookingAtFloor())
            remaining = Mathf.Max(remaining, gazeWalkSpeed * Time.deltaTime);

        // Repartimos el paso en el tiempo: movimiento suave, sin teletransportes bruscos.
        float speed = Mathf.Max(stepLength / stepDuration, gazeWalkSpeed);
        float delta = Mathf.Min(remaining, speed * Time.deltaTime);
        remaining -= delta;
        CurrentSpeed = delta / Mathf.Max(Time.deltaTime, 1e-5f);

        if (delta > 0f)
        {
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            playerRig.position += forward * delta;
        }
    }

    /// <summary>Ángulo de la mirada por debajo del horizonte, en grados (igual que en la Práctica 5).</summary>
    public float Pitch => -Mathf.Asin(Mathf.Clamp(head.forward.y, -1f, 1f)) * Mathf.Rad2Deg;

    private bool LookingAtFloor()
    {
        float pitch = Pitch;
        return pitch >= minPitch && pitch <= maxPitch;
    }

    private bool DetectStep()
    {
#if UNITY_EDITOR
        if (keyboardInEditor && Input.GetKeyDown(KeyCode.W)) return true;
#endif
        // Magnitud de la aceleración en g (en reposo ~1). Filtro paso bajo para quitar ruido.
        float magnitude = Input.acceleration.magnitude;
        filteredMagnitude = Mathf.Lerp(filteredMagnitude, magnitude, 0.2f);

        if (filteredMagnitude - 1f > stepThreshold && Time.time - lastStepTime > minTimeBetweenSteps)
        {
            lastStepTime = Time.time;
            return true;
        }
        return false;
    }
}
