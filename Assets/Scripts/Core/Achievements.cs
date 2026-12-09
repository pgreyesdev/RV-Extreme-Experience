using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Logros de la partida (patrón Observador de la Práctica 4, como "Recompensas" del ejercicio 7).
/// Es a la vez OBSERVADOR y NOTIFICADOR:
/// - Escucha el evento estático Collectible.OnCollected (no necesita referencias a cada bandera),
///   el evento OnJump de JumpTrigger y OnStateChanged del GameManager.
/// - Lanza OnAchievement(nombre, conseguidos) para que la UI (u otros objetos) reaccionen
///   sin que este script sepa quién los escucha.
/// </summary>
public class Achievements : MonoBehaviour
{
    public delegate void NewAchievement(string name, int unlockedCount);
    public event NewAchievement OnAchievement;

    [SerializeField] private JumpTrigger jumpTrigger;
    [SerializeField] private int totalFlags = 4;
    [SerializeField] private int bonusPerAchievement = 25;

    public const string AllFlags = "Equilibrista: todas las banderas";
    public const string Shout = "Grito de guerra: saltar gritando";
    public const string Landing = "Piloto: aterrizar en la diana";

    private readonly List<string> unlocked = new List<string>();
    private int flags;

    public IReadOnlyList<string> Unlocked => unlocked;

    private void Start()
    {
        Collectible.OnCollected += HandleCollected;
        if (jumpTrigger) jumpTrigger.OnJump += HandleJump;
        if (GameManager.Instance) GameManager.Instance.OnStateChanged += HandleState;
    }

    private void OnDestroy()
    {
        // Los eventos estáticos sobreviven a la escena: hay que darse de baja siempre.
        Collectible.OnCollected -= HandleCollected;
        if (jumpTrigger) jumpTrigger.OnJump -= HandleJump;
        if (GameManager.Instance) GameManager.Instance.OnStateChanged -= HandleState;
    }

    private void HandleCollected(Collectible c)
    {
        flags++;
        if (flags == totalFlags) Unlock(AllFlags);
    }

    private void HandleJump(bool byVoice)
    {
        if (byVoice) Unlock(Shout);
    }

    private void HandleState(GameManager.GameState s)
    {
        if (s == GameManager.GameState.Landed) Unlock(Landing);
    }

    private void Unlock(string name)
    {
        if (unlocked.Contains(name)) return;
        unlocked.Add(name);
        Debug.Log($"[Logros] {name} ({unlocked.Count})");
        if (bonusPerAchievement > 0 && GameManager.Instance) GameManager.Instance.AddScore(bonusPerAchievement);
        OnAchievement?.Invoke(name, unlocked.Count);
    }
}
