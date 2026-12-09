using System;
using UnityEngine;

/// <summary>
/// Une los sensores con la lógica de juego: en el borde de la viga, gritar lanza el salto.
/// Como alternativa accesible, también se puede mirar el botón "Saltar".
/// Se suscribe por código al UnityEvent del botón con AddListener / RemoveListener, igual que
/// en la Práctica 5.2 con selectEntered del XR Grab Interactable.
/// Es notificador de OnJump(porVoz), que escuchan los logros.
/// </summary>
public class JumpTrigger : MonoBehaviour
{
    [SerializeField] private MicrophoneLoudness microphone;
    [SerializeField] private GazeButton jumpButton;
    [SerializeField] private GameObject shoutHintUI; // "¡Grita para saltar!"

    /// <summary>true si el salto se ha lanzado con la voz, false si ha sido con la mirada.</summary>
    public event Action<bool> OnJump;

    private void OnEnable()
    {
        if (microphone) microphone.OnShout += JumpByVoice;
        if (jumpButton) jumpButton.onActivate.AddListener(JumpByGaze);
        if (GameManager.Instance) GameManager.Instance.OnStateChanged += HandleState;
    }

    private void OnDisable()
    {
        if (microphone) microphone.OnShout -= JumpByVoice;
        if (jumpButton) jumpButton.onActivate.RemoveListener(JumpByGaze);
        if (GameManager.Instance) GameManager.Instance.OnStateChanged -= HandleState;
    }

    private void HandleState(GameManager.GameState s)
    {
        if (shoutHintUI) shoutHintUI.SetActive(s == GameManager.GameState.ReadyToJump);
    }

    private void JumpByVoice() => TryJump(true);
    private void JumpByGaze()  => TryJump(false);

    /// <summary>Se mantiene público por compatibilidad con escenas antiguas que lo enlazaban en el inspector.</summary>
    public void TryJump() => TryJump(false);

    private void TryJump(bool byVoice)
    {
        var gm = GameManager.Instance;
        if (gm.State != GameManager.GameState.ReadyToJump) return;
        gm.Jump();
        OnJump?.Invoke(byVoice);
    }
}
