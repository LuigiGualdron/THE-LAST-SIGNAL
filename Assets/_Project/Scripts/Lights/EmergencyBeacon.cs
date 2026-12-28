
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Light))]
public class EmergencyBeacon : MonoBehaviour
{
    [Header("Configuracion")]
    [SerializeField] private float initialDelay = 0f;

    [Header("Patron de emergencia")]
    [SerializeField] private float firstFlashDuration = 0.18f;
    [SerializeField] private float pauseBetweenFlashes = 0.12f;
    [SerializeField] private float secondFlashDuration = 0.45f;
    [SerializeField] private float blackoutDuration = 1.8f;

    private Light emergencyLight;
    private float originalIntensity;

    private void Awake()
    {
        emergencyLight = GetComponent<Light>();
        originalIntensity = emergencyLight.intensity;
    }

    private void OnEnable()
    {
        StartCoroutine(EmergencySequence());
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        if (emergencyLight != null)
        {
            emergencyLight.intensity = originalIntensity;
        }
    }

    private IEnumerator EmergencySequence()
    {
        emergencyLight.enabled = true;

        if (initialDelay > 0f)
            yield return new WaitForSeconds(initialDelay);

        while (true)
        {
            // Primer destello
            emergencyLight.intensity = originalIntensity;
            yield return new WaitForSeconds(firstFlashDuration);

            // Primera pausa
            emergencyLight.intensity = 0f;
            yield return new WaitForSeconds(pauseBetweenFlashes);

            // Segundo destello
            emergencyLight.intensity = originalIntensity;
            yield return new WaitForSeconds(secondFlashDuration);

            // Apagon
            emergencyLight.intensity = 0f;
            yield return new WaitForSeconds(blackoutDuration);
        }
    }
}
