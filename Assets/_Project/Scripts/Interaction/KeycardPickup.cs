
using UnityEngine;

/// <summary>
/// Gestiona la recogida de tarjetas de acceso.
/// Registra el identificador en el inventario.
/// THE LAST SIGNAL - Unity 6
/// </summary>
public class KeycardPickup : MonoBehaviour, IInteractable
{
    [Header("Card Configuration")]

    [Tooltip("Identificador único de la tarjeta.")]
    [SerializeField] private string itemID = "KEYCARD_CRYO";

    [Tooltip("Nombre visible de la tarjeta.")]
    [SerializeField] private string itemName = "Cryogenic Access Card";

    [Header("Player References")]

    [Tooltip("Inventario del jugador.")]
    [SerializeField] private InventoryManager inventoryManager;

    [Header("Visual Configuration")]

    [Tooltip("Modelo visual de la tarjeta.")]
    [SerializeField] private GameObject cardModel;

    [Header("Pickup Audio")]

    [Tooltip("AudioSource del jugador.")]
    [SerializeField] private AudioSource pickupAudioSource;

    [Tooltip("Sonido de recogida.")]
    [SerializeField] private AudioClip pickupSound;

    [Range(0f, 1f)]
    [SerializeField] private float pickupVolume = 0.8f;

    private bool isCollected;

    public string ItemID => itemID;

    public bool IsCollected => isCollected;

    // =========================================
    // INTERFAZ DE INTERACCIÓN
    // =========================================

    public bool CanInteract()
    {
        if (isCollected || inventoryManager == null)
            return false;

        return !inventoryManager.HasItem(itemID);
    }

    public string GetInteractionPrompt()
    {
        return "[ E ] RECOGER TARJETA";
    }

    public void Interact()
    {
        if (!CanInteract())
            return;

        // Registrar objeto en el inventario.
        bool added = inventoryManager.AddItem(
            itemID,
            itemName,
            "ACCESS",
            false
        );

        if (!added)
            return;

        // Reproducir sonido desde el jugador.
        if (pickupAudioSource != null &&
            pickupSound != null)
        {
            pickupAudioSource.PlayOneShot(
                pickupSound,
                pickupVolume
            );
        }

        isCollected = true;

        // Ocultar modelo.
        if (cardModel != null)
        {
            cardModel.SetActive(false);
        }

        // Desactivar objeto del escenario.
        gameObject.SetActive(false);

        Debug.Log(
            "KEYCARD PICKED UP: " + itemName +
            " [" + itemID + "]",
            this
        );
    }
}
