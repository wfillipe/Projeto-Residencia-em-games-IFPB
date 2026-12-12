using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class DwarfRollVisual : MonoBehaviour
{
    private Animator animator;
    private SpriteRenderer visual;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private Vector3 restScale;
    private bool poseApplied;

    private void Awake()
    {
        animator = GetComponentInParent<Animator>();
        visual = GetComponent<SpriteRenderer>();
        restPosition = transform.localPosition;
        restRotation = transform.localRotation;
        restScale = transform.localScale;
    }

    private void LateUpdate()
    {
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (!state.IsTag("Roll") || state.normalizedTime >= 1f)
        {
            RestorePose();
            return;
        }

        // Gira o desenho ao redor do corpo encolhido, sem girar o collider.
        poseApplied = true;
        float t = Mathf.Clamp01(state.normalizedTime);
        float spin = Mathf.InverseLerp(0.22f, 0.80f, t);
        float crouch = Mathf.Sin(t * Mathf.PI);
        float angle = spin * (visual.flipX ? 360f : -360f);
        var rotation = Quaternion.Euler(0f, 0f, angle);
        Vector3 pivot = new(0f, 0.66f * restScale.y, 0f);
        Vector3 center = pivot - Vector3.up * (0.23f * restScale.y * crouch);
        transform.localScale = new Vector3(restScale.x, restScale.y * (1f - 0.12f * crouch), restScale.z);
        transform.localRotation = restRotation * rotation;
        transform.localPosition = restPosition + restRotation * (center - rotation * pivot);
    }

    private void OnDisable() => RestorePose();

    private void RestorePose()
    {
        if (!poseApplied)
            return;

        poseApplied = false;
        transform.localPosition = restPosition;
        transform.localRotation = restRotation;
        transform.localScale = restScale;
    }
}
