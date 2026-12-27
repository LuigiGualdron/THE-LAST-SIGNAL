using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Controla una barra de vida usando una Image en modo Filled o un Slider.
/// </summary>
public class HealthBarUI : MonoBehaviour
{
    [Header("Referencias UI")]
    [SerializeField] private Image fillImage;
    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text percentageText;

    private void Awake()
    {
        if (fillImage != null)
        {
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillAmount = 1f;
        }

        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
        }
    }

    public void ActualizarVida(float vidaActual, float vidaMaxima)
    {
        float porcentaje = vidaMaxima > 0f ? Mathf.Clamp01(vidaActual / vidaMaxima) : 0f;

        if (fillImage != null)
            fillImage.fillAmount = porcentaje;

        if (slider != null)
            slider.value = porcentaje;

        if (percentageText != null)
            percentageText.text = Mathf.RoundToInt(porcentaje * 100f) + "%";
    }
}