
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Controla la interacción del jugador con las armas.
/// Incluye detección, indicador visual y sonido de recogida.
/// THE LAST SIGNAL
/// </summary>
public class WeaponController : MonoBehaviour
{
    [Header("Input System")]
    [SerializeField] private InputActionAsset inputActions;

    [Header("Player References")]
    [SerializeField] private Camera playerCamera;

    [Header("Weapon References")]
    [SerializeField] private GameObject heldWeapon;

    [Header("Interaction Configuration")]
    [SerializeField] private float interactionRange = 2.5f;
    [SerializeField] private LayerMask interactionLayers = ~0;

    [Header("Interaction UI")]
    [SerializeField] private TMP_Text interactionPrompt;
    [SerializeField] private string pickupPromptText = "[ E ] RECOGER ARMA";

    [Header("Pickup Audio")]
    [SerializeField] private AudioSource pickupAudioSource;
    [SerializeField] private AudioClip pickupSound;

    [Range(0f, 1f)]
    [SerializeField] private float pickupVolume = 0.8f;

    private InputAction interactAction;

    private WeaponPickup currentPickup;

    private bool hasWeapon;
    private bool promptVisible;

    private void Awake()
    {
        if (inputActions == null)
        {
            Debug.LogError(
                "WEAPON: Input Actions no asignado.", this
            );
            enabled = false;
            return;
        }

        InputActionMap playerMap =
            inputActions.FindActionMap("Player", false);

        if (playerMap == null)
        {
            Debug.LogError(
                "WEAPON: No se encontró el mapa Player.", this
            );
            enabled = false;
            return;
        }

        interactAction = playerMap.FindAction("Interact", false);

        if (interactAction == null)
        {
            Debug.LogError(
                "WEAPON: No se encontró la acción Interact.", this
            );
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (interactAction == null)
            return;

        interactAction.performed += OnInteract;
        interactAction.Enable();
    }

    private void OnDisable()
    {
        if (interactAction == null)
            return;

        interactAction.performed -= OnInteract;
        interactAction.Disable();
    }

    private void Start()
    {
        hasWeapon = false;
        currentPickup = null;

        if (heldWeapon != null)
        {
            heldWeapon.SetActive(false);
        }

        if (interactionPrompt != null)
        {
            interactionPrompt.gameObject.SetActive(false);
        }

        if (pickupAudioSource == null)
        {
            pickupAudioSource = GetComponent<AudioSource>();
        }

        Debug.Log("WEAPON: Sistema de recogida inicializado.", this);
    }

    private void Update()
    {
        if (hasWeapon)
        {
            HideInteractionPrompt();
            currentPickup = null;
            return;
        }

        RefreshPickupTarget();
    }

    // =====================================================
    // DETECCIÓN DEL ARMA
    // =====================================================

    private void RefreshPickupTarget()
    {
        WeaponPickup detectedPickup = null;

        if (playerCamera != null)
        {
            Vector3 origin = playerCamera.transform.position;
            Vector3 direction = playerCamera.transform.forward;

            if (Physics.Raycast(
                origin,
                direction,
                out RaycastHit hit,
                interactionRange,
                interactionLayers,
                QueryTriggerInteraction.Ignore))
            {
                detectedPickup =
                    hit.collider.GetComponentInParent<WeaponPickup>();

                if (detectedPickup != null &&
                    detectedPickup.IsCollected)
                {
                    detectedPickup = null;
                }
            }
        }

        currentPickup = detectedPickup;

        if (currentPickup != null)
        {
            ShowInteractionPrompt();
        }
        else
        {
            HideInteractionPrompt();
        }
    }

    // =====================================================
    // INDICADOR VISUAL
    // =====================================================

    private void ShowInteractionPrompt()
    {
        if (interactionPrompt == null)
            return;

        interactionPrompt.text = pickupPromptText;

        if (!promptVisible)
        {
            interactionPrompt.gameObject.SetActive(true);
            promptVisible = true;
        }
    }

    private void HideInteractionPrompt()
    {
        if (interactionPrompt == null)
            return;

        if (promptVisible)
        {
            interactionPrompt.gameObject.SetActive(false);
            promptVisible = false;
        }
    }

    // =====================================================
    // INTERACCIÓN
    // =====================================================

    private void OnInteract(InputAction.CallbackContext context)
    {
        if (hasWeapon)
            return;

        // Actualizar la detección antes de recoger.
        RefreshPickupTarget();

        if (currentPickup == null)
            return;

        CollectWeapon(currentPickup);
    }

    // =====================================================
    // RECOGIDA DEL ARMA
    // =====================================================

    private void CollectWeapon(WeaponPickup pickup)
    {
        if (pickup == null || heldWeapon == null)
            return;

        // Reproducir sonido desde el jugador.
        PlayPickupSound();

        // Ejecutar la recogida del objeto del escenario.
        if (!pickup.Collect())
            return;

        // Equipar el arma.
        heldWeapon.SetActive(true);

        hasWeapon = true;
        currentPickup = null;

        HideInteractionPrompt();

        Debug.Log(
            "WEAPON EQUIPPED: " + pickup.WeaponName,
            this
        );
    }

    // =====================================================
    // SONIDO DE RECOGIDA
    // =====================================================

    private void PlayPickupSound()
    {
        if (pickupAudioSource == null || pickupSound == null)
            return;

        pickupAudioSource.PlayOneShot(
            pickupSound,
            pickupVolume
        );
    }

    // =====================================================
    // CONSULTA DEL ESTADO
    // =====================================================

    public bool HasWeapon()
    {
        return hasWeapon;
    }
}
