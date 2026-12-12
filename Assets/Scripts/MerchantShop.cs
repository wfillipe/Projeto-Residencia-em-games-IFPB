using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class MerchantShop : MonoBehaviour
{
    [SerializeField] private Health player;
    [SerializeField] private GameObject panel;
    [SerializeField] private Text prompt;
    [SerializeField] private Text balance;
    [SerializeField] private Text[] offers;
    [SerializeField, Min(1)] private int rollPrice = 4;
    [SerializeField, Min(1)] private int damagePrice = 5;
    [SerializeField, Min(1)] private int speedPrice = 3;

    public bool IsOpen => panel.activeSelf;

    private void Update()
    {
        bool near = player.IsAlive && !SceneFade.Busy && Time.timeScale > 0f &&
            ((Vector2)(player.transform.position - transform.position)).sqrMagnitude <= 2.25f;
        prompt.gameObject.SetActive(near);
        if (near && (Keyboard.current?.eKey.wasPressedThisFrame == true ||
                     Gamepad.current?.buttonNorth.wasPressedThisFrame == true))
            Open();
    }

    private void Open()
    {
        Time.timeScale = 0f;
        prompt.gameObject.SetActive(false);
        panel.SetActive(true);
        Refresh();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(offers[0].transform.parent.gameObject);
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        panel.SetActive(false);
        Time.timeScale = 1f;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void BuyRoll() => Buy(PlayerUpgrades.Upgrade.Roll, rollPrice);
    public void BuyDamage() => Buy(PlayerUpgrades.Upgrade.Damage, damagePrice);
    public void BuySpeed() => Buy(PlayerUpgrades.Upgrade.Speed, speedPrice);

    private void Buy(PlayerUpgrades.Upgrade upgrade, int price)
    {
        if (!IsOpen)
            return;

        Refresh();
        if (!PlayerUpgrades.Buy(upgrade, price))
        {
            balance.text = PlayerUpgrades.Has(upgrade) ? "Melhoria já comprada." :
                $"Faltam {price - PlayerUpgrades.Gold} moedas.";
            return;
        }

        Refresh();
    }

    private void Refresh()
    {
        balance.text = $"Ouro: {PlayerUpgrades.Gold}";
        SetOffer(PlayerUpgrades.Upgrade.Roll, "Rolamento · Shift / B", rollPrice);
        SetOffer(PlayerUpgrades.Upgrade.Damage, "+1 de dano", damagePrice);
        SetOffer(PlayerUpgrades.Upgrade.Speed, "+20% de velocidade", speedPrice);
    }

    private void SetOffer(PlayerUpgrades.Upgrade upgrade, string title, int price)
    {
        offers[(int)upgrade].text = PlayerUpgrades.Has(upgrade)
            ? $"{title} · Comprado" : $"{title} · {price} ouro";
    }
}
