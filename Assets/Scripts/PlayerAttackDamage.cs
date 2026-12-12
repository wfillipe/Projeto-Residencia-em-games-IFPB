
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerCombat), typeof(Rigidbody2D))]
public sealed class PlayerAttackDamage : MonoBehaviour
{
    [SerializeField, Min(1)] private int damage = 1;
    [SerializeField] private BoxCollider2D attackArea;
    [SerializeField] private BoxCollider2D rightAttackArea;
    [SerializeField] private BoxCollider2D leftAttackArea;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Faíscas da picareta")]
    [SerializeField] private Sprite oreImpact;
    [SerializeField] private Sprite enemyImpact;

    // Reutiliza os resultados e impede dano duplicado em alvos com vários colisores.
    private readonly List<Collider2D> hitColliders = new(8);
    private readonly HashSet<IPickaxeDamageable> hitTargets = new();

    private PlayerCombat combat;
    private Rigidbody2D body;
    private Health health;
    private bool hitApplied;
    private int comboHits;
    private float comboExpires;
    private BoxCollider2D activeAttackArea;

    internal bool HasArea => attackArea != null;

    private void Awake()
    {
        combat = GetComponent<PlayerCombat>();
        body = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        if (health != null)
            health.Damaged += ResetCombo;
    }

    private void OnDisable()
    {
        if (health != null)
            health.Damaged -= ResetCombo;
        ResetCombo();
    }

    private void ResetCombo() => comboHits = 0;

    internal void PrepareAttack(Vector2 direction)
    {
        hitApplied = false;
        // Guarda a caixa do golpe até o evento de impacto da animação.
        activeAttackArea = attackArea;
        if (direction.x > 0f && rightAttackArea != null)
            activeAttackArea = rightAttackArea;
        else if (direction.x < 0f && leftAttackArea != null)
            activeAttackArea = leftAttackArea;

        AttackArea.Aim(activeAttackArea, direction);
    }

    // Chamado por um evento no quadro de impacto de cada clipe.
    public void ApplyPickaxeHit()
    {
        if (!isActiveAndEnabled || activeAttackArea == null || !combat.IsAttacking || hitApplied || (health != null && !health.IsAlive))
            return;

        hitApplied = true;
        hitTargets.Clear();

        bool hitSomething = false;
        bool damagedEnemy = false;
        bool hitOre = false;
        bool oreBroken = false;

        AttackArea.Collect(activeAttackArea, hitLayers, hitColliders);

        foreach (Collider2D hit in hitColliders)
        {
            if (hit == null || hit.attachedRigidbody == body)
                continue;

            var target = hit.GetComponentInParent<IPickaxeDamageable>();

            if (target == null || !hitTargets.Add(target))
                continue;

            if (target is CrystalDeposit deposit)
            {
                if (!deposit.isActiveAndEnabled)
                    continue;

                if (!deposit.CanReceivePickaxeHit)
                {
                    if (deposit.Tier != OreInventory.PickaxeLevel)
                    {
                        hitSomething = true;
                        GameMenus.ShowMiningHint(deposit.Tier);
                    }
                    continue;
                }

                hitSomething = true;
                hitOre = true;

                if (deposit.WillBreakOnNextHit)
                    oreBroken = true;

                ShowImpact(oreImpact, hit);
                target.TakePickaxeDamage(damage);
            }
            else if (target is Health targetHealth)
            {
                hitSomething = true;
                int previousHealth = targetHealth.Current;
                targetHealth.TakeDamage(damage + (PlayerUpgrades.Has(PlayerUpgrades.Upgrade.Damage) ? 1 : 0), body.position);
                if (targetHealth.Current < previousHealth)
                {
                    damagedEnemy = true;
                    ShowImpact(enemyImpact, hit);
                }
            }
            else
            {
                hitSomething = true;
                target.TakePickaxeDamage(damage);
            }
        }

        if (damagedEnemy)
            RegisterComboHit();
        else
            ResetCombo();

        if (hitOre)
        {
            combat.PlayOreHitSound();

            if (oreBroken)
                combat.PlayOreBreakSound();
        }
        else if (!hitSomething)
        {
            combat.PlayGroundHitSound();
        }
    }

    private void RegisterComboHit()
    {
        if (!PlayerUpgrades.Has(PlayerUpgrades.Upgrade.HealingCombo))
            return;

        if (Time.time > comboExpires)
            ResetCombo();

        comboExpires = Time.time + 3f;
        comboHits++;
        if (comboHits < 3)
            return;

        ResetCombo();
        if (health != null && health.TryHeal(1))
            GameMenus.Announce("Fôlego: +1 de vida");
    }

    internal void ApplyRollPulse()
    {
        const float radius = 1.1f;
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(hitLayers);
        Physics2D.OverlapCircle(body.position, radius, filter, hitColliders);
        hitTargets.Clear();
        SpawnImpact(oreImpact, transform.position, 2.15f);

        foreach (Collider2D hit in hitColliders)
        {
            var target = hit != null ? hit.GetComponentInParent<Health>() : null;
            if (target != null && target != health && hitTargets.Add(target))
                target.TakeDamage(1, body.position);
        }
    }

    private void ShowImpact(Sprite sprite, Collider2D target)
    {
        Vector2 attackCenter = activeAttackArea.transform.TransformPoint(activeAttackArea.offset);
        Vector2 point = target.ClosestPoint(attackCenter);
        SpawnImpact(sprite, new Vector3(point.x, point.y, target.transform.position.z));
    }

    private void SpawnImpact(Sprite sprite, Vector3 position, float scale = 1f)
    {
        if (sprite == null)
            return;

        var spark = new GameObject("Efeito de impacto");
        spark.transform.position = position;

        var visual = spark.AddComponent<SpriteRenderer>();
        visual.sprite = sprite;
        visual.sortingLayerName = "Y-Sort";
        visual.sortingOrder = 110;
        const float duration = 0.16f;
        Destroy(spark, duration);
        StartCoroutine(FadeImpact(visual, duration, scale));
    }

    private static IEnumerator FadeImpact(SpriteRenderer visual, float duration, float scale)
    {
        for (float elapsed = 0f; visual != null && elapsed < duration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / duration;
            visual.transform.localScale = Vector3.one * (scale * Mathf.Lerp(0.6f, 1.15f, progress));
            visual.color = new Color(1f, 1f, 1f, 1f - progress);
            yield return null;
        }
    }

    private void OnDrawGizmosSelected()
    {
        AttackArea.Draw(attackArea);
        AttackArea.Draw(rightAttackArea);
        AttackArea.Draw(leftAttackArea);
    }
}
