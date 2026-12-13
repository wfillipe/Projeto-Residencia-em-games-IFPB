using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class PickaxeUpgradePillar : MonoBehaviour
{
    [SerializeField] private Health player;
    [SerializeField] private Transform pillar;
    [SerializeField] private Camera worldCamera;
    [SerializeField, Min(0.1f)] private float interactionRange = 2f;
    [SerializeField] private GameObject prompt;
    [SerializeField] private Text buttonLabel;
    [SerializeField] private Text message;
    [Header("Áudios da melhoria")]
    [SerializeField] private AudioSource upgradeAudioSource;
    [SerializeField] private AudioClip pickaxeUpgradeAudio;
    [SerializeField] private AudioClip celebrationAudio;

    private static int consumedClickFrame = -1;

    internal static bool ConsumedClickThisFrame => consumedClickFrame == Time.frameCount;

    private bool CanInteract => player != null && pillar != null && player.IsAlive && Time.timeScale > 0f && !SceneFade.Busy &&
        ((Vector2)(player.transform.position - pillar.position)).sqrMagnitude <= interactionRange * interactionRange;

    private void Update()
    {
        bool near = CanInteract;
        if (prompt != null && prompt.activeSelf != near)
        {
            prompt.SetActive(near);
            if (message != null)
                message.text = "";
        }
        if (!near)
            return;

        int level = OreInventory.PickaxeLevel;
        int required = GameManager.Settings?.OresForUpgrade(level) ?? 3;
        int collected = Mathf.Min(required, OreInventory.CountForTier(level));
        if (buttonLabel != null)
            buttonLabel.text = level < 3 ? $"Melhorar picareta para nível {level + 1} ({collected}/{required}) [E / Y]" : "Picareta no nível máximo";

        bool clicked = ClickedPillar();
        if (clicked)
            consumedClickFrame = Time.frameCount;

        if (Keyboard.current?.eKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonNorth.wasPressedThisFrame == true ||
            clicked)
            Interact();
    }

    private bool ClickedPillar()
    {
        var mouse = Mouse.current;
        if (worldCamera == null || mouse == null || !mouse.leftButton.wasPressedThisFrame ||
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return false;

        Vector2 point = worldCamera.ScreenToWorldPoint(mouse.position.ReadValue());
        foreach (Collider2D collider in Physics2D.OverlapPointAll(point))
        {
            if (collider.transform.IsChildOf(pillar))
                return true;
        }
        return false;
    }

    public void Interact()
    {
        if (!CanInteract)
            return;

        int level = OreInventory.PickaxeLevel;
        if (level == 3)
        {
            message.text = "A picareta já está no nível máximo.";
            return;
        }

        int required = GameManager.Settings?.OresForUpgrade(level) ?? 3;
        int missing = required - OreInventory.CountForTier(level);
        if (missing > 0)
        {
            string ore = missing == 1 ? "minério" : "minérios";
            message.text = $"Pegue todos os minérios necessários. Faltam {missing} {ore}.";
            return;
        }

        OreInventory.Upgrade();
        GameMenus.Announce(OreInventory.PickaxeLevel == 3
            ? "Arena liberada. Siga pela saída da forja."
            : "Picareta amarela liberada. Siga para a próxima caverna.");
        PlayUpgradeSounds();
        message.text = $"Picareta nível {OreInventory.PickaxeLevel} liberada!";
    }

    private void PlayUpgradeSounds()
    {
        if (upgradeAudioSource == null)
        {
            Debug.LogError("AudioSource da melhoria da picareta não foi atribuído!");
            return;
        }

        if (pickaxeUpgradeAudio == null || celebrationAudio == null)
        {
            Debug.LogError("Os áudios da melhoria da picareta não foram atribuídos!");
            return;
        }

        upgradeAudioSource.PlayOneShot(pickaxeUpgradeAudio);
        upgradeAudioSource.PlayOneShot(celebrationAudio);
    }
}
