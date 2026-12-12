using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class PickaxeAppearance : MonoBehaviour
{
    [SerializeField] private Sprite goldSprite;
    [SerializeField] private Sprite cyanSprite;

    private SpriteRenderer visual;
    private Sprite defaultSprite;

    private void Awake()
    {
        visual = GetComponent<SpriteRenderer>();
        defaultSprite = visual.sprite;
    }

    private void OnEnable()
    {
        OreInventory.Changed += Refresh;
        Refresh(OreInventory.Count);
    }

    private void OnDisable() => OreInventory.Changed -= Refresh;

    private void Refresh(int _)
    {
        visual.sprite = OreInventory.PickaxeLevel switch
        {
            2 when goldSprite != null => goldSprite,
            3 when cyanSprite != null => cyanSprite,
            _ => defaultSprite
        };
    }
}
