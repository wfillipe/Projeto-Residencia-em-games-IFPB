using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class PickaxeSwingVisual : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float handleScale = 1f;

    private SpriteRenderer visual;
    private Animator animator;
    private Vector2 direction = Vector2.down;

    private void Awake()
    {
        visual = GetComponent<SpriteRenderer>();
        animator = GetComponentInParent<Animator>();
    }

    internal void Aim(Vector2 attackDirection) => direction = attackDirection;

    private void LateUpdate()
    {
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        bool swinging = animator.isActiveAndEnabled && state.IsTag("Attack") && state.normalizedTime < 1f;
        visual.enabled = swinging;
        if (!swinging)
            return;

        // O meio do arco aponta para a mesma direção usada pela caixa de impacto.
        const float impactPhase = 0.56f;
        float t = Mathf.Clamp01(state.normalizedTime / impactPhase);
        float follow = Mathf.InverseLerp(impactPhase, 1f, state.normalizedTime);
        float arc = Mathf.Lerp(100f, 0f, Mathf.SmoothStep(0f, 1f, t)) -
            Mathf.Lerp(0f, 48f, Mathf.SmoothStep(0f, 1f, follow));
        if (direction.x < 0f)
            arc = -arc;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + arc;
        Vector2 handle = new(direction.x * 0.28f, direction.y > 0f ? 0.69f : 0.48f);
        // O pivô do novo sprite fica sobre o cabo, na altura da mão.
        transform.localPosition = handle * handleScale;
        transform.localRotation = Quaternion.Euler(0f, 0f, angle - 135f);
        visual.sortingOrder = direction.y > 0f ? 0 : 3;
    }
}
