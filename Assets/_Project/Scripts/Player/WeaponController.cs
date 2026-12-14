
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controla la interacción del jugador con las armas
/// disponibles en el escenario.
/// </summary>
public class WeaponController : MonoBehaviour
{
    [Header("Input System")]

    [Tooltip("Asset de acciones del jugador.")]
    [SerializeField] private InputActionAsset inputActions;

    [Header("Player References")]

    [Tooltip("Cámara principal del jugador.")]
    [SerializeField] private Camera playerCamera;

    [Header("Weapon References")]

    [Tooltip("Contenedor del arma equipada.")]
    [SerializeField] private GameObject heldWeapon;

    [Header("Interaction Configuration")]

    [Tooltip("Distancia máxima para recoger un arma.")]
    [SerializeField] private float interactionRange = 2.5f;

    [Tooltip("Capas que pueden contener objetos recogibles.")]
    [SerializeField] private LayerMask interactionLayers = ~0;

    // Referencia a la acción de interacción.
    private InputAction interactAction;

    // Controla si el jugador ya tiene un arma.
    private bool hasWeapon = false;

    private void Awake()
    {
        // Busca el mapa de acciones del jugador.
        InputActionMap playerMap =
            inputActions.FindActionMap("Player", true);

        // Busca la acción Interact.
        interactAction =
            playerMap.FindAction("Interact", true);
    }

    private void OnEnable()
    {
        // Suscribe el evento de interacción.
        interactAction.performed += OnInteract;

        // Habilita exclusivamente esta acción.
        interactAction.Enable();
    }

    private void OnDisable()
    {
        // Elimina la suscripción al evento.
        interactAction.performed -= OnInteract;

        // Deshabilita la acción.
        interactAction.Disable();
    }

    private void Start()
    {
        // El jugador comienza sin armas.
        hasWeapon = false;

        // El arma equipada permanece oculta.
        if (heldWeapon != null)
        {
            heldWeapon.SetActive(false);
        }
    }

    /// <summary>
    /// Se ejecuta cuando el jugador presiona E.
    /// </summary>
    private void OnInteract(
        InputAction.CallbackContext context)
    {
        // No permite recoger otra arma si ya tiene una.
        if (hasWeapon)
            return;

        TryPickupWeapon();
    }

    /// <summary>
    /// Comprueba si existe un arma delante del jugador.
    /// </summary>
    private void TryPickupWeapon()
    {
        // Comprueba que exista una cámara asignada.
        if (playerCamera == null)
        {
            Debug.LogWarning(
                "WeaponController: Player Camera no asignada."
            );

            return;
        }

        // Comprueba que exista el contenedor del arma.
        if (heldWeapon == null)
        {
            Debug.LogWarning(
                "WeaponController: Held Weapon no asignada."
            );

            return;
        }

        // Origen del Raycast: centro de la cámara.
        Vector3 origin = playerCamera.transform.position;

        // Dirección: hacia donde mira el jugador.
        Vector3 direction = playerCamera.transform.forward;

        // Detecta objetos delante del jugador.
        if (Physics.Raycast(
            origin,
            direction,
            out RaycastHit hit,
            interactionRange,
            interactionLayers,
            QueryTriggerInteraction.Ignore))
        {
            // Busca el componente en el objeto impactado
            // o en alguno de sus padres.
            WeaponPickup pickup =
                hit.collider.GetComponentInParent<WeaponPickup>();

            // Comprueba si el objeto es un arma recogible.
            if (pickup != null)
            {
                CollectWeapon(pickup);
            }
        }
    }

    /// <summary>
    /// Recoge el arma y la equipa al jugador.
    /// </summary>
    private void CollectWeapon(WeaponPickup pickup)
    {
        // Intenta recoger el arma del escenario.
        if (!pickup.Collect())
            return;

        // Activa el arma que está frente a la cámara.
        heldWeapon.SetActive(true);

        // Actualiza el estado del jugador.
        hasWeapon = true;

        Debug.Log(
            "WEAPON EQUIPPED: " + pickup.WeaponName
        );
    }
}
