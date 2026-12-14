
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controlador principal del jugador en primera persona (FPS).
///
/// Gestiona:
/// - Lectura de entradas mediante Unity Input System.
/// - Movimiento horizontal y vertical.
/// - Rotación de cámara mediante el mouse.
/// - Salto y aplicación de gravedad.
/// - Sprint.
/// - Movimiento agachado (Crouch).
/// - Transición de altura del Character Controller y cámara.
/// - Comprobación de espacio libre antes de levantarse.
///
/// Este componente debe estar asociado al objeto PLAYER_ROOT.
/// </summary>

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    // =========================================================
    // 01. INPUT SYSTEM
    // =========================================================

    [Header("Input System")]

    // Referencia al archivo IA_Player.
    // Contiene las acciones configuradas para controlar al jugador.
    [SerializeField] private InputActionAsset inputActions;


    // =========================================================
    // 02. CONFIGURACIÓN DE CÁMARA
    // =========================================================

    [Header("Camera")]

    // Transform del objeto CAMERA_PIVOT.
    // Permite controlar la rotación vertical y la altura de la cámara.
    [SerializeField] private Transform cameraPivot;

    // Sensibilidad del mouse.
    // Determina cuánto gira la cámara según el desplazamiento del mouse.
    [SerializeField] private float mouseSensitivity = 0.08f;

    // Ángulo mínimo de inclinación vertical de la cámara.
    [SerializeField] private float minPitch = -85f;

    // Ángulo máximo de inclinación vertical de la cámara.
    [SerializeField] private float maxPitch = 85f;


    // =========================================================
    // 03. CONFIGURACIÓN DE MOVIMIENTO
    // =========================================================

    [Header("Movement")]

    // Velocidad de desplazamiento normal del personaje.
    [SerializeField] private float walkSpeed = 4f;

    // Velocidad de desplazamiento cuando el jugador corre.
    [SerializeField] private float sprintSpeed = 7f;

    // Velocidad de desplazamiento mientras el jugador está agachado.
    [SerializeField] private float crouchSpeed = 2.2f;

    // Altura del salto expresada en unidades del mundo (metros).
    [SerializeField] private float jumpHeight = 1.2f;

    // Aceleración de la gravedad aplicada al personaje.
    // El valor negativo indica que actúa hacia abajo.
    [SerializeField] private float gravity = -20f;


    // =========================================================
    // 04. CONFIGURACIÓN DE AGACHARSE (CROUCH)
    // =========================================================

    [Header("Crouch")]

    // Altura del Character Controller cuando el jugador está de pie.
    [SerializeField] private float standingHeight = 1.8f;

    // Altura del Character Controller cuando el jugador está agachado.
    [SerializeField] private float crouchingHeight = 1.1f;

    // Altura de la cámara respecto al jugador cuando está de pie.
    [SerializeField] private float standingCameraHeight = 1.6f;

    // Altura de la cámara respecto al jugador cuando está agachado.
    [SerializeField] private float crouchingCameraHeight = 1.0f;

    // Velocidad de transición entre las posiciones de pie y agachado.
    // Controla la suavidad del cambio de altura.
    [SerializeField] private float crouchTransitionSpeed = 6f;


    // =========================================================
    // 05. REFERENCIAS INTERNAS
    // =========================================================

    // Referencia al componente Character Controller.
    // Administra las colisiones y el desplazamiento del personaje.
    private CharacterController characterController;


    // Referencias a las acciones individuales del Input System.
    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction jumpAction;
    private InputAction sprintAction;
    private InputAction crouchAction;


    // =========================================================
    // 06. VARIABLES DE ESTADO
    // =========================================================

    // Valores de entrada recibidos desde el teclado y el mouse.
    // Vector2 permite almacenar dos componentes (X e Y).
    private Vector2 moveInput;
    private Vector2 lookInput;

    // Velocidad vertical del personaje.
    // Se utiliza para controlar el salto y la gravedad.
    private float verticalVelocity;

    // Ángulo vertical acumulado de la cámara.
    private float cameraPitch;

    // Altura actual de la cámara durante las transiciones de postura.
    private float currentCameraHeight;

    // Estado que indica si el jugador está agachado.
    private bool isCrouching;


    // =========================================================
    // 07. INICIALIZACIÓN
    // =========================================================

    private void Awake()
    {
        // Obtiene el Character Controller del mismo objeto.
        characterController = GetComponent<CharacterController>();

        // Busca el Action Map llamado Player dentro de IA_Player.
        InputActionMap playerMap =
            inputActions.FindActionMap("Player", true);

        // Obtiene las acciones individuales configuradas en IA_Player.
        moveAction = playerMap.FindAction("Move", true);
        lookAction = playerMap.FindAction("Look", true);
        jumpAction = playerMap.FindAction("Jump", true);
        sprintAction = playerMap.FindAction("Sprint", true);
        crouchAction = playerMap.FindAction("Crouch", true);

        // Inicializa la altura de la cámara en su posición normal.
        currentCameraHeight = standingCameraHeight;
    }


    // =========================================================
    // 08. ACTIVACIÓN DEL INPUT SYSTEM
    // =========================================================

    private void OnEnable()
    {
        // Habilita las acciones para recibir entradas del jugador.
        moveAction?.Enable();
        lookAction?.Enable();
        jumpAction?.Enable();
        sprintAction?.Enable();
        crouchAction?.Enable();
    }

    private void OnDisable()
    {
        // Deshabilita las acciones cuando el componente deja de estar activo.
        // El operador ?. evita ejecutar el método si la referencia es nula.
        moveAction?.Disable();
        lookAction?.Disable();
        jumpAction?.Disable();
        sprintAction?.Disable();
        crouchAction?.Disable();
    }


    // =========================================================
    // 09. CONFIGURACIÓN INICIAL DEL CURSOR
    // =========================================================

    private void Start()
    {
        // Bloquea el cursor dentro de la ventana del juego.
        // Esto permite controlar la cámara mediante el mouse.
        Cursor.lockState = CursorLockMode.Locked;

        // Oculta visualmente el cursor durante la partida.
        Cursor.visible = false;
    }


    // =========================================================
    // 10. BUCLE PRINCIPAL DE ACTUALIZACIÓN
    // =========================================================

    private void Update()
    {
        // Lee las entradas actuales del jugador.
        ReadInput();

        // Gestiona el estado y la altura del personaje al agacharse.
        HandleCrouch();

        // Actualiza la orientación y altura de la cámara.
        HandleCamera();

        // Procesa el desplazamiento, salto y gravedad.
        HandleMovement();
    }


    // =========================================================
    // 11. LECTURA DE ENTRADAS
    // =========================================================

    private void ReadInput()
    {
        // Obtiene el Vector2 correspondiente al movimiento WASD.
        moveInput = moveAction.ReadValue<Vector2>();

        // Obtiene el Vector2 correspondiente al movimiento del mouse.
        lookInput = lookAction.ReadValue<Vector2>();
    }


    // =========================================================
    // 12. CONTROL DE CÁMARA
    // =========================================================

    private void HandleCamera()
    {
        // -----------------------------------------------------
        // 01. LECTURA DEL MOVIMIENTO DEL MOUSE
        // -----------------------------------------------------

        // Calcula el desplazamiento horizontal del mouse.
        float mouseX = lookInput.x * mouseSensitivity;

        // Calcula el desplazamiento vertical del mouse.
        float mouseY = lookInput.y * mouseSensitivity;


        // -----------------------------------------------------
        // 02. ROTACIÓN HORIZONTAL DEL JUGADOR (YAW)
        // -----------------------------------------------------

        // Aplica la rotación horizontal al objeto PLAYER_ROOT.
        // Esto permite girar al personaje hacia la izquierda
        // y hacia la derecha siguiendo el movimiento del mouse.
        transform.Rotate(
            Vector3.up * mouseX
        );


        // -----------------------------------------------------
        // 03. ROTACIÓN VERTICAL DE LA CÁMARA (PITCH)
        // -----------------------------------------------------

        // Acumula la rotación vertical.
        cameraPitch -= mouseY;

        // Limita la inclinación vertical de la cámara.
        cameraPitch = Mathf.Clamp(
            cameraPitch,
            minPitch,
            maxPitch
        );

        // Aplica la inclinación exclusivamente al CAMERA_PIVOT.
        cameraPivot.localRotation =
            Quaternion.Euler(cameraPitch, 0f, 0f);


        // -----------------------------------------------------
        // 04. TRANSICIÓN DE ALTURA DE LA CÁMARA
        // -----------------------------------------------------

        // Ajusta progresivamente la altura según la postura.
        currentCameraHeight = Mathf.MoveTowards(
            currentCameraHeight,
            isCrouching
                ? crouchingCameraHeight
                : standingCameraHeight,
            crouchTransitionSpeed * Time.deltaTime
        );

        // Conserva la posición local actual de la cámara.
        Vector3 cameraPosition = cameraPivot.localPosition;

        // Modifica únicamente la coordenada vertical.
        cameraPosition.y = currentCameraHeight;

        // Aplica la nueva posición.
        cameraPivot.localPosition = cameraPosition;
    }


    // =========================================================
    // 13. SISTEMA DE AGACHARSE (CROUCH)
    // =========================================================

    private void HandleCrouch()
    {
        // Comprueba si el jugador mantiene presionada la tecla de agacharse.
        bool crouchPressed = crouchAction.IsPressed();

        // Si la tecla está presionada, activa el estado de agachamiento.
        if (crouchPressed)
        {
            isCrouching = true;
        }

        // Si se suelta la tecla, comprueba si existe espacio para levantarse.
        else if (CanStandUp())
        {
            // Si no existen obstáculos, permite recuperar la postura normal.
            isCrouching = false;
        }

        // Determina la altura objetivo del Character Controller.
        float targetHeight = isCrouching
            ? crouchingHeight
            : standingHeight;

        // Modifica progresivamente la altura de la cápsula.
        // MoveTowards evita cambios instantáneos de tamaño.
        characterController.height = Mathf.MoveTowards(
            characterController.height,
            targetHeight,
            crouchTransitionSpeed * Time.deltaTime
        );

        // Obtiene el centro actual de la cápsula.
        Vector3 center = characterController.center;

        // Ajusta el centro vertical para mantener la base de la cápsula
        // alineada con el suelo mientras cambia su altura.
        center.y = characterController.height * 0.5f;

        // Aplica el nuevo centro al Character Controller.
        characterController.center = center;
    }


    // =========================================================
    // 14. COMPROBACIÓN DE ESPACIO PARA LEVANTARSE
    // =========================================================

    private bool CanStandUp()
    {
        // Reduce ligeramente el radio para evitar comprobaciones
        // demasiado ajustadas con las superficies cercanas.
        float radius = characterController.radius - 0.02f;

        // Calcula el punto inferior de la cápsula de comprobación.
        // Se toma como referencia la posición global del jugador.
        Vector3 bottom = transform.position +
            Vector3.up * radius;

        // Calcula el punto superior de la cápsula correspondiente
        // a la altura completa del personaje.
        Vector3 top = transform.position +
            Vector3.up * (standingHeight - radius);

        // Comprueba si existen colliders dentro del volumen ocupado
        // por la cápsula que tendría el personaje al levantarse.
        Collider[] hits = Physics.OverlapCapsule(
            bottom,
            top,
            radius,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        // Recorre todos los colliders detectados.
        foreach (Collider hit in hits)
        {
            // Ignora el propio Character Controller y los colliders
            // que pertenezcan a la jerarquía del jugador.
            if (hit != characterController &&
                !hit.transform.IsChildOf(transform))
            {
                // Si encuentra un obstáculo, impide levantarse.
                return false;
            }
        }

        // Si no encuentra obstáculos, permite recuperar la postura normal.
        return true;
    }


    // =========================================================
    // 15. MOVIMIENTO, SALTO Y GRAVEDAD
    // =========================================================

    private void HandleMovement()
    {
        // Comprueba si el Character Controller está tocando el suelo.
        bool isGrounded = characterController.isGrounded;

        // Si el jugador está en el suelo y su velocidad vertical
        // es negativa, mantiene una pequeña velocidad descendente.
        // Esto ayuda a conservar el contacto con la superficie.
        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        // Permite saltar únicamente cuando:
        // 1. El personaje está en el suelo.
        // 2. No está agachado.
        // 3. Se acaba de presionar la acción Jump.
        if (isGrounded && !isCrouching &&
            jumpAction.WasPressedThisFrame())
        {
            // Calcula la velocidad inicial necesaria para alcanzar
            // la altura de salto configurada.
            // Se utiliza la ecuación física: v = sqrt(2 * g * h).
            verticalVelocity =
                Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        // Aplica la aceleración de la gravedad en cada actualización.
        // Time.deltaTime hace que el cálculo sea independiente
        // de la velocidad de fotogramas.
        verticalVelocity += gravity * Time.deltaTime;


        // =====================================================
        // 16. SELECCIÓN DE VELOCIDAD
        // =====================================================

        float currentSpeed;

        // Prioridad 1: si está agachado, utiliza la velocidad reducida.
        if (isCrouching)
        {
            currentSpeed = crouchSpeed;
        }

        // Prioridad 2: si mantiene presionado Sprint, corre.
        else if (sprintAction.IsPressed())
        {
            currentSpeed = sprintSpeed;
        }

        // Prioridad 3: si no cumple las condiciones anteriores,
        // utiliza la velocidad normal de desplazamiento.
        else
        {
            currentSpeed = walkSpeed;
        }


        // =====================================================
        // 17. CÁLCULO DEL MOVIMIENTO HORIZONTAL
        // =====================================================

        // Convierte la entrada del teclado en desplazamiento relativo
        // a la orientación actual del personaje.
        //
        // transform.right: dirección lateral.
        // transform.forward: dirección frontal.
        Vector3 movement =
            transform.right * moveInput.x +
            transform.forward * moveInput.y;

        // Limita la magnitud del vector a 1.
        // Evita que el movimiento diagonal sea más rápido
        // que el movimiento frontal o lateral.
        movement = Vector3.ClampMagnitude(movement, 1f);


        // =====================================================
        // 18. VELOCIDAD FINAL Y DESPLAZAMIENTO
        // =====================================================

        // Combina el movimiento horizontal con la velocidad vertical.
        Vector3 velocity =
            movement * currentSpeed +
            Vector3.up * verticalVelocity;

        // Ejecuta el desplazamiento del personaje mediante
        // Character Controller.
        //
        // Time.deltaTime permite calcular el desplazamiento
        // correspondiente al tiempo transcurrido entre fotogramas.
        characterController.Move(
            velocity * Time.deltaTime
        );
    }
}
