
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
public sealed class PlayerController : MonoBehaviour
{
    // Os valores correspondem aos thresholds dos Blend Trees no Animator.
    private enum Facing { South = 0, North = 1, East = 2, NorthEast = 3, SouthEast = 4 }

    private static readonly int IsMoving = Animator.StringToHash("IsMoving");
    private static readonly int FacingParameter = Animator.StringToHash("Facing");

    [SerializeField, Min(0f)] private float moveSpeed = 3f;
    [SerializeField] private SpriteRenderer bodySprite;
    [SerializeField] private SpriteRenderer hairSprite;

    [Header("Áudios")]
    [SerializeField] private AudioSource footstepsSource;
    [SerializeField] private AudioSource damageSource;
    [SerializeField] private AudioClip walkingAudio;
    [SerializeField] private AudioClip damageAudio;
    [SerializeField] private AudioClip deathAudio;

    private Rigidbody2D body;
    private Animator animator;
    private Vector2 direction;
    private Facing facing;
    private PlayerCombat combat;
    private Health health;
    private DamageReaction reaction;
    private PlayerAttackDamage attackDamage;
    private bool lastMovementFlip;

    [SerializeField, Min(1f)] private float rollSpeedMultiplier = 2.6f;

    private const float RollDuration = 0.32f;
    private static readonly int RollState = Animator.StringToHash("Base Layer.Roll");
    private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");
    private Vector2 rollDirection;
    private float rollUntil;
    private float nextRoll;
    private bool rolling;

