
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Sistema central de interacción del jugador.
/// Detecta objetos mediante Raycast y ejecuta
/// interacciones a través de IInteractable.
/// THE LAST SIGNAL - Unity 6
/// </summary>
public class InteractionSystem : MonoBehaviour
{
    [Header("Input System")]
    [SerializeField] private InputActionAsset inputActions;

    [Header("Player References")]
    [SerializeField] private Camera playerCamera;

    [Header("Interaction Configuration")]
    [SerializeField] private float interactionRange = 2.5f;
    [SerializeField] private LayerMask interactionLayers = ~0;

    [Header("Interaction UI")]
    [SerializeField] private TMP_Text interactionPrompt;

    private InputAction interactAction;

    private IInteractable currentInteractable;

    private string currentPrompt = string.Empty;
    private bool promptVisible;

    private void Awake()
    {
        if (inputActions == null)
        {
            Debug.LogError(
                "INTERACTION: Input Actions no asignado.", this
            );

            enabled = false;
            return;
        }

        InputActionMap playerMap =
            inputActions.FindActionMap("Player", false);

        if (playerMap == null)
        {
            Debug.LogError(
                "INTERACTION: No se encontró el mapa Player.", this
            );

            enabled = false;
            return;
        }

        interactAction = playerMap.FindAction("Interact", false);

        if (interactAction == null)
        {
            Debug.LogError(
                "INTERACTION: No se encontró la acción Interact.", this
            );

            enabled = false;
            return;
        }

        if (playerCamera == null)
        {
            Debug.LogError(
                "INTERACTION: Player Camera no asignada.", this
            );

            enabled = false;
            return;
        }

        Debug.Log(
            "INTERACTION: Sistema inicializado.", this
        );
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

        HideInteractionPrompt();

        currentInteractable = null;
    }

    private void Update()
    {
        DetectInteractable();
    }

    // =========================================
    // DETECCIÓN DE OBJETOS
    // =========================================

    private void DetectInteractable()
    {
        IInteractable detectedInteractable = null;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionRange,
            interactionLayers,
            QueryTriggerInteraction.Ignore))
        {
            detectedInteractable =
                FindInteractable(hit.collider);

            if (detectedInteractable != null &&
                !detectedInteractable.CanInteract())
            {
                detectedInteractable = null;
            }
        }

        currentInteractable = detectedInteractable;

        if (currentInteractable != null)
        {
            ShowInteractionPrompt(
                currentInteractable.GetInteractionPrompt()
            );
        }
        else
        {
            HideInteractionPrompt();
        }
    }

    private IInteractable FindInteractable(Collider target)
    {
        MonoBehaviour[] components =
            target.GetComponentsInParent<MonoBehaviour>();

        foreach (MonoBehaviour component in components)
        {
            if (component is IInteractable interactable)
            {
                return interactable;
            }
        }

        return null;
    }

    // =========================================
    // INTERACCIÓN
    // =========================================

    private void OnInteract(InputAction.CallbackContext context)
    {
        if (!context.performed)
            return;

        DetectInteractable();

        if (currentInteractable == null)
            return;

        if (!currentInteractable.CanInteract())
            return;

        currentInteractable.Interact();

        Debug.Log(
            "INTERACTION: Objeto interactuado.", this
        );

        DetectInteractable();
    }

    // =========================================
    // INTERFAZ
    // =========================================

    private void ShowInteractionPrompt(string message)
    {
        if (interactionPrompt == null)
            return;

        if (string.IsNullOrEmpty(message))
        {
            HideInteractionPrompt();
            return;
        }

        if (!promptVisible || currentPrompt != message)
        {
            interactionPrompt.text = message;

            interactionPrompt.gameObject.SetActive(true);

            promptVisible = true;

            currentPrompt = message;
        }
    }

    private void HideInteractionPrompt()
    {
        if (interactionPrompt != null && promptVisible)
        {
            interactionPrompt.gameObject.SetActive(false);
        }

        promptVisible = false;
        currentPrompt = string.Empty;
    }

    // =========================================
    // CONSULTAS
    // =========================================

    public bool HasInteractableTarget()
    {
        return currentInteractable != null;
    }
}
