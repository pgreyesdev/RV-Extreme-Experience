using UnityEngine;

/// <summary>
/// Une el sensor de micrófono con la lógica de juego: en el borde de la viga,
/// gritar lanza el salto. Como alternativa accesible, también se puede mirar el botón "Saltar".
/// </summary>
public class JumpTrigger : MonoBehaviour
{
    [SerializeField] private MicrophoneLoudness microphone;
    [SerializeField] private GameObject shoutHintUI; // "¡Grita para saltar!"

    private void OnEnable()
    {
        if (microphone) microphone.OnShout += TryJump;
        if (GameManager.Instance) GameManager.Instance.OnStateChanged += HandleState;
    }
    private void OnDisable()
    {
        if (microphone) microphone.OnShout -= TryJump;
        if (GameManager.Instance) GameManager.Instance.OnStateChanged -= HandleState;
    }

    private void HandleState(GameManager.GameState s)
    {
        if (shoutHintUI) shoutHintUI.SetActive(s == GameManager.GameState.ReadyToJump);
    }

    public void TryJump() => GameManager.Instance.Jump();
}
