using UnityEngine;

/// <summary>
/// Material de obra suelto sobre la viga (tuercas, latas...). Física de la Práctica 2:
/// - Rigidbody DINÁMICO con un Physics Material con rebote (lo asigna el constructor de escena).
/// - Al mirarlo (dwell) o pulsar el botón del visor se lanza al vacío con AddForce(Impulse).
///   La entrada se lee fuera de la física y la fuerza se aplica en FixedUpdate.
/// - OnCollisionEnter: suena un golpe metálico proporcional a la velocidad del choque.
/// También lo empuja el cuerpo del jugador (Rigidbody kinematic) si camina contra él.
/// Ver cuánto tarda en llegar al suelo es parte del vértigo de la experiencia.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class LooseDebris : MonoBehaviour, IGazeable
{
    [SerializeField] private float pushForce = 1.5f;
    [SerializeField] private float upwardBias = 0.4f;
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private float minHitSpeed = 0.5f;
    [SerializeField] private Color highlightColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private float destroyBelowY = -20f;

    private Rigidbody rb;
    private Renderer rend;
    private Color baseColor;
    private bool pushRequested;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rend = GetComponentInChildren<Renderer>();
        if (rend) baseColor = rend.material.color;
    }

    public void OnGazeEnter() { if (rend) rend.material.color = highlightColor; }
    public void OnGazeExit()  { if (rend) rend.material.color = baseColor; }
    public void OnGazeActivate() => pushRequested = true;

    private void FixedUpdate()
    {
        if (!pushRequested) return;
        pushRequested = false;

        // Lejos de quien lo mira, en horizontal, y un poco hacia arriba.
        Transform cam = Camera.main ? Camera.main.transform : null;
        Vector3 away = cam ? Vector3.ProjectOnPlane(transform.position - cam.position, Vector3.up) : transform.forward;
        if (away.sqrMagnitude < 1e-4f) away = transform.right;
        Vector3 dir = away.normalized + Vector3.up * upwardBias;

        // Impulse: toda la fuerza de golpe teniendo en cuenta la masa (Práctica 2, ejercicio 5).
        rb.AddForce(dir.normalized * pushForce, ForceMode.Impulse);
    }

    private void OnCollisionEnter(Collision collision)
    {
        float speed = collision.relativeVelocity.magnitude;
        if (speed < minHitSpeed) return;
        Debug.Log($"{name} ha chocado con {collision.gameObject.name} a {speed:0.0} m/s");
        if (hitClip)
            AudioSource.PlayClipAtPoint(hitClip, collision.GetContact(0).point, Mathf.Clamp01(speed / 10f));
    }

    private void Update()
    {
        if (transform.position.y < destroyBelowY) Destroy(gameObject);
    }
}