    internal bool IsRolling => rolling;
    internal bool IsRollReady => !rolling && Time.time >= nextRoll &&
        (combat == null || !combat.IsAttacking) && (reaction == null || !reaction.IsRecoiling);
    internal Vector2 AttackDirection { get; private set; } = Vector2.down;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        combat = GetComponent<PlayerCombat>();
        health = GetComponent<Health>();
        reaction = GetComponent<DamageReaction>();
        attackDamage = GetComponent<PlayerAttackDamage>();
    }

    private void OnEnable()
    {
        if (health != null)
            health.Damaged += PlayDamageSound;
    }

    private void Update()
    {
        if (Time.timeScale == 0f || (health != null && !health.IsAlive))
        {
            UpdateFootsteps(false);
            return;
        }

        if (rolling)
        {
            if (Time.time < rollUntil)
                return;

            rolling = false;
            animator.Play(IdleState, 0, 0f);
            if (PlayerUpgrades.Has(PlayerUpgrades.Upgrade.RollPulse) && attackDamage != null)
                attackDamage.ApplyRollPulse();
        }

        if (combat != null && combat.IsAttacking)
        {
            UpdateFootsteps(false);
            return;
        }

        if (reaction != null && reaction.IsRecoiling)
        {
            animator.SetBool(IsMoving, false);
            UpdateFootsteps(false);
            return;
        }

        direction = ReadDirection(Keyboard.current);
        bool moving = direction != Vector2.zero;

        if (PlayerUpgrades.Has(PlayerUpgrades.Upgrade.Roll) && IsRollReady &&
            (Keyboard.current?.leftShiftKey.wasPressedThisFrame == true ||
             Keyboard.current?.rightShiftKey.wasPressedThisFrame == true ||
             Gamepad.current?.buttonEast.wasPressedThisFrame == true))
        {
            rollDirection = moving ? direction : AttackDirection;
            rollUntil = Time.time + RollDuration;
            nextRoll = Time.time + 0.85f;
            rolling = true;
            if (health != null)
                health.ProtectUntil(rollUntil);
            SetSpriteFacing(rollDirection.x < 0f);
            animator.SetBool(IsMoving, false);
            animator.Play(RollState, 0, 0f);
            UpdateFootsteps(false);
            return;
        }

        UpdateFootsteps(moving);

        if (moving)
        {
            facing = GetFacing(direction);

            // Em uma diagonal, o golpe usa o eixo vertical.
            AttackDirection = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? Vector2.right * Mathf.Sign(direction.x)
                : Vector2.up * Mathf.Sign(direction.y);

            bool flip = direction.x < 0f;

            // Mantém a orientação ajustada para a arte da diagonal de costas.
            if (facing == Facing.NorthEast)
                flip = !flip;

            lastMovementFlip = flip;
        }

        // O Animator decide as transições e seleciona o clipe em cada Blend Tree.
        SetSpriteFacing(lastMovementFlip);

        animator.SetFloat(FacingParameter, (int)facing);
        animator.SetBool(IsMoving, moving);
    }

    private void FixedUpdate()
    {
        if (reaction != null && reaction.IsRecoiling)
            return;

        bool stopped = (health != null && !health.IsAlive) || (combat != null && combat.IsAttacking);
        float speed = moveSpeed * (PlayerUpgrades.Has(PlayerUpgrades.Upgrade.Speed) ? 1.2f : 1f);
        body.linearVelocity = stopped ? Vector2.zero :
            rolling ? (Time.time < rollUntil ? rollDirection * (moveSpeed * rollSpeedMultiplier) : Vector2.zero) : direction * speed;

        if (health != null && !health.IsAlive)
            animator.SetBool(IsMoving, false);
    }

    // Controla o som dos passos conforme o movimento do personagem.
    private void UpdateFootsteps(bool moving)
    {
        if (footstepsSource == null || walkingAudio == null)
            return;

        if (moving)
        {
            if (!footstepsSource.isPlaying)
            {
                footstepsSource.clip = walkingAudio;
                footstepsSource.loop = true;
                footstepsSource.Play();
            }
        }
        else if (footstepsSource.isPlaying)
        {
            footstepsSource.Stop();
        }
    }

    // Reproduz o gemido quando o personagem recebe dano.
    private void PlayDamageSound()
    {
        AudioClip clip = health != null && !health.IsAlive && deathAudio != null ? deathAudio : damageAudio;
        if (damageSource != null && clip != null)
            damageSource.PlayOneShot(clip);
    }

    private void OnDisable()
    {
        direction = Vector2.zero;

        if (body != null)
            body.linearVelocity = Vector2.zero;

        if (animator != null)
            animator.SetBool(IsMoving, false);

        if (footstepsSource != null)
            footstepsSource.Stop();

        if (health != null)
            health.Damaged -= PlayDamageSound;
    }

    internal void SetSpriteFacing(bool flip)
    {
        if (bodySprite != null && bodySprite.flipX != flip)
            bodySprite.flipX = flip;

        if (hairSprite != null && hairSprite.flipX != flip)
            hairSprite.flipX = flip;
    }

    private static Facing GetFacing(Vector2 direction)
    {
        if (direction.x == 0f)
            return direction.y > 0f ? Facing.North : Facing.South;

        if (direction.y == 0f)
            return Facing.East;

        return direction.y > 0f ? Facing.NorthEast : Facing.SouthEast;
    }

    private static Vector2 ReadDirection(Keyboard keys)
    {
        bool right = keys != null && (keys.dKey.isPressed || keys.rightArrowKey.isPressed);
        bool left = keys != null && (keys.aKey.isPressed || keys.leftArrowKey.isPressed);
        bool up = keys != null && (keys.wKey.isPressed || keys.upArrowKey.isPressed);
        bool down = keys != null && (keys.sKey.isPressed || keys.downArrowKey.isPressed);

        Vector2 keyboardDirection = new Vector2(
            (right ? 1 : 0) - (left ? 1 : 0),
            (up ? 1 : 0) - (down ? 1 : 0)
        ).normalized;

        var gamepad = Gamepad.current;

        if (keyboardDirection != Vector2.zero || gamepad == null)
            return keyboardDirection;

        Vector2 pad = gamepad.dpad.ReadValue();

        if (pad == Vector2.zero)
            pad = gamepad.leftStick.ReadValue();

        if (pad.sqrMagnitude < 0.09f)
            return Vector2.zero;

        // Converte o analógico nas mesmas oito direções do teclado.
        const float diagonalThreshold = 0.38f;
        float absX = Mathf.Abs(pad.x);
        float absY = Mathf.Abs(pad.y);
        float x = absX >= diagonalThreshold * absY ? Mathf.Sign(pad.x) : 0f;
        float y = absY >= diagonalThreshold * absX ? Mathf.Sign(pad.y) : 0f;

        return new Vector2(x, y).normalized;
    }
}
