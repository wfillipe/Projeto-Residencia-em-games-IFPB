using UnityEngine;
using UnityEngine.InputSystem;

public interface IPickaxeDamageable
{
    void TakePickaxeDamage(int damage);
}

[DefaultExecutionOrder(10)]
[RequireComponent(typeof(PlayerController), typeof(Animator), typeof(Rigidbody2D))]
public sealed class PlayerCombat : MonoBehaviour
{
    private static readonly int Attack = Animator.StringToHash("Attack");
    private static readonly int AttackFacing = Animator.StringToHash("AttackFacing");

    private PlayerController movement;
    private Animator animator;
    private PickaxeSwingVisual pickaxeVisual;
    private Rigidbody2D body;
    private Health health;
    private DamageReaction reaction;
    private Vector2 attackDirection = Vector2.down;
    private bool attackRequested;
    private float attackRequestExpires;
    private PlayerAttackDamage attackDamage;

    [Header("Áudios da picareta")]
    [SerializeField] private AudioSource pickaxeAudioSource;
    [SerializeField] private AudioClip pickaxeSwingAudio;
    [SerializeField] private AudioClip groundHitAudio;
    [SerializeField] private AudioClip oreHitAudio;
    [SerializeField] private AudioClip oreBreakAudio;
    [SerializeField] private AudioClip attackVoiceAudio;

    public bool IsAttacking => attackRequested ||
        (animator != null && animator.GetCurrentAnimatorStateInfo(0).IsTag("Attack"));

    private void Awake()
    {
        movement = GetComponent<PlayerController>();
        animator = GetComponent<Animator>();
        pickaxeVisual = GetComponentInChildren<PickaxeSwingVisual>();
        body = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        reaction = GetComponent<DamageReaction>();
        attackDamage = GetComponent<PlayerAttackDamage>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f || movement.IsRolling || PickaxeUpgradePillar.ConsumedClickThisFrame || attackDamage == null || !attackDamage.isActiveAndEnabled || !attackDamage.HasArea || (reaction != null && reaction.IsRecoiling) || (health != null && !health.IsAlive) || !AttackPressed() || !animator.isActiveAndEnabled || IsAttacking)
            return;

        attackDirection = movement.AttackDirection;
        movement.SetSpriteFacing(attackDirection.x > 0f);
        pickaxeVisual?.Aim(attackDirection);
        body.linearVelocity = Vector2.zero;
        attackDamage.PrepareAttack(attackDirection);
        animator.SetFloat(AttackFacing, attackDirection.x < 0f ? 3f : attackDirection.x > 0f ? 2f : attackDirection.y > 0f ? 1f : 0f);
        attackRequested = true;
        attackRequestExpires = Time.time + 0.2f;
        animator.SetTrigger(Attack);
        PlayPickaxeSound(attackVoiceAudio);
    }

    private void LateUpdate()
    {
        if (!attackRequested)
            return;

        if (animator.GetCurrentAnimatorStateInfo(0).IsTag("Attack") ||
            (health != null && !health.IsAlive) ||
            (reaction != null && reaction.IsRecoiling))
            attackRequested = false;
        else if (Time.time >= attackRequestExpires)
        {
            attackRequested = false;
            animator.ResetTrigger(Attack);
        }
    }

    private void OnDisable()
    {
        attackRequested = false;
        if (animator != null && animator.isActiveAndEnabled)
            animator.ResetTrigger(Attack);
    }

    private static bool AttackPressed()
    {
        return Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
               Mouse.current?.leftButton.wasPressedThisFrame == true ||
               Gamepad.current?.buttonWest.wasPressedThisFrame == true;
    }

    internal void PlayGroundHitSound()
    {
        PlayPickaxeSound(groundHitAudio);
    }

    internal void PlayOreHitSound()
    {
        PlayPickaxeSound(oreHitAudio);
    }

    internal void PlayOreBreakSound()
    {
        PlayPickaxeSound(oreBreakAudio);
    }

    public void PlayPickaxeSwingSound()
    {
        PlayPickaxeSound(pickaxeSwingAudio);
    }

    private void PlayPickaxeSound(AudioClip clip)
    {
        if (pickaxeAudioSource == null)
        {
            Debug.LogError("AudioSource da picareta nao foi atribuido!", this);
            return;
        }

        if (clip == null)
        {
            Debug.LogError("O AudioClip da picareta nao foi atribuido!", this);
            return;
        }

        pickaxeAudioSource.PlayOneShot(clip);
    }
}
