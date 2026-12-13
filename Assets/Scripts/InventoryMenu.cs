using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class InventoryMenu : MonoBehaviour
{
    private static readonly Color ActiveRowBackground = new(0.16f, 0.21f, 0.26f, 0.96f);
    private static readonly Color LockedRowBackground = new(0.09f, 0.12f, 0.15f, 0.82f);
    private static readonly Color ActiveTitleColor = new(0.96f, 0.84f, 0.56f, 1f);
    private static readonly Color LockedTitleColor = new(0.54f, 0.59f, 0.65f, 1f);
    private static readonly Color ActiveBadgeColor = new(0.45f, 0.86f, 0.56f, 1f);
    private static readonly Color LockedBadgeColor = new(0.48f, 0.52f, 0.58f, 1f);

    [Header("Painel e controles")]
    [SerializeField] private GameObject panel;
    [SerializeField] private UnityEngine.UI.Button closeButton;
    [SerializeField] private Health playerHealth;

    [Header("Picareta e atributos")]
    [SerializeField] private UnityEngine.UI.Image pickaxeIcon;
    [SerializeField] private Sprite pickaxeLevel1Sprite;
    [SerializeField] private Sprite pickaxeLevel2Sprite;
    [SerializeField] private Sprite pickaxeLevel3Sprite;
    [SerializeField] private UnityEngine.UI.Text pickaxeTitle;
    [SerializeField] private UnityEngine.UI.Text pickaxeProgress;
    [SerializeField] private UnityEngine.UI.Text statsLabel;

    [Header("Recursos")]
    [SerializeField] private UnityEngine.UI.Text goldAmount;
    [SerializeField] private UnityEngine.UI.Text[] crystalCounts;
    [SerializeField] private UnityEngine.UI.Text totalOresLabel;

    [Header("Melhorias (ordem de PlayerUpgrades.Upgrade)")]
    [SerializeField] private UnityEngine.UI.Image[] upgradeBackgrounds;
    [SerializeField] private UnityEngine.UI.Text[] upgradeTitles;
    [SerializeField] private UnityEngine.UI.Text[] upgradeStatuses;

    private static InventoryMenu current;

    public bool IsOpen => panel != null && panel.activeSelf;
    public static bool AnyOpen => current != null && current.IsOpen;

    private void Awake()
    {
        current = this;
        if (panel != null)
            panel.SetActive(false);
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);
    }

    private void Start()
    {
        if (playerHealth == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                playerHealth = player.GetComponent<Health>();
        }
    }

    private void OnEnable()
    {
        OreInventory.Changed += OnOreChanged;
        PlayerUpgrades.Changed += OnUpgradesChanged;
    }

    private void OnDisable()
    {
        OreInventory.Changed -= OnOreChanged;
        PlayerUpgrades.Changed -= OnUpgradesChanged;
        if (current == this)
            current = null;
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(Close);
    }

    private void Update()
    {
        if (panel == null || SceneFade.Busy)
            return;

        if (!TogglePressed())
            return;

        if (IsOpen)
        {
            Close();
            return;
        }

        if (Time.timeScale <= 0f || (playerHealth != null && !playerHealth.IsAlive))
            return;

        Open();
    }

    public void Open()
    {
        if (panel == null || IsOpen)
            return;

        Time.timeScale = 0f;
        panel.SetActive(true);
        Refresh();
        if (EventSystem.current != null && closeButton != null)
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }

    public void Close()
    {
        if (panel == null || !IsOpen)
            return;

        panel.SetActive(false);
        Time.timeScale = 1f;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void OnOreChanged(int _)
    {
        if (IsOpen)
            Refresh();
    }

    private void OnUpgradesChanged()
    {
        if (IsOpen)
            Refresh();
    }

    public void Refresh()
    {
        int level = OreInventory.PickaxeLevel;
        if (pickaxeIcon != null)
        {
            pickaxeIcon.sprite = level switch
            {
                2 when pickaxeLevel2Sprite != null => pickaxeLevel2Sprite,
                3 when pickaxeLevel3Sprite != null => pickaxeLevel3Sprite,
                _ => pickaxeLevel1Sprite
            };
        }

        if (pickaxeTitle != null)
        {
            string tierName = level == 1 ? "Picareta Inicial" : level == 2 ? "Picareta Amarela" : "Picareta Ciano";
            pickaxeTitle.text = $"{tierName}  ·  Nv. {level}";
        }

        if (pickaxeProgress != null)
        {
            if (level >= 3)
            {
                pickaxeProgress.text = "Nível máximo alcançado";
            }
            else
            {
                int required = GameManager.Settings?.OresForUpgrade(level) ?? 3;
                int collected = Mathf.Min(required, OreInventory.CountForTier(level));
                pickaxeProgress.text = $"Próx. melhoria: {collected}/{required} cristais Nv. {level}";
            }
        }

        if (statsLabel != null)
        {
            int damage = 1 + (PlayerUpgrades.Has(PlayerUpgrades.Upgrade.Damage) ? 1 : 0);
            string speedBonus = PlayerUpgrades.Has(PlayerUpgrades.Upgrade.Speed) ? "120%" : "100%";
            string hpText = playerHealth != null ? $"{playerHealth.Current}/{playerHealth.Max}" : "-";
            statsLabel.text = $"Vida: {hpText}   ·   Dano: {damage}   ·   Velocidade: {speedBonus}";
        }

        if (goldAmount != null)
            goldAmount.text = $"{PlayerUpgrades.Gold}";

        if (crystalCounts != null)
        {
            for (int i = 0; i < crystalCounts.Length && i < 3; i++)
            {
                if (crystalCounts[i] != null)
                    crystalCounts[i].text = $"x{OreInventory.CountForTier(i + 1)}";
            }
        }

        if (totalOresLabel != null)
            totalOresLabel.text = $"Total minerado: {OreInventory.Count}";

        RefreshUpgradeSlot(PlayerUpgrades.Upgrade.Roll);
        RefreshUpgradeSlot(PlayerUpgrades.Upgrade.Damage);
        RefreshUpgradeSlot(PlayerUpgrades.Upgrade.Speed);
        RefreshUpgradeSlot(PlayerUpgrades.Upgrade.RollPulse);
        RefreshUpgradeSlot(PlayerUpgrades.Upgrade.HealingCombo);
    }

    private void RefreshUpgradeSlot(PlayerUpgrades.Upgrade upgrade)
    {
        int index = (int)upgrade;
        bool unlocked = PlayerUpgrades.Has(upgrade);

        if (upgradeBackgrounds != null && index < upgradeBackgrounds.Length && upgradeBackgrounds[index] != null)
            upgradeBackgrounds[index].color = unlocked ? ActiveRowBackground : LockedRowBackground;

        if (upgradeTitles != null && index < upgradeTitles.Length && upgradeTitles[index] != null)
            upgradeTitles[index].color = unlocked ? ActiveTitleColor : LockedTitleColor;

        if (upgradeStatuses != null && index < upgradeStatuses.Length && upgradeStatuses[index] != null)
        {
            upgradeStatuses[index].text = unlocked ? "ATIVA" : "Bloqueada";
            upgradeStatuses[index].color = unlocked ? ActiveBadgeColor : LockedBadgeColor;
        }
    }

    private static bool TogglePressed()
    {
        return Keyboard.current?.iKey.wasPressedThisFrame == true ||
               Keyboard.current?.tabKey.wasPressedThisFrame == true ||
               Gamepad.current?.selectButton.wasPressedThisFrame == true;
    }
}
