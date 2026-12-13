using System.Collections;
using UnityEngine;

public sealed class BossSummon : MonoBehaviour
{
    [SerializeField] private Health bossHealth;
    [SerializeField] private GameObject reinforcements;
    [SerializeField] private AudioClip roar;
    [SerializeField, Min(0f)] private float summonDelay = 0.65f;

    private bool summoned;

    private void OnEnable()
    {
        if (bossHealth != null)
            bossHealth.Damaged += CheckHealth;
    }

    private void OnDisable()
    {
        if (bossHealth != null)
            bossHealth.Damaged -= CheckHealth;
    }

    private void CheckHealth()
    {
        if (summoned || bossHealth == null || !bossHealth.IsAlive || bossHealth.Current > bossHealth.Max * 0.5f)
            return;

        summoned = true;
        if (roar != null && bossHealth.TryGetComponent<AudioSource>(out var source))
            source.PlayOneShot(roar);

        GameMenus.Announce("O chefe chamou reforços!");
        StartCoroutine(ActivateReinforcements());
    }

    private IEnumerator ActivateReinforcements()
    {
        yield return new WaitForSeconds(summonDelay);
        if (bossHealth != null && bossHealth.IsAlive && reinforcements != null)
            reinforcements.SetActive(true);
    }
}
