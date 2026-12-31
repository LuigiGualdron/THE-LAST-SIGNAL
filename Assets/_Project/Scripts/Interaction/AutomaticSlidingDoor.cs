
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Controlador de puerta automática deslizante.
/// Gestiona proximidad, interacción, movimiento,
/// audio electromecánico y autorización de acceso.
/// THE LAST SIGNAL - CUN
/// </summary>
public class AutomaticSlidingDoor : MonoBehaviour, IInteractable
{
    // =====================================================
    // 01. REFERENCIAS DE LA PUERTA
    // =====================================================

    [Header("01. Door References")]

    [Tooltip("Transform de la lámina móvil de la puerta.")]
    [SerializeField] private Transform doorPanel;


    // =====================================================
    // 02. CONFIGURACIÓN DE INTERACCIÓN
    // =====================================================

    [Header("02. Interaction")]

    [Tooltip("Tag asignado al jugador.")]
    [SerializeField] private string playerTag = "Player";

    [Tooltip("Texto visual de interacción.")]
    [SerializeField] private TMP_Text interactionPrompt;


    // =====================================================
    // 03. CONFIGURACIÓN DEL DESPLAZAMIENTO
    // =====================================================

    [Header("03. Sliding Configuration")]

    [Tooltip("Distancia de apertura en el eje X local.")]
    [SerializeField] private float openDistance = 1.35f;

    [Tooltip("Velocidad de desplazamiento de la puerta.")]
    [SerializeField, Min(0.1f)]
    private float movementSpeed = 5f;


    // =====================================================
    // 04. CONFIGURACIÓN DE AUDIO
    // =====================================================

    [Header("04. Audio Configuration")]

    [Tooltip("AudioSource asociado a la puerta.")]
    [SerializeField] private AudioSource doorAudioSource;

    [Tooltip("Sonido de apertura.")]
    [SerializeField] private AudioClip openSound;

    [Tooltip("Sonido de cierre.")]
    [SerializeField] private AudioClip closeSound;

    [Tooltip("Volumen de los sonidos.")]
    [SerializeField, Range(0f, 1f)]
    private float soundVolume = 0.8f;


    // =====================================================
    // 05. CONTROL DE ACCESO
    // =====================================================

    [Header("05. Access Control")]

    [Tooltip("Activado: acceso restringido. Desactivado: autorizado.")]
    [SerializeField] private bool isLocked = true;

    [Tooltip("Renderer de la luz indicadora del panel.")]
    [SerializeField] private Renderer accessStatusRenderer;

    [Tooltip("Luz que representa el estado de autorización.")]
    [SerializeField] private Light accessStatusLight;

    [Tooltip("Material verde de acceso autorizado.")]
    [SerializeField] private Material accessGreenMaterial;

    [Tooltip("Material rojo de acceso restringido.")]
    [SerializeField] private Material accessRedMaterial;


    // =====================================================
    // 06. DIAGNÓSTICO
    // =====================================================

    [Header("06. Debug Configuration")]

    [Tooltip("Permite probar el acceso con U y L.")]
    [SerializeField] private bool enableDebugKeys = false;

    [Tooltip("Muestra mensajes de diagnóstico.")]
    [SerializeField] private bool enableDebugLogs = true;


    // =====================================================
    // 07. VARIABLES INTERNAS
    // =====================================================

    private Vector3 closedPosition;
    private Vector3 openPosition;
    private Vector3 currentVelocity;

    private bool playerInRange;
    private bool isOpen;
    private bool isInitialized;
    private bool lastLockedState;

    private Material originalAccessMaterial;


    // =====================================================
    // 08. INICIALIZACIÓN
    // =====================================================

    private void Start()
    {
        if (doorPanel == null)
        {
            Debug.LogError(
                "DOOR: Door Panel no asignado.", this
            );

            enabled = false;
            return;
        }

        // Guardar posición inicial de la lámina.
        closedPosition = doorPanel.localPosition;

        // Calcular posición de apertura.
        openPosition =
            closedPosition + Vector3.left * openDistance;

        doorPanel.localPosition = closedPosition;

        // Ocultar indicador inicialmente.
        if (interactionPrompt != null)
        {
            interactionPrompt.gameObject.SetActive(false);
        }

        // Obtener AudioSource si no fue asignado.
        if (doorAudioSource == null)
        {
            doorAudioSource = GetComponent<AudioSource>();
        }

        if (doorAudioSource != null)
        {
            doorAudioSource.playOnAwake = false;
            doorAudioSource.loop = false;
        }

        // Guardar material original del indicador.
        if (accessStatusRenderer != null)
        {
            originalAccessMaterial =
                accessStatusRenderer.sharedMaterial;
        }

        isInitialized = true;

        // Forzar actualización visual inicial.
        lastLockedState = !isLocked;

        UpdateAccessPanel();

        LogMessage("DOOR: Sistema inicializado.");
    }


    // =====================================================
    // 09. ACTUALIZACIÓN DEL SISTEMA
    // =====================================================

    private void Update()
    {
        if (!isInitialized)
            return;

        // Detectar cambios de autorización.
        if (isLocked != lastLockedState)
        {
            UpdateAccessPanel();
        }

        // Diagnóstico temporal.
        if (enableDebugKeys &&
            Keyboard.current != null)
        {
            if (Keyboard.current.uKey.wasPressedThisFrame)
            {
                SetAccessLocked(false);
            }

            if (Keyboard.current.lKey.wasPressedThisFrame)
            {
                SetAccessLocked(true);
            }
        }

        
        // Calcular posición objetivo.
        Vector3 targetPosition = isOpen
            ? openPosition
            : closedPosition;

        // Desplazamiento suave.
        doorPanel.localPosition = Vector3.SmoothDamp(
            doorPanel.localPosition,
            targetPosition,
            ref currentVelocity,
            1f / movementSpeed
        );
    }


