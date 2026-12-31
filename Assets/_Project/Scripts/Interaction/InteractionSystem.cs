
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Sistema central de interacción del jugador.
/// Detecta objetos mediante Raycast y ejecuta
/// interacciones a través de IInteractable.
/// Integra Crosshair dinámico y Outline.
/// THE LAST SIGNAL - Unity 6 URP
/// </summary>
public class InteractionSystem : MonoBehaviour
{
    // =====================================================
    // INPUT SYSTEM
    // =====================================================

    [Header("Input System")]
    [SerializeField] private InputActionAsset inputActions;

    // =====================================================
    // PLAYER REFERENCES
    // =====================================================

    [Header("Player References")]
    [SerializeField] private Camera playerCamera;

    // =====================================================
    // INTERACTION CONFIGURATION
    // =====================================================

    [Header("Interaction Configuration")]
    [SerializeField] private float interactionRange = 2.5f;
    [SerializeField] private LayerMask interactionLayers = ~0;

    // =====================================================
    // INTERACTION UI
    // =====================================================

    [Header("Interaction UI")]
    [SerializeField] private TMP_Text interactionPrompt;
    [SerializeField] private CrosshairController crosshairController;

    // =====================================================
    // INTERNAL REFERENCES
    // =====================================================

    private InputAction interactAction;

    private IInteractable currentInteractable;
    private InteractableHighlight currentHighlight;

    private string currentPrompt = string.Empty;

    private bool promptVisible;
    private bool currentCanInteract;


    // =====================================================
    // INITIALIZATION
    // =====================================================

    private void Awake()
    {
        if (inputActions == null)
        {
            Debug.LogError(
                "INTERACTION: Input Actions no asignado.",
                this
            );

            enabled = false;
            return;
        }

        InputActionMap playerMap =
            inputActions.FindActionMap("Player", false);

        if (playerMap == null)
        {
            Debug.LogError(
                "INTERACTION: No se encontró el mapa Player.",
                this
            );

            enabled = false;
            return;
        }

        interactAction =
            playerMap.FindAction("Interact", false);

        if (interactAction == null)
        {
            Debug.LogError(
                "INTERACTION: No se encontró la acción Interact.",
                this
            );

            enabled = false;
            return;
        }

        if (playerCamera == null)
        {
            Debug.LogError(
                "INTERACTION: Player Camera no asignada.",
                this
            );

            enabled = false;
            return;
        }

        Debug.Log(
            "INTERACTION: Sistema inicializado.",
            this
        );
    }


    // =====================================================
    // ENABLE / DISABLE
    // =====================================================

    private void OnEnable()
    {
        if (interactAction == null)
            return;

        interactAction.performed += OnInteract;
        interactAction.Enable();
    }


    private void OnDisable()
    {
        if (interactAction != null)
        {
            interactAction.performed -= OnInteract;
            interactAction.Disable();
        }

        // Apagar Outline activo.
        if (currentHighlight != null)
        {
            currentHighlight.ClearHighlight();
            currentHighlight = null;
        }

        currentInteractable = null;
        currentCanInteract = false;

        HideInteractionPrompt();

        UpdateCrosshair(
            CrosshairController.CrosshairState.Normal
        );
    }


    // =====================================================
    // UPDATE
    // =====================================================

    private void Update()
    {
        DetectInteractable();
    }


    // =====================================================
    // DETECTION SYSTEM
    // =====================================================

