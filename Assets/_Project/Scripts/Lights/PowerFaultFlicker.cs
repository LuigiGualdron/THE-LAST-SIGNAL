
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Light))]
public class PowerFaultFlicker : MonoBehaviour
{
    [Header("Intensidad")]
    [SerializeField] private float normalIntensity = 450f;
    [SerializeField] private float flashIntensity = 650f;
    [SerializeField] private float whiteFlashIntensity = 900f;

    [Header("Intervalos aleatorios")]
    [SerializeField] private float minInterval = 1.2f;
    [SerializeField] private float maxInterval = 3.5f;

    [Header("Duracion de los destellos")]
    [SerializeField] private float amberFlashDuration = 0.12f;
    [SerializeField] private float whiteFlashDuration = 0.06f;
    [SerializeField] private float blackoutDuration = 0.15f;

    [Header("Colores")]
    [SerializeField]
    private Color amberColor =
        new Color(1f, 0.35f, 0.05f);

    [SerializeField] private Color whiteColor = Color.white;

    private Light powerLight;
    private Color originalColor;

    private void Awake()
    {
        powerLight = GetComponent<Light>();
        originalColor = powerLight.color;
    }

    private void OnEnable()
    {
        StartCoroutine(FaultSequence());
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        if (powerLight != null)
        {
            powerLight.color = originalColor;
            powerLight.intensity = normalIntensity;
        }
    }

    private IEnumerator FaultSequence()
    {
        powerLight.color = amberColor;
        powerLight.intensity = normalIntensity;

        while (true)
        {
            yield return new WaitForSeconds(
                Random.Range(minInterval, maxInterval)
            );

            // Primer fallo: destello ambar
            powerLight.intensity = flashIntensity;
            yield return new WaitForSeconds(amberFlashDuration);

            // Apagon breve
            powerLight.intensity = 0f;
            yield return new WaitForSeconds(blackoutDuration);

            // Destello blanco ocasional
            if (Random.value > 0.5f)
            {
                powerLight.color = whiteColor;
                powerLight.intensity = whiteFlashIntensity;

                yield return new WaitForSeconds(whiteFlashDuration);
            }

            // Recuperacion
            powerLight.color = amberColor;
            powerLight.intensity = normalIntensity;
        }
    }
}
