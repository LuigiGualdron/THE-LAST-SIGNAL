
using UnityEngine;

/// <summary>
/// Gestiona el arma que se encuentra disponible para recoger
/// dentro del escenario.
/// </summary>
public class WeaponPickup : MonoBehaviour
{
    [Header("Pickup Configuration")]

    [Tooltip("Nombre identificador del arma.")]
    [SerializeField] private string weaponName = "Laser Pistol";

    [Tooltip("Modelo visible del arma en el escenario.")]
    [SerializeField] private GameObject pickupModel;

    private bool isCollected = false;

    /// <summary>
    /// Indica si el arma ya fue recogida.
    /// </summary>
    public bool IsCollected => isCollected;

    /// <summary>
    /// Devuelve el nombre del arma.
    /// </summary>
    public string WeaponName => weaponName;

    /// <summary>
    /// Ejecuta la recogida del arma.
    /// </summary>
    public bool Collect()
    {
        // Evita recoger varias veces la misma arma.
        if (isCollected)
            return false;

        isCollected = true;

        // Desactiva el objeto que estaba en el escenario.
        gameObject.SetActive(false);

        Debug.Log("WEAPON PICKED UP: " + weaponName);

        return true;
    }
}