    private void DetectInteractable()
    {
        IInteractable detectedInteractable = null;
        Collider detectedCollider = null;

        // Construir Raycast desde la cámara del jugador.
        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        // Detectar el primer objeto dentro del rango.
        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionRange,
            interactionLayers,
            QueryTriggerInteraction.Collide))
        {
            detectedCollider = hit.collider;

            detectedInteractable =
                FindInteractable(detectedCollider);
        }

        // -------------------------------------------------
        // LOCALIZAR COMPONENTE VISUAL OUTLINE
        // -------------------------------------------------

        InteractableHighlight detectedHighlight = null;

        if (detectedCollider != null &&
            detectedInteractable is MonoBehaviour targetBehaviour)
        {
            detectedHighlight = FindHighlight(
                detectedCollider,
                targetBehaviour
            );
        }

        // -------------------------------------------------
        // CAMBIO DE OBJETO DETECTADO
        // -------------------------------------------------

        if (currentHighlight != detectedHighlight)
        {
            // Apagar el Outline del objeto anterior.
            if (currentHighlight != null)
            {
                currentHighlight.ClearHighlight();
            }

            currentHighlight = detectedHighlight;
        }

        currentInteractable = detectedInteractable;
        currentCanInteract = false;

        // -------------------------------------------------
        // ACTUALIZAR OBJETO DETECTADO
        // -------------------------------------------------

        if (currentInteractable != null)
        {
            currentCanInteract =
                currentInteractable.CanInteract();

            // Actualizar Crosshair.
            UpdateCrosshair(
                currentCanInteract
                    ? CrosshairController.CrosshairState.Available
                    : CrosshairController.CrosshairState.Unavailable
            );

            // Actualizar Outline.
            if (currentHighlight != null)
            {
                if (currentCanInteract)
                {
                    currentHighlight.ShowAvailable();
                }
                else
                {
                    currentHighlight.ShowUnavailable();
                }
            }

            // Mostrar indicación contextual.
            ShowInteractionPrompt(
                currentInteractable.GetInteractionPrompt()
            );
        }
        else
        {
            // No hay objeto interactuable.
            UpdateCrosshair(
                CrosshairController.CrosshairState.Normal
            );

            HideInteractionPrompt();
        }
    }


    // =====================================================
    // FIND INTERACTABLE
    // =====================================================

    private IInteractable FindInteractable(Collider target)
    {
        if (target == null)
            return null;

        Transform current = target.transform;

        // Buscar en el objeto impactado,
        // sus padres y los hijos de cada nivel.
        while (current != null)
        {
            MonoBehaviour[] components =
                current.GetComponentsInChildren<MonoBehaviour>(true);

            foreach (MonoBehaviour component in components)
            {
                if (component is IInteractable interactable)
                {
                    return interactable;
                }
            }

            current = current.parent;
        }

        return null;
    }


    // =====================================================
    // FIND OUTLINE
    // =====================================================

    private InteractableHighlight FindHighlight(
        Collider target,
        MonoBehaviour interactable)
    {
        if (target == null || interactable == null)
            return null;

        Transform targetTransform = target.transform;
        Transform interactableTransform = interactable.transform;

        // Buscar el ancestro común más cercano que contenga
        // tanto el Collider impactado como el Interactable.
        Transform current = interactableTransform;

        while (current != null)
        {
            bool containsTarget =
                targetTransform == current ||
                targetTransform.IsChildOf(current);

            if (containsTarget)
            {
                // El Outline puede estar en un objeto hermano.
                return current.GetComponentInChildren<InteractableHighlight>(
                    true
                );
            }

            current = current.parent;
        }

        return null;
    }


    // =====================================================
    // INTERACTION EXECUTION
    // =====================================================

    private void OnInteract(
        InputAction.CallbackContext context)
    {
        if (!context.performed)
            return;

        // Actualizar detección antes de ejecutar.
        DetectInteractable();

        if (currentInteractable == null)
            return;

        if (!currentCanInteract)
            return;

        // Ejecutar interacción.
        currentInteractable.Interact();

        Debug.Log(
            "INTERACTION: Objeto interactuado.",
            this
        );

        // Actualizar inmediatamente los estados.
        DetectInteractable();
    }


    // =====================================================
    // CROSSHAIR
    // =====================================================

    private void UpdateCrosshair(
        CrosshairController.CrosshairState state)
    {
        if (crosshairController == null)
            return;

        crosshairController.SetState(state);
    }


    // =====================================================
    // INTERACTION PROMPT
    // =====================================================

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


    // =====================================================
    // PUBLIC QUERIES
    // =====================================================

    public bool HasInteractableTarget()
    {
        return currentInteractable != null;
    }


    public bool CanInteractWithTarget()
    {
        return currentCanInteract;
    }
}
