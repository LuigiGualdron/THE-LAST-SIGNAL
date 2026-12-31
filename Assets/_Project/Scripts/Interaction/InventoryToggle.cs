
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryToggle : MonoBehaviour
{
    [Header("Inventory UI")]
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private CanvasGroup inventoryCanvasGroup;

    [Header("Animation Settings")]
    [SerializeField] private float fadeDuration = 0.25f;

    private bool isOpen = false;
    private Coroutine fadeCoroutine;

    private void Start()
    {
        if (inventoryPanel == null || inventoryCanvasGroup == null)
        {
            Debug.LogError("InventoryToggle: Missing UI references.");
            return;
        }

        inventoryPanel.SetActive(true);

        inventoryCanvasGroup.alpha = 0f;
        inventoryCanvasGroup.interactable = false;
        inventoryCanvasGroup.blocksRaycasts = false;
    }

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.iKey.wasPressedThisFrame)
        {
            ToggleInventory();
        }
    }

    private void ToggleInventory()
    {
        if (inventoryPanel == null || inventoryCanvasGroup == null)
            return;

        isOpen = !isOpen;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(
            FadeInventory(isOpen)
        );
    }

    private IEnumerator FadeInventory(bool show)
    {
        inventoryPanel.SetActive(true);

        if (show)
        {
            inventoryCanvasGroup.interactable = true;
            inventoryCanvasGroup.blocksRaycasts = true;
        }
        else
        {
            inventoryCanvasGroup.interactable = false;
            inventoryCanvasGroup.blocksRaycasts = false;
        }

        float startAlpha = inventoryCanvasGroup.alpha;
        float targetAlpha = show ? 1f : 0f;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / fadeDuration);

            inventoryCanvasGroup.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                progress
            );

            yield return null;
        }

        inventoryCanvasGroup.alpha = targetAlpha;

        if (!show)
            inventoryPanel.SetActive(false);

        fadeCoroutine = null;
    }
}
