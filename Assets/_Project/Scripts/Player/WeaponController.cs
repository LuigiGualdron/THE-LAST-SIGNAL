
using UnityEngine;

/// <summary>
/// Controla el equipamiento del arma del jugador.
/// La detección e interacción se delegan a InteractionSystem.
/// THE LAST SIGNAL - Unity 6
/// </summary>
public class WeaponController : MonoBehaviour
{
    [Header("Weapon References")]
    [SerializeField] private GameObject heldWeapon;

    [Header("Pickup Audio")]
    [SerializeField] private AudioSource pickupAudioSource;
    [SerializeField] private AudioClip pickupSound;

    [Range(0f, 1f)]
    [SerializeField] private float pickupVolume = 0.8f;

    [Header("Inventory Reference")]
    [SerializeField] private InventoryManager inventoryManager;

    private bool hasWeapon;

    private void Awake()
    {
        if (heldWeapon == null)
        {
            Debug.LogError(
                "WEAPON: Held Weapon no asignado.", this
            );
        }
    }

    private void Start()
    {
        hasWeapon = false;

        if (heldWeapon != null)
            heldWeapon.SetActive(false);

        if (pickupAudioSource == null)
            pickupAudioSource = GetComponent<AudioSource>();

        Debug.Log(
            "WEAPON: Sistema de equipamiento inicializado.", this
        );
    }

    // =========================================
    // EQUIPAMIENTO
    // =========================================

    public bool TryCollectWeapon(WeaponPickup pickup)
    {
        if (pickup == null || heldWeapon == null)
            return false;

        if (inventoryManager == null)
        {
            Debug.LogError(
                "WEAPON: InventoryManager no asignado.", this
            );
            return false;
        }

        if (hasWeapon ||
            inventoryManager.HasItem("LASER_PISTOL"))
            return false;

        // Registrar el arma en el inventario.
        bool added = inventoryManager.AddItem(
            "LASER_PISTOL",
            pickup.WeaponName,
            "WEAPON",
            false
        );

        if (!added)
            return false;

        // Confirmar recogida física.
        if (!pickup.Collect())
        {
            inventoryManager.RemoveItem("LASER_PISTOL");
            return false;
        }

        heldWeapon.SetActive(true);
        hasWeapon = true;

        PlayPickupSound();

        Debug.Log(
            "WEAPON EQUIPPED: " + pickup.WeaponName,
            this
        );

        return true;
    }

    // =========================================
    // SONIDO
    // =========================================

    private void PlayPickupSound()
    {
        if (pickupAudioSource == null || pickupSound == null)
            return;

        pickupAudioSource.PlayOneShot(
            pickupSound,
            pickupVolume
        );
    }

    // =========================================
    // CONSULTA
    // =========================================

    public bool HasWeapon()
    {
        return hasWeapon;
    }
}
