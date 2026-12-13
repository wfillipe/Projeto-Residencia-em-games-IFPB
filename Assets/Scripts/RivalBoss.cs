using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health), typeof(Rigidbody2D), typeof(Animator))]
public sealed class RivalBoss : MonoBehaviour
{
    private enum State { Chase, Windup, Attack, Recover, Roll, Dead }

    private static readonly int Moving = Animator.StringToHash("IsMoving");
    private static readonly int Facing = Animator.StringToHash("Facing");
    private static readonly int AttackFacing = Animator.StringToHash("AttackFacing");
    private static readonly int Attack = Animator.StringToHash("Attack");
    private static readonly int Dead = Animator.StringToHash("Dead");
    private static readonly int Roll = Animator.StringToHash("Base Layer.Roll");
    private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");

    [SerializeField, Min(0.1f)] private float moveSpeed = 4.3f;
    [SerializeField, Min(1)] private int damage = 3;
    [SerializeField, Min(0.1f)] private float attackRange = 1.05f;
    [SerializeField, Min(0.1f)] private float windup = 0.32f;
    [SerializeField, Min(0f)] private float recovery = 0.82f;
    [SerializeField] private SpriteRenderer bodySprite;
    [SerializeField] private SpriteRenderer hairSprite;
    [SerializeField] private BoxCollider2D verticalArea;
    [SerializeField] private BoxCollider2D rightArea;
    [SerializeField] private BoxCollider2D leftArea;
    [SerializeField] private AudioSource swingSource;
    [SerializeField] private AudioClip swingSound;
    [Header("Áudio de dano")]
    [SerializeField] private AudioSource damageAudioSource;
    [SerializeField] private AudioClip damageAudio;

    [SerializeField] private HeartPickup goldDrop;
    [SerializeField] private HeartPickup heartDrop;
    [SerializeField, Range(0, 100)] private int heartDropChance = 70;

