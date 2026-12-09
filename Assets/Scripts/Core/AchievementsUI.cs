using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra los logros (como UIRecompensa de la Práctica 4): se suscribe a Achievements.OnAchievement
/// y solo actualiza los textos cuando llega el aviso, en lugar de consultarlo cada frame.
/// Los textos están en Canvas World Space (en RV no sirve Screen Space, Práctica 5).
/// </summary>
public class AchievementsUI : MonoBehaviour
{
    [SerializeField] private Achievements achievements;
    [SerializeField] private Text toast;      // aviso temporal pegado a la cámara
    [SerializeField] private Text endList;    // lista en el panel final
    [SerializeField] private AudioSource sound;
    [SerializeField] private float toastSeconds = 2.5f;

    private void Start()
    {
        achievements.OnAchievement += Show;
        toast.text = "";
        endList.text = "Logros: ninguno";
    }

    private void OnDestroy()
    {
        if (achievements) achievements.OnAchievement -= Show;
    }

    private void Show(string name, int count)
    {
        endList.text = "Logros:\n" + string.Join("\n", achievements.Unlocked);
        if (sound && sound.clip) sound.Play();
        StopAllCoroutines(); // si llega otro mientras se ve el anterior, se reinicia el aviso
        StartCoroutine(Toast("¡LOGRO! " + name));
    }

    private IEnumerator Toast(string message)
    {
        toast.text = message;
        yield return new WaitForSeconds(toastSeconds);
        toast.text = "";
    }
}
