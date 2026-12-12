using UnityEngine;

public sealed class HeartPickup : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float pickupRadius = 0.5f;
    [SerializeField] private AudioClip collectSound;

    [SerializeField] private bool givesGold;

    private Health player;

    private void Start()
    {
        var target = GameObject.FindGameObjectWithTag("Player");
        if (target != null)
            player = target.GetComponent<Health>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f || SceneFade.Busy || player == null)
            return;

        if (((Vector2)(player.transform.position - transform.position)).sqrMagnitude <= pickupRadius * pickupRadius &&
            player.IsAlive && (givesGold || player.TryHeal(1)))
        {
            enabled = false;
            if (givesGold)
                PlayerUpgrades.CollectGold();
            if (collectSound != null)
            {
                var listenerPosition = Camera.main != null ? Camera.main.transform.position : player.transform.position;
                AudioSource.PlayClipAtPoint(collectSound, listenerPosition, 0.45f);
            }
            Destroy(gameObject);
        }
    }
}
