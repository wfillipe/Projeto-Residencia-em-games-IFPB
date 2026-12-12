using UnityEngine;
using UnityEngine.UI;

public sealed class PlayerHearts : MonoBehaviour
{
    [SerializeField] private Health health;
    [SerializeField] private Image[] hearts;
    [SerializeField] private Color filledColor = new(0.94f, 0.24f, 0.30f);
    [SerializeField] private Color emptyColor = new(0.23f, 0.14f, 0.19f);

    [SerializeField] private Image rollIndicator;
    private PlayerController player;

    private void Start()
    {
        if (health != null)
        {
            player = health.GetComponent<PlayerController>();
            Refresh();
        }
        RefreshRollIndicator();
    }

    private void Update()
    {
        if (rollIndicator != null)
            RefreshRollIndicator();
    }

    private void RefreshRollIndicator()
    {
        if (rollIndicator == null)
            return;

        rollIndicator.enabled = player != null && health.IsAlive &&
            PlayerUpgrades.Has(PlayerUpgrades.Upgrade.Roll);
        if (rollIndicator.enabled)
            rollIndicator.color = player.IsRollReady ? Color.white : new Color(0.48f, 0.48f, 0.48f, 0.6f);
    }

    private void OnEnable()
    {
        if (health == null)
            return;
        health.Changed += Refresh;
        if (health.IsAlive)
            Refresh();
    }

    private void OnDisable()
    {
        if (health != null)
            health.Changed -= Refresh;
    }

    private void Refresh()
    {
        int slots = Mathf.Min(health.Max, hearts.Length);
        float remaining = (float)health.Current * slots / health.Max;
        for (int i = 0; i < hearts.Length; i++)
        {
            Image heart = hearts[i];
            if (heart == null)
                continue;
            heart.enabled = i < slots;
            heart.color = Color.Lerp(emptyColor, filledColor, Mathf.Clamp01(remaining - i));
        }
    }
}