    private readonly List<Collider2D> hits = new(8);
    private Rigidbody2D body;
    private Health health;
    private Health player;
    private PlayerCombat playerCombat;
    private Animator animator;
    private PickaxeSwingVisual pickaxeVisual;
    private DamageReaction reaction;
    private BoxCollider2D activeArea;
    private State state;
    private Color bodyColor;
    private Vector2 rollDirection;
    private float stateUntil;
    private float dodgeReadyAt;
    private bool hitApplied;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        animator = GetComponent<Animator>();
        pickaxeVisual = GetComponentInChildren<PickaxeSwingVisual>();
        reaction = GetComponent<DamageReaction>();
        if (bodySprite != null)
            bodyColor = bodySprite.color;
        if (damageAudioSource == null)
            damageAudioSource = swingSource != null ? swingSource : GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        if (health != null)
            health.Damaged += OnDamaged;
    }

    private void OnDisable()
    {
        if (health != null)
            health.Damaged -= OnDamaged;
        if (bodySprite != null)
            bodySprite.color = bodyColor;
        if (body != null)
            body.linearVelocity = Vector2.zero;
        if (animator != null)
            animator.speed = 1f;
    }

    private void Update()
    {
        animator.speed = reaction != null && reaction.IsRecoiling ? 0f : 1f;
    }

    private void OnDamaged()
    {
        if (damageAudioSource != null && damageAudio != null)
            damageAudioSource.PlayOneShot(damageAudio);
    }

    private void Start()
    {
        var target = GameObject.FindGameObjectWithTag("Player");
        if (target != null)
        {
            player = target.GetComponent<Health>();
            playerCombat = target.GetComponent<PlayerCombat>();
        }
    }

    private void FixedUpdate()
    {
        if (state == State.Dead)
            return;
        if (!health.IsAlive)
        {
            state = State.Dead;
            bodySprite.color = bodyColor;
            animator.ResetTrigger(Attack);
            animator.SetBool(Moving, false);
            animator.SetBool(Dead, true);
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            if (goldDrop != null)
                Instantiate(goldDrop, transform.position, Quaternion.identity);
            if (heartDrop != null && Random.Range(0, 100) < heartDropChance)
                Instantiate(heartDrop, transform.position + Vector3.right * 0.4f, Quaternion.identity);
            return;
        }
        if (reaction != null && reaction.IsRecoiling)
            return;

        body.linearVelocity = Vector2.zero;
        animator.SetBool(Moving, false);
        if (player == null || !player.IsAlive)
            return;

        switch (state)
        {
            case State.Chase:
                ChasePlayer();
                break;
            case State.Windup:
                if (Time.time >= stateUntil)
                {
                    bodySprite.color = bodyColor;
                    animator.SetTrigger(Attack);
                    state = State.Attack;
                    stateUntil = Time.time + 1.25f;
                }
                break;
            case State.Attack:
                var clip = animator.GetCurrentAnimatorStateInfo(0);
                if (Time.time >= stateUntil || (clip.IsTag("Attack") && clip.normalizedTime >= 1f))
                    BeginRecovery(recovery);
                break;
            case State.Recover:
                if (Time.time >= stateUntil)
                    state = State.Chase;
                break;
            case State.Roll:
                if (Time.time < stateUntil)
                    body.linearVelocity = rollDirection * (moveSpeed * 1.65f);
                else
                {
                    animator.Play(Idle, 0, 0f);
                    BeginRecovery(0.32f);
                }
                break;
        }
    }

    private void ChasePlayer()
    {
        Vector2 delta = (Vector2)player.transform.position - body.position;
        float distance = delta.magnitude;
        if (distance > 9f)
            return;

        Vector2 toward = distance > 0.01f ? delta / distance : Vector2.down;
        if (distance < 1.8f && Time.time >= dodgeReadyAt && playerCombat != null && playerCombat.IsAttacking)
        {
            // Esquiva lateral. O corpo continua sujeito às colisões da arena.
            rollDirection = Vector2.Perpendicular(toward);
            if (Random.value < 0.5f)
                rollDirection = -rollDirection;
            state = State.Roll;
            stateUntil = Time.time + 0.32f;
            dodgeReadyAt = Time.time + 2.8f;
            health.ProtectUntil(stateUntil);
            SetFlip(rollDirection.x < 0f);
            animator.Play(Roll, 0, 0f);
            return;
        }

        if (distance <= attackRange)
        {
            Vector2 direction = Mathf.Abs(toward.x) > Mathf.Abs(toward.y)
                ? Vector2.right * Mathf.Sign(toward.x)
                : Vector2.up * Mathf.Sign(toward.y);
            activeArea = direction.x < 0f ? leftArea : direction.x > 0f ? rightArea : verticalArea;
            AttackArea.Aim(activeArea, direction);
            animator.SetFloat(AttackFacing, direction.x < 0f ? 3f : direction.x > 0f ? 2f : direction.y > 0f ? 1f : 0f);
            SetMovementFacing(direction);
            SetFlip(direction.x > 0f);
            pickaxeVisual?.Aim(direction);
            bodySprite.color = new Color(1f, 0.62f, 0.38f);
            hitApplied = false;
            state = State.Windup;
            stateUntil = Time.time + windup;
            return;
        }

        SetMovementFacing(toward);
        body.linearVelocity = toward * moveSpeed;
        animator.SetBool(Moving, true);
    }

    private void SetMovementFacing(Vector2 direction)
    {
        bool horizontal = Mathf.Abs(direction.y) < Mathf.Abs(direction.x) * 0.45f;
        bool vertical = Mathf.Abs(direction.x) < Mathf.Abs(direction.y) * 0.45f;
        int facing = horizontal ? 2 : vertical ? (direction.y > 0f ? 1 : 0) : (direction.y > 0f ? 3 : 4);
        animator.SetFloat(Facing, facing);
        SetFlip(facing == 3 ? direction.x > 0f : direction.x < 0f);
    }

    private void SetFlip(bool flip)
    {
        if (bodySprite != null)
            bodySprite.flipX = flip;
        if (hairSprite != null)
            hairSprite.flipX = flip;
    }

    private void BeginRecovery(float duration)
    {
        state = State.Recover;
        stateUntil = Time.time + duration;
        animator.ResetTrigger(Attack);
    }

    // Os clipes compartilhados usam os mesmos eventos de impacto e de som.
    public void ApplyPickaxeHit()
    {
        if (state != State.Attack || hitApplied || !health.IsAlive || player == null || !player.IsAlive)
            return;

        hitApplied = true;
        AttackArea.Collect(activeArea, ~0, hits);
        foreach (var hit in hits)
        {
            if (hit != null && hit.attachedRigidbody != null &&
                hit.attachedRigidbody.TryGetComponent<Health>(out var target) && target == player)
            {
                player.TakeDamage(damage, body.position);
                return;
            }
        }
    }

    public void PlayPickaxeSwingSound()
    {
        if (state == State.Attack && swingSource != null && swingSound != null)
            swingSource.PlayOneShot(swingSound);
    }
}
