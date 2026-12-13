using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public sealed class CrystalDeposit : MonoBehaviour, IPickaxeDamageable
{
    [SerializeField, Range(1, 3), Tooltip("Nível exato da picareta para minerar este cristal.")]
    private int tier = 1;
    [SerializeField, HideInInspector] private string depositId;
    [SerializeField, Min(1)] private int hitsToMine = 2;
    [SerializeField, Min(1)] private int oreYield = 1;
    [SerializeField, Min(0.01f)] private float flashDuration = 0.12f;
    [SerializeField] private Material flashMaterial;

    [Header("Indicador de mineração")]
    [SerializeField] private Transform indicator;
    [SerializeField] private Sprite mineableIndicatorSprite;
    [SerializeField, Min(0f)] private float indicatorWorldOffsetY = 0.32f;
    [SerializeField, Min(0.1f)] private float indicatorWorldScale = 5.33f;
    [SerializeField, Min(0f)] private float indicatorBobAmplitude = 0.06f;
    [SerializeField, Min(0f)] private float indicatorBobSpeed = 4.2f;

    public int Tier => tier;

    private SpriteRenderer visual;
    private BoxCollider2D footprint;
    private Material originalMaterial;
    private Coroutine flash;
    private int hitsRemaining;
    private string runtimeDepositId;
    private Transform indicatorTransform;
    private SpriteRenderer indicatorRenderer;
    private Vector3 indicatorBaseLocalPos;
    private float indicatorPhase;

    private void Awake()
    {
        visual = GetComponent<SpriteRenderer>();
        footprint = GetComponent<BoxCollider2D>();
        originalMaterial = visual.sharedMaterial;
        hitsRemaining = Mathf.Max(1, hitsToMine);
        gameObject.tag = $"OreTier{tier}";
        runtimeDepositId = BuildDepositId();
        if (OreInventory.WasMined(runtimeDepositId))
        {
            gameObject.SetActive(false);
            return;
        }

        CreateIndicator();
    }

    private void OnEnable()
    {
        OreInventory.Changed += OnInventoryChanged;
        RefreshIndicator();
    }

    private void Update()
    {
        if (indicatorTransform == null || !indicatorTransform.gameObject.activeSelf || indicatorBobAmplitude <= 0f)
            return;

        float scaleY = Mathf.Abs(transform.lossyScale.y);
        float invY = scaleY > 0.001f ? 1f / scaleY : 1f;
        float bob = Mathf.Sin((Time.time + indicatorPhase) * indicatorBobSpeed) * indicatorBobAmplitude * invY;
        indicatorTransform.localPosition = indicatorBaseLocalPos + new Vector3(0f, bob, 0f);
    }

    private void CreateIndicator()
    {
        indicatorPhase = (transform.position.x * 0.7f + transform.position.y * 1.1f);

        if (indicator != null)
        {
            indicatorTransform = indicator;
            indicatorBaseLocalPos = indicatorTransform.localPosition;
            indicatorRenderer = indicatorTransform.GetComponent<SpriteRenderer>();
            return;
        }

        if (mineableIndicatorSprite == null || indicatorTransform != null)
            return;

        var marker = new GameObject("Indicador Mineravel");
        indicatorTransform = marker.transform;
        indicatorTransform.SetParent(transform, false);

        Vector3 parentScale = transform.lossyScale;
        float invX = Mathf.Abs(parentScale.x) > 0.001f ? 1f / Mathf.Abs(parentScale.x) : 1f;
        float invY = Mathf.Abs(parentScale.y) > 0.001f ? 1f / Mathf.Abs(parentScale.y) : 1f;
        indicatorTransform.localScale = new Vector3(indicatorWorldScale * invX, indicatorWorldScale * invY, 1f);

        float spriteTopLocalY = visual != null && visual.sprite != null ? visual.sprite.bounds.max.y : 0.2f;
        indicatorBaseLocalPos = new Vector3(0f, spriteTopLocalY + indicatorWorldOffsetY * invY, 0f);
        indicatorTransform.localPosition = indicatorBaseLocalPos;

        indicatorRenderer = marker.AddComponent<SpriteRenderer>();
        indicatorRenderer.sprite = mineableIndicatorSprite;
        if (originalMaterial != null)
            indicatorRenderer.sharedMaterial = originalMaterial;
        indicatorRenderer.sortingLayerName = "Y-Sort";
        indicatorRenderer.sortingOrder = 16;
    }

    private void OnInventoryChanged(int _) => RefreshIndicator();

    private void RefreshIndicator()
    {
        if (indicatorTransform != null)
            indicatorTransform.gameObject.SetActive(CanReceivePickaxeHit);
    }

    private string BuildDepositId()
    {
        // Cada cópia recebe sua própria identidade ao recarregar o mapa.
        string hierarchyPath = "";
        for (Transform node = transform; node != null; node = node.parent)
            hierarchyPath = $"/{node.GetSiblingIndex()}{hierarchyPath}";

        return $"{gameObject.scene.path}:{hierarchyPath}:{depositId}";
    }

    public void TakePickaxeDamage(int damage)
    {
        if (!isActiveAndEnabled || hitsRemaining <= 0 || damage <= 0 || OreInventory.PickaxeLevel != tier)
            return;

        // Mineração conta golpes da picareta. Cada golpe vale um acerto.
        hitsRemaining--;
        bool mined = hitsRemaining == 0;
        if (mined)
        {
            footprint.enabled = false;
            RefreshIndicator();
            OreInventory.Collect(runtimeDepositId, tier, oreYield);
        }

        if (flash != null)
            StopCoroutine(flash);
        flash = StartCoroutine(Flash(mined));
    }

    private IEnumerator Flash(bool mined)
    {
        if (flashMaterial != null)
            visual.sharedMaterial = flashMaterial;

        yield return new WaitForSeconds(flashDuration);

        visual.sharedMaterial = originalMaterial;
        flash = null;
        if (mined)
            gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        OreInventory.Changed -= OnInventoryChanged;
        if (flash == null)
            return;

        StopCoroutine(flash);
        flash = null;
        visual.sharedMaterial = originalMaterial;
    }

    internal bool CanReceivePickaxeHit =>
        isActiveAndEnabled &&
        hitsRemaining > 0 &&
        OreInventory.PickaxeLevel == tier;

    internal bool WillBreakOnNextHit => hitsRemaining <= 1;
}
