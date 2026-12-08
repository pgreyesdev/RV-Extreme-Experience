using UnityEngine;

/// <summary>
/// "Cuerpo" del jugador. El rig es kinematic (no le afecta la gravedad de PhysX), así que aquí:
/// - En la viga (Beam/ReadyToJump): si no hay suelo bajo los pies, cae; si cae demasiado, Fall().
/// - Al aterrizar (Landed): desciende suavemente hasta la azotea.
/// - Planeando (Gliding): si choca con un edificio o el suelo, Fall().
/// </summary>
public class PlayerBody : MonoBehaviour
{
    [SerializeField] private Transform playerRig;
    [SerializeField] private float gravity = 9.81f;
    [SerializeField] private float groundProbeRadius = 0.1f;
    [SerializeField] private float maxFallBeforeFail = 6f;
    [SerializeField] private float landingDescentSpeed = 4f;
    [SerializeField] private float crashRadius = 0.5f;
    [Tooltip("Segundos tras el salto en los que no se comprueba el choque (para despegar de la viga).")]
    [SerializeField] private float crashGraceTime = 1f;
    [SerializeField] private LayerMask groundLayers = Physics.DefaultRaycastLayers;

    private const float ProbeHeight = 0.5f;
    private float verticalSpeed;
    private float lastGroundY;
    private float glideTime;

    private void Start() => lastGroundY = playerRig.position.y;

    private void Update()
    {
        var gm = GameManager.Instance;
        if (!gm) return;

        switch (gm.State)
        {
            case GameManager.GameState.Beam:
            case GameManager.GameState.ReadyToJump:
                verticalSpeed -= gravity * Time.deltaTime;
                MoveDown(-verticalSpeed * Time.deltaTime);
                if (lastGroundY - playerRig.position.y > maxFallBeforeFail) gm.Fall();
                break;

            case GameManager.GameState.Landed:
                verticalSpeed = -landingDescentSpeed;
                MoveDown(landingDescentSpeed * Time.deltaTime);
                break;

            case GameManager.GameState.Gliding:
                glideTime += Time.deltaTime;
                Vector3 chest = playerRig.position + Vector3.up * 0.9f;
                if (glideTime > crashGraceTime &&
                    (Physics.CheckSphere(chest, crashRadius, groundLayers, QueryTriggerInteraction.Ignore) ||
                     playerRig.position.y < 0.5f))
                    gm.Fall();
                break;

            case GameManager.GameState.Fallen:
                // Sigue cayendo mientras el ScreenFader funde a negro.
                verticalSpeed -= gravity * Time.deltaTime;
                playerRig.position += Vector3.up * verticalSpeed * Time.deltaTime;
                break;

            default:
                verticalSpeed = 0f;
                glideTime = 0f;
                lastGroundY = playerRig.position.y;
                break;
        }
    }

    /// <summary>Baja el rig hasta 'distance' metros, deteniéndose sobre el primer suelo que encuentre.</summary>
    private void MoveDown(float distance)
    {
        Vector3 origin = playerRig.position + Vector3.up * ProbeHeight;
        float probe = ProbeHeight - groundProbeRadius + distance + 0.05f;
        if (Physics.SphereCast(origin, groundProbeRadius, Vector3.down, out RaycastHit hit, probe,
                               groundLayers, QueryTriggerInteraction.Ignore))
        {
            Vector3 p = playerRig.position;
            p.y = hit.point.y;
            playerRig.position = p;
            verticalSpeed = 0f;
            lastGroundY = p.y;
        }
        else playerRig.position += Vector3.down * distance;
    }
}
