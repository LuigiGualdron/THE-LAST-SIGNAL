
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [Header("AUDIO SOURCES")]
    [SerializeField] private AudioSource aiVoiceSource;
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("STARTUP AUDIO")]
    [SerializeField] private AudioClip startupVoice;
    [SerializeField] private float voiceDelay = 1.5f;

    [Header("AMBIENCE")]
    [SerializeField] private AudioClip ambientLoop;
    [Range(0f, 1f)]
    [SerializeField] private float ambientVolume = 0.25f;

    private void Start()
    {
        InitializeAudio();
    }

    private void InitializeAudio()
    {
        // Ambiente de la nave
        if (ambienceSource != null && ambientLoop != null)
        {
            ambienceSource.clip = ambientLoop;
            ambienceSource.loop = true;
            ambienceSource.volume = ambientVolume;
            ambienceSource.Play();
        }

        // Voz de la inteligencia artificial
        if (aiVoiceSource != null && startupVoice != null)
        {
            aiVoiceSource.playOnAwake = false;
            aiVoiceSource.loop = false;

            Invoke(nameof(PlayStartupVoice), voiceDelay);
        }
    }

    private void PlayStartupVoice()
    {
        if (aiVoiceSource != null && startupVoice != null)
        {
            aiVoiceSource.PlayOneShot(startupVoice);
        }
    }

    public void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    public void StopAmbience()
    {
        if (ambienceSource != null)
            ambienceSource.Stop();
    }

    public void SetAmbienceVolume(float volume)
    {
        if (ambienceSource != null)
            ambienceSource.volume = Mathf.Clamp01(volume);
    }
}
