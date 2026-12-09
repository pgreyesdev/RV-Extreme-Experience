using System;
using UnityEngine;

/// <summary>
/// Objeto recogible por mirada o al atravesarlo (banderas de la viga).
/// Hay dos formas de recogerlo, como los dos interactores de la Práctica 5.2:
/// a distancia con el rayo de la mirada (IGazeable) o por contacto (trigger con el jugador).
/// Al recogerlo lanza el evento ESTÁTICO OnCollected (Prácticas 4 y 5): los observadores
/// se suscriben una vez a la clase en lugar de a cada bandera.
/// </summary>
public class Collectible : MonoBehaviour, IGazeable
{
    public static event Action<Collectible> OnCollected;

    [SerializeField] private int points = 10;
    [SerializeField] private AudioClip pickupClip;
    [SerializeField] private bool collectOnTouch = true;

    private bool collected;

    public int Points => points;

    public void OnGazeEnter() { transform.localScale *= 1.15f; }
    public void OnGazeExit()  { transform.localScale /= 1.15f; }
    public void OnGazeActivate() => Collect();

    private void OnTriggerEnter(Collider other)
    {
        if (collectOnTouch && other.CompareTag("Player")) Collect();
    }

    private void Collect()
    {
        if (collected) return; // mirada y contacto en el mismo frame
        collected = true;
        GameManager.Instance.AddScore(points);
        if (pickupClip) AudioSource.PlayClipAtPoint(pickupClip, transform.position);
        OnCollected?.Invoke(this);
        Destroy(gameObject);
    }
}