    // =====================================================
    // 10. DETECCIÓN DEL JUGADOR
    // =====================================================

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other))
            return;

        playerInRange = true;

        ShowInteractionPrompt(true);

        LogMessage("DOOR: Jugador dentro del área.");
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other))
            return;

        playerInRange = false;

        ShowInteractionPrompt(false);

        LogMessage("DOOR: Jugador fuera del área.");
    }

    /// <summary>
    /// Comprueba si el collider pertenece al jugador.
    /// </summary>
    private bool IsPlayer(Collider other)
    {
        return other.CompareTag(playerTag) ||
               other.transform.root.CompareTag(playerTag);
    }


    // =====================================================
    // 11. INDICADOR DE INTERACCIÓN
    // =====================================================

    private void ShowInteractionPrompt(bool visible)
    {
        if (interactionPrompt == null)
            return;

        if (visible)
        {
            UpdatePromptText();
        }

        interactionPrompt.gameObject.SetActive(visible);
    }

    private void UpdatePromptText()
    {
        if (interactionPrompt == null)
            return;

        interactionPrompt.text = isLocked
            ? "[ E ] ACCESO RESTRINGIDO"
            : "[ E ] INTERACTUAR";
    }


    // =====================================================
    // 12. APERTURA Y CIERRE DE LA PUERTA
    // =====================================================

    private void ToggleDoor()
    {
        // Impedir apertura sin autorización.
        if (isLocked)
        {
            LogMessage(
                "ACCESS DENIED: Autorización requerida."
            );

            return;
        }

        isOpen = !isOpen;

        PlayDoorSound();

        LogMessage(
            isOpen
                ? "DOOR: Abriendo puerta."
                : "DOOR: Cerrando puerta."
        );
    }


    // =====================================================
    // 13. REPRODUCCIÓN DE AUDIO
    // =====================================================

    private void PlayDoorSound()
    {
        if (doorAudioSource == null)
            return;

        AudioClip selectedClip = isOpen
            ? openSound
            : closeSound;

        if (selectedClip == null)
            return;

        doorAudioSource.PlayOneShot(
            selectedClip,
            soundVolume
        );
    }


    // =====================================================
    // 14. ACTUALIZACIÓN DEL PANEL DE ACCESO
    // =====================================================

    private void UpdateAccessPanel()
    {
        Color currentColor = isLocked
            ? Color.red
            : Color.green;

        Material currentMaterial = isLocked
            ? accessRedMaterial
            : accessGreenMaterial;

        // Actualizar material del indicador.
        if (accessStatusRenderer != null)
        {
            if (currentMaterial != null)
            {
                accessStatusRenderer.material =
                    currentMaterial;
            }
            else
            {
                Debug.LogWarning(
                    "ACCESS: Material " +
                    (isLocked ? "ROJO" : "VERDE") +
                    " sin asignar.",
                    this
                );
            }
        }

        // Actualizar luz.
        if (accessStatusLight != null)
        {
            accessStatusLight.color = currentColor;
            accessStatusLight.enabled = true;
        }

        // Actualizar texto.
        UpdatePromptText();

        // Registrar estado actualizado.
        lastLockedState = isLocked;

        LogMessage(
            isLocked
                ? "ACCESS PANEL: ROJO - RESTRINGIDO."
                : "ACCESS PANEL: VERDE - AUTORIZADO."
        );
    }

    // =====================================================
    // 14.5. INTEGRACIÓN CON INTERACTABLE
    // =====================================================

    public bool CanInteract()
    {
        return isInitialized && !isLocked;
    }

    public string GetInteractionPrompt()
    {
        return isLocked
            ? "[ E ] ACCESO RESTRINGIDO"
            : "[ E ] INTERACTUAR";
    }

    public void Interact()
    {
        if (!CanInteract())
            return;

        ToggleDoor();
    }

    // =====================================================
    // 15. MÉTODOS PÚBLICOS DE AUTORIZACIÓN
    // =====================================================

    /// <summary>
    /// Modifica el estado de autorización de la puerta.
    /// True = bloqueada.
    /// False = autorizada.
    /// </summary>
    public void SetAccessLocked(bool locked)
    {
        if (!isInitialized)
        {
            isLocked = locked;
            return;
        }

        isLocked = locked;

        // Si se bloquea mientras está abierta,
        // iniciar automáticamente el cierre.
        if (isLocked && isOpen)
        {
            isOpen = false;

            PlayDoorSound();
        }

        UpdateAccessPanel();

        LogMessage(
            isLocked
                ? "ACCESS: AUTORIZACIÓN RETIRADA."
                : "ACCESS: AUTORIZACIÓN CONCEDIDA."
        );
    }

    /// <summary>
    /// Consulta si la puerta está bloqueada.
    /// </summary>
    public bool IsLocked()
    {
        return isLocked;
    }

    /// <summary>
    /// Consulta si la puerta está abierta.
    /// </summary>
    public bool IsOpen()
    {
        return isOpen;
    }


    // =====================================================
    // 16. UTILIDADES DE DIAGNÓSTICO
    // =====================================================

    private void LogMessage(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log(message, this);
        }
    }

    // =====================================================
    // FIN AUTOMATIC SLIDING DOOR
    // THE LAST SIGNAL
    // =====================================================
}
