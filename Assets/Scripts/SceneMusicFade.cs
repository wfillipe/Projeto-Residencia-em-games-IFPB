using System.Collections;
using UnityEngine;

public sealed class SceneMusicFade : MonoBehaviour
{
    [SerializeField] private AudioSource music;
    [SerializeField, Min(0f)] private float fadeSeconds = 2f;
    [Header("Ambiente da fase")]
    [SerializeField] private AudioClip ambienceAudio;
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.6f;

    private IEnumerator Start()
    {
        if (ambienceAudio != null)
        {
            var ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.clip = ambienceAudio;
            ambienceSource.loop = true;
            ambienceSource.playOnAwake = true;
            ambienceSource.volume = ambienceVolume;
            ambienceSource.spatialBlend = 0f;
            ambienceSource.Play();
        }

        if (music == null)
            yield break;

        float targetVolume = music.volume;
        if (fadeSeconds <= 0f)
        {
            music.Play();
            yield break;
        }

        music.volume = 0f;
        music.Play();

        for (float elapsed = 0f; elapsed < fadeSeconds; elapsed += Time.unscaledDeltaTime)
        {
            music.volume = targetVolume * Mathf.SmoothStep(0f, 1f, elapsed / fadeSeconds);
            yield return null;
        }
        music.volume = targetVolume;
    }
}
