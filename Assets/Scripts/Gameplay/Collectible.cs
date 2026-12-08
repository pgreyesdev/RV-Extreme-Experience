using UnityEngine;

/// <summary>Objeto recogible por mirada (p. ej. banderas en la viga o anillos durante el planeo).</summary>
public class Collectible : MonoBehaviour, IGazeable
{
    [SerializeField] private int points = 10;
    [SerializeField] private AudioClip pickupClip;
    [SerializeField] private bool collectOnTouch = true; // los anillos se atraviesan

    public void OnGazeEnter() { transform.localScale *= 1.15f; }
    public void OnGazeExit()  { transform.localScale /= 1.15f; }
    public void OnGazeActivate() => Collect();

    private void OnTriggerEnter(Collider other)
    {
        if (collectOnTouch && other.CompareTag("Player")) Collect();
    }

    private void Collect()
    {
        GameManager.Instance.AddScore(points);
        if (pickupClip) AudioSource.PlayClipAtPoint(pickupClip, transform.position);
        Destroy(gameObject);
    }
}
