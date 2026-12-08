/// <summary>Contrato para cualquier objeto que reaccione a la mirada del jugador.</summary>
public interface IGazeable
{
    void OnGazeEnter();
    void OnGazeExit();
    /// <summary>Se llama cuando la mirada se mantiene el tiempo necesario (dwell).</summary>
    void OnGazeActivate();
}
