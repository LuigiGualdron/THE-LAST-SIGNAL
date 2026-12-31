
using UnityEngine;
using TMPro;

/// <summary>
/// Control visual dinámico del crosshair.
/// THE LAST SIGNAL - Unity 6
/// </summary>
public class CrosshairController : MonoBehaviour
{
    public enum CrosshairState
    {
        Normal,
        Available,
        Unavailable
    }

    [Header("Crosshair Reference")]
    [SerializeField] private TMP_Text crosshairText;

    [Header("Crosshair Colors")]
    [SerializeField]
    private Color normalColor =
        new Color(0.35f, 0.85f, 1f, 1f);

    [SerializeField]
    private Color availableColor =
        new Color(0.2f, 1f, 0.45f, 1f);

    [SerializeField]
    private Color unavailableColor =
        new Color(1f, 0.2f, 0.3f, 1f);

    private CrosshairState currentState;

    private void Awake()
    {
        if (crosshairText == null)
        {
            Debug.LogError(
                "CROSSHAIR: TMP Text no asignado.", this
            );

            enabled = false;
            return;
        }

        SetState(CrosshairState.Normal);
    }

    public void SetState(CrosshairState newState)
    {
        if (crosshairText == null)
            return;

        if (currentState == newState)
            return;

        currentState = newState;

        switch (currentState)
        {
            case CrosshairState.Normal:
                crosshairText.color = normalColor;
                break;

            case CrosshairState.Available:
                crosshairText.color = availableColor;
                break;

            case CrosshairState.Unavailable:
                crosshairText.color = unavailableColor;
                break;
        }
    }

    public CrosshairState GetCurrentState()
    {
        return currentState;
    }
}
