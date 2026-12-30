
using UnityEngine;

/// <summary>
/// Gestiona el arma disponible en el escenario.
/// Implementa el sistema general de interacción.
/// THE LAST SIGNAL - Unity 6
/// </summary>
public class WeaponPickup : MonoBehaviour, IInteractable
{
    [Header("Pickup Configuration")]

    [Tooltip("Nombre identificador del arma.")]
    [SerializeField] private string weaponName = "Laser Pistol";

    [Tooltip("Modelo visible del arma en el escenario.")]
    [SerializeField] private GameObject pickupModel;

    [Tooltip("Controlador encargado de equipar el arma.")]
    [SerializeField] private WeaponController weaponController;

    private bool isCollected;

    public bool IsCollected => isCollected;

    public string WeaponName => weaponName;

    // =========================================
    // INTERFAZ DE INTERACCIÓN
    // =========================================

    public bool CanInteract()
    {
        return !isCollected &&
               weaponController != null &&
               !weaponController.HasWeapon();
    }

    public string GetInteractionPrompt()
    {
        return "[ E ] RECOGER ARMA";
    }

    public void Interact()
    {
        if (!CanInteract())
            return;

        weaponController.TryCollectWeapon(this);
    }

    // =========================================
    // RECOGIDA
    // =========================================

    public bool Collect()
    {
        if (isCollected)
            return false;

        isCollected = true;

        if (pickupModel != null)
            pickupModel.SetActive(false);

        gameObject.SetActive(false);

        Debug.Log(
            "WEAPON PICKED UP: " + weaponName,
            this
        );

        return true;
    }
}
