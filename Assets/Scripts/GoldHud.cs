using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public sealed class GoldHud : MonoBehaviour
{
    private Text label;

    private void Awake() => label = GetComponent<Text>();

    private void OnEnable()
    {
        PlayerUpgrades.Changed += Refresh;
        Refresh();
    }

    private void OnDisable() => PlayerUpgrades.Changed -= Refresh;

    private void Refresh() => label.text = $"Ouro: {PlayerUpgrades.Gold}";
}
