
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Light))]
public class FlickeringLight : MonoBehaviour
{
    [Header("Configuracion")]
    [SerializeField] private float baseIntensity = 450f;

    [Header("Tiempo entre fallos")]
    [SerializeField] private float minStableTime = 2f;
    [SerializeField] private float maxStableTime = 6f;

    [Header("Parpadeos")]
    [SerializeField] private int minFlickers = 3;
    [SerializeField] private int maxFlickers = 8;
    [SerializeField] private float minFlickerTime = 0.04f;
    [SerializeField] private float maxFlickerTime = 0.16f;

    [Header("Apagones")]
    [SerializeField] private float blackoutChance = 0.35f;
    [SerializeField] private float minBlackoutTime = 0.15f;
    [SerializeField] private float maxBlackoutTime = 0.5f;

    private Light targetLight;
    private Coroutine flickerRoutine;

    [Header("Audio electrico")]
    [SerializeField] private AudioClip electricalCrackle;
    [SerializeField, Range(0f, 1f)] private float audioVolume = 0.35f;

    private AudioSource audioSource;
    private void Awake()
    {
        targetLight = GetComponent<Light>();
        audioSource = GetComponent<AudioSource>();
        targetLight.intensity = baseIntensity;

    }

    private void OnEnable()
    {
        if (targetLight == null)
            targetLight = GetComponent<Light>();

        flickerRoutine = StartCoroutine(FlickerLoop());
    }

    private void OnDisable()
    {
        if (flickerRoutine != null)
        {
            StopCoroutine(flickerRoutine);
            flickerRoutine = null;
        }

        if (targetLight != null)
        {
            targetLight.intensity = baseIntensity;
        }
    }

    private IEnumerator FlickerLoop()
    {
        while (true)
        {
            // Periodo de funcionamiento normal
            targetLight.intensity = baseIntensity;

            yield return new WaitForSeconds(
                Random.Range(minStableTime, maxStableTime)
            );

            // Ráfaga de parpadeos irregulares
            int flickerCount = Random.Range(
                minFlickers,
                maxFlickers + 1
            );

            for (int i = 0; i < flickerCount; i++)
            {
                targetLight.intensity =
                    baseIntensity * Random.Range(0.1f, 0.65f);

                if (electricalCrackle != null &&
                    audioSource != null &&
                    Random.value > 0.5f)
                {
                    audioSource.PlayOneShot(
                        electricalCrackle,
                        audioVolume
                    );
                }

                yield return new WaitForSeconds(
                    Random.Range(minFlickerTime, maxFlickerTime)
                );

                targetLight.intensity = baseIntensity;

                yield return new WaitForSeconds(
                    Random.Range(minFlickerTime, maxFlickerTime)
                );
            }

            // Apagon ocasional
            if (Random.value < blackoutChance)
            {
                targetLight.intensity = 0f;

                if (electricalCrackle != null && audioSource != null)
                {
                    audioSource.PlayOneShot(
                        electricalCrackle,
                        audioVolume
                    );
                }

                yield return new WaitForSeconds(
                    Random.Range(minBlackoutTime, maxBlackoutTime)
                );

                targetLight.intensity = baseIntensity;
            }
        }
    }
}
