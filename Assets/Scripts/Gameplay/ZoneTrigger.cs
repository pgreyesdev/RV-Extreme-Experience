using UnityEngine;

/// <summary>
/// Trigger genérico para cambiar de fase: final de la viga, zona de caída, diana de aterrizaje.
/// El jugador (rig) debe tener un Collider, un Rigidbody kinematic y la etiqueta "Player".
/// </summary>
[RequireComponent(typeof(Collider))]
public class ZoneTrigger : MonoBehaviour
{
    public enum ZoneType { BeamStart, BeamEnd, Fall, LandingTarget }

    [SerializeField] private ZoneType type;
    [SerializeField] private int landingBonus = 100;

    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        var gm = GameManager.Instance;
        switch (type)
        {
            case ZoneType.BeamStart:     gm.ReachBeam(); break;
            case ZoneType.BeamEnd:       gm.ReachBeamEnd(); break;
            case ZoneType.Fall:          if (gm.State != GameManager.GameState.Gliding) gm.Fall(); break;
            case ZoneType.LandingTarget: if (gm.State == GameManager.GameState.Gliding) gm.Land(landingBonus); break;
        }
    }
}
