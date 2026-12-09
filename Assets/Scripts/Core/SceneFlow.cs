using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Refleja el estado del GameManager en la escena: menú inicial, locomoción solo en la viga,
/// marcador, panel final y opción de Modo confort (persistente con PlayerPrefs).
/// </summary>
public class SceneFlow : MonoBehaviour
{
    [SerializeField] private GameObject menuRoot;
    [SerializeField] private GameObject endPanel;
    [SerializeField] private Text endScoreText;
    [SerializeField] private Text hudScoreText;
    [SerializeField] private Text comfortLabel;
    [SerializeField] private Text locomotionLabel;
    [SerializeField] private StepDetector stepDetector;
    [SerializeField] private ComfortVignette comfortVignette;
    [SerializeField] private ScreenFader screenFader;
    [SerializeField] private Transform playerRig;
    [SerializeField] private Transform head;
    [SerializeField] private float endPanelDistance = 2.5f;

    private const string ComfortKey = "AlFilo.ComfortMode";
    private const string GazeWalkKey = "AlFilo.GazeWalk";

    private void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        var gm = GameManager.Instance;
        gm.OnStateChanged += HandleState;
        gm.OnScoreChanged += HandleScore;

        comfortVignette.SetComfortMode(PlayerPrefs.GetInt(ComfortKey, 1) == 1);
        RefreshComfortLabel();
        stepDetector.GazeWalk = PlayerPrefs.GetInt(GazeWalkKey, 0) == 1;
        RefreshLocomotionLabel();
        HandleScore(gm.Score);
        HandleState(gm.State);
        StartCoroutine(screenFader.Fade(1f, 0f)); // fundido de entrada
    }

    private void OnDestroy()
    {
        if (!GameManager.Instance) return;
        GameManager.Instance.OnStateChanged -= HandleState;
        GameManager.Instance.OnScoreChanged -= HandleScore;
    }

    private void HandleState(GameManager.GameState s)
    {
        menuRoot.SetActive(s == GameManager.GameState.Menu);
        stepDetector.Enabled = s == GameManager.GameState.Beam || s == GameManager.GameState.ReadyToJump;
        hudScoreText.gameObject.SetActive(s != GameManager.GameState.Menu && s != GameManager.GameState.Landed);

        if (s == GameManager.GameState.Landed) ShowEndPanel();
        else endPanel.SetActive(false);
    }

    private void HandleScore(int score)
    {
        hudScoreText.text = $"Puntos: {score}";
        endScoreText.text = $"¡ATERRIZAJE PERFECTO!\nPuntos: {score}";
    }

    private void ShowEndPanel()
    {
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (forward.sqrMagnitude < 1e-4f) forward = playerRig.forward;
        forward.Normalize();
        endPanel.transform.SetPositionAndRotation(
            playerRig.position + Vector3.up * 1.6f + forward * endPanelDistance,
            Quaternion.LookRotation(forward));
        endPanel.SetActive(true);
    }

    // --- Métodos para los GazeButton (UnityEvent) ---

    public void ToggleComfort()
    {
        bool value = !comfortVignette.comfortModeEnabled;
        comfortVignette.SetComfortMode(value);
        PlayerPrefs.SetInt(ComfortKey, value ? 1 : 0);
        RefreshComfortLabel();
    }

    /// <summary>Cambia entre andar en el sitio (acelerómetro) y andar con la vista (Práctica 5).</summary>
    public void ToggleLocomotion()
    {
        stepDetector.GazeWalk = !stepDetector.GazeWalk;
        PlayerPrefs.SetInt(GazeWalkKey, stepDetector.GazeWalk ? 1 : 0);
        RefreshLocomotionLabel();
    }

    public void RestartWithFade() => StartCoroutine(FadeAndRestart());

    private IEnumerator FadeAndRestart()
    {
        yield return screenFader.Fade(0f, 1f);
        GameManager.Instance.Restart();
    }

    private void RefreshComfortLabel() =>
        comfortLabel.text = comfortVignette.comfortModeEnabled ? "MODO CONFORT: SÍ" : "MODO CONFORT: NO";

    private void RefreshLocomotionLabel()
    {
        if (locomotionLabel) // escenas generadas antes de añadir el botón no lo tienen
            locomotionLabel.text = stepDetector.GazeWalk ? "ANDAR: MIRANDO AL SUELO" : "ANDAR: PASOS REALES";
    }
}
