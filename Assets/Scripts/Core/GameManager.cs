using System;
using UnityEngine;

/// <summary>
/// Máquina de estados del juego "Al Filo".
/// Fases: Ascensor -> Viga -> Salto -> Planeo -> Aterrizaje (o Caída).
/// El resto de componentes se suscriben a OnStateChanged en lugar de consultarse entre sí.
/// Se ejecuta antes que el resto de scripts para que Instance exista cuando los demás
/// se suscriben a OnStateChanged en su OnEnable.
/// </summary>
[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public enum GameState { Menu, Elevator, Beam, ReadyToJump, Gliding, Landed, Fallen }

    public static GameManager Instance { get; private set; }

    public event Action<GameState> OnStateChanged;
    public event Action<int> OnScoreChanged;

    [SerializeField] private GameState initialState = GameState.Menu;

    public GameState State { get; private set; }
    public int Score { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start() => SetState(initialState);

    public void SetState(GameState newState)
    {
        if (State == newState) return;
        State = newState;
        Debug.Log($"[GameManager] Estado -> {newState}");
        OnStateChanged?.Invoke(newState);
    }

    public void AddScore(int amount)
    {
        Score += amount;
        OnScoreChanged?.Invoke(Score);
    }

    // Métodos públicos para enlazar desde UnityEvents (botones por mirada, triggers...).
    public void StartGame()      => SetState(GameState.Elevator);
    public void ReachBeam()      => SetState(GameState.Beam);
    public void ReachBeamEnd()   => SetState(GameState.ReadyToJump);
    public void Jump()           { if (State == GameState.ReadyToJump) SetState(GameState.Gliding); }
    public void Land(int bonus)  { AddScore(bonus); SetState(GameState.Landed); }
    public void Fall()           => SetState(GameState.Fallen);

    public void Restart()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }
}
