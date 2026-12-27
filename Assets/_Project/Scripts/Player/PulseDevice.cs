using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// =====================================================================
/// THE LAST SIGNAL
/// SCRIPT: PulseDevice
/// =====================================================================
/// RESPONSABILIDAD:
/// Controlar el dispositivo de pulso energético del jugador.
///
/// FUNCIONES PRINCIPALES:
/// 1. Gestionar la entrada de disparo mediante Unity Input System.
/// 2. Comprobar que el jugador tenga el arma equipada.
/// 3. Ejecutar un Raycast desde la cámara del jugador.
/// 4. Activar el efecto visual Muzzle Flash.
/// 5. Animar el prefab PF_LaserBeam desde POINT_Muzzle.
/// 6. Instanciar PF_ImpactEffect en la superficie alcanzada.
/// 7. Orientar y desvanecer la marca de quemadura.
/// 8. Gestionar el tiempo de espera entre disparos.
///
/// MOTOR: Unity 6
/// RENDER PIPELINE: URP
/// PROYECTO: THE LAST SIGNAL
/// =====================================================================
/// </summary>
public class PulseDevice : MonoBehaviour
{
    // =====================================================================
    // 01. CONFIGURACIÓN DEL INPUT SYSTEM
    // =====================================================================

    [Header("Input System")]

    [Tooltip("Asset de acciones del jugador. Debe contener el Action Map 'Player' y la acción 'Fire'.")]
    [SerializeField] private InputActionAsset inputActions;


    // =====================================================================
    // 02. CONFIGURACIÓN DEL PULSO
    // =====================================================================

    [Header("Pulse Configuration")]

    [Tooltip("Cámara principal del jugador. Determina el origen y dirección del Raycast.")]
    [SerializeField] private Camera playerCamera;

    [Tooltip("Distancia máxima que puede alcanzar el pulso, expresada en unidades de Unity.")]
    [SerializeField, Min(0.1f)] private float pulseRange = 12f;

    [Tooltip("Tiempo de espera entre disparos, expresado en segundos.")]
    [SerializeField, Min(0f)] private float cooldown = 2f;

    [Tooltip("Capas que pueden ser detectadas por el Raycast.")]
    [SerializeField] private LayerMask hitLayers = ~0;


    // =====================================================================
    // 03. REFERENCIAS DEL ARMA
    // =====================================================================

    [Header("Weapon References")]

    [Tooltip("GameObject correspondiente al arma equipada. Debe activarse al recoger el arma.")]
    [SerializeField] private GameObject heldWeapon;

    [Tooltip("Transform ubicado en la boca del arma. Será el origen visual del láser.")]
    [SerializeField] private Transform muzzlePoint;


    // =====================================================================
    // 04. EFECTO DE DESTELLO (MUZZLE FLASH)
    // =====================================================================

    [Header("Muzzle Flash")]

    [Tooltip("Particle System PS_MuzzleFlash ubicado en POINT_Muzzle.")]
    [SerializeField] private ParticleSystem muzzleFlash;

    // =====================================================================
    // 05. CONFIGURACIÓN DE AUDIO
    // =====================================================================

    [Header("Pulse Audio")]

    [Tooltip("AudioSource encargado de reproducir los sonidos del dispositivo.")]
    [SerializeField] private AudioSource pulseAudioSource;

    [Tooltip("Clip de sonido correspondiente al disparo energético.")]
    [SerializeField] private AudioClip laserShotClip;

    [Tooltip("Volumen del sonido del disparo.")]
    [SerializeField, Range(0f, 1f)]
    private float laserShotVolume = 0.8f;

    // =====================================================================
    // 06. CONFIGURACIÓN DEL RETROCESO (RECOIL)
    // =====================================================================

    [Header("Weapon Recoil")]

    [Tooltip("Transform GO_WeaponRecoil. Debe ser el padre directo de GO_HeldWeapon.")]
    [SerializeField] private Transform weaponRecoilRoot;

    [Tooltip("Distancia que retrocede el arma sobre su eje Z local, en metros.")]
    [SerializeField, Min(0f)] private float recoilDistance = 0.045f;

    [Tooltip("Ángulo de elevación del arma durante el retroceso, en grados.")]
    [SerializeField, Min(0f)] private float recoilAngle = 3.5f;

    [Tooltip("Duración del movimiento inicial hacia atrás, en segundos.")]
    [SerializeField, Min(0.01f)] private float recoilKickDuration = 0.06f;

    [Tooltip("Duración de la recuperación hasta la posición original, en segundos.")]
    [SerializeField, Min(0.01f)] private float recoilRecoveryDuration = 0.16f;


    // =====================================================================
    // 07. EFECTOS VISUALES DEL PULSO
    // =====================================================================

    [Header("Pulse Visual Effects")]

    [Tooltip("Prefab PF_LaserBeam. Debe contener el cilindro con su material cian.")]
    [SerializeField] private GameObject laserBeamPrefab;

    [Tooltip("Prefab PF_ImpactEffect. Debe contener PS_ImpactSparks y GO_BurnMark.")]
    [SerializeField] private GameObject impactEffectPrefab;

    [Tooltip("Tiempo que tarda el rayo visual en recorrer la distancia hasta el punto final.")]
    [SerializeField, Min(0.01f)] private float beamTravelDuration = 0.08f;

    [Tooltip("Tiempo adicional durante el cual el rayo completo permanece visible.")]
    [SerializeField, Min(0f)] private float beamHoldDuration = 0.04f;

    [Tooltip("Tiempo durante el cual permanece visible la marca de quemadura.")]
    [SerializeField, Min(0.1f)] private float burnMarkDuration = 5f;

    [Tooltip("Separación mínima entre la marca de quemadura y la superficie impactada.")]
    [SerializeField, Min(0f)] private float impactSurfaceOffset = 0.01f;


    // =====================================================================
    // 08. CONFIGURACIÓN DE DIAGNÓSTICO
    // =====================================================================

    [Header("Debug Configuration")]

    [Tooltip("Permite mostrar información de diagnóstico del disparo en la consola.")]
    [SerializeField] private bool enableDebugLogs = true;

    [Tooltip("Permite visualizar la dirección del Raycast mediante Debug.DrawRay.")]
    [SerializeField] private bool showDebugRay = true;


    // =====================================================================
    // 09. VARIABLES INTERNAS
    // =====================================================================

    // Acción del Input System que detecta la activación del disparo.
    private InputAction fireAction;

    // Indica si el dispositivo puede realizar un nuevo disparo.
    private bool canFire = true;

    // Controla si el componente superó las validaciones iniciales.
    private bool isInitialized = false;

    // Referencia a la corrutina que controla el cooldown.
    private Coroutine cooldownCoroutine;

    // Referencia a la corrutina de retroceso del arma.
    private Coroutine recoilCoroutine;

    // Pose local original del pivote de retroceso.
    private Vector3 recoilInitialLocalPosition;
    private Quaternion recoilInitialLocalRotation;

    // Indica si se pudo almacenar correctamente la pose inicial.
    private bool recoilPoseCached = false;


    // =====================================================================
    // 10. INICIALIZACIÓN Y VALIDACIÓN DE REFERENCIAS
    // =====================================================================

    /// <summary>
    /// Inicializa el dispositivo y obtiene la acción Fire del Action Map Player.
    /// </summary>
    private void Awake()
    {
        // 08.1. Validar el Input Actions Asset.
        if (inputActions == null)
        {
            Debug.LogError(
                "PULSE DEVICE: Input Actions no está asignado.",
                this
            );

            enabled = false;
            return;
        }

        // 08.2. Buscar el Action Map Player.
        InputActionMap playerMap =
            inputActions.FindActionMap("Player", false);

        if (playerMap == null)
        {
            Debug.LogError(
                "PULSE DEVICE: No existe el Action Map 'Player'.",
                this
            );

            enabled = false;
            return;
        }

        // 08.3. Buscar la acción Fire.
        fireAction = playerMap.FindAction("Fire", false);

        if (fireAction == null)
        {
            Debug.LogError(
                "PULSE DEVICE: No existe la acción 'Fire' en Player.",
                this
            );

            enabled = false;
            return;
        }

        // El dispositivo ha superado las validaciones iniciales.
        isInitialized = true;

        // Guardar la pose local del pivote para recuperar el arma sin deriva.
        CacheRecoilInitialPose();

        if (enableDebugLogs)
        {
            Debug.Log(
                "PULSE DEVICE: Inicialización completada.",
                this
            );
        }
    }


    // =====================================================================
    // 11. ACTIVACIÓN Y DESACTIVACIÓN DEL INPUT SYSTEM
    // =====================================================================

    /// <summary>
    /// Suscribe el evento de disparo y habilita la acción Fire.
    /// </summary>
    private void OnEnable()
    {
        if (!isInitialized || fireAction == null)
            return;

        fireAction.performed += OnFire;
        fireAction.Enable();
    }

    /// <summary>
    /// Retira las suscripciones y detiene el cooldown al deshabilitar el componente.
    /// Los objetos visuales temporales tienen su propia destrucción programada.
    /// </summary>
    private void OnDisable()
    {
        // 09.1. Limpiar Input System.
        if (fireAction != null)
        {
            fireAction.performed -= OnFire;
            fireAction.Disable();
        }

        // 09.2. Detener el cooldown.
        if (cooldownCoroutine != null)
        {
            StopCoroutine(cooldownCoroutine);
            cooldownCoroutine = null;
        }

        // 09.3. Detener el retroceso y restaurar la pose original del arma.
        if (recoilCoroutine != null)
        {
            StopCoroutine(recoilCoroutine);
            recoilCoroutine = null;
        }

        RestoreRecoilInitialPose();

        // Restablecer el estado del dispositivo.
        canFire = true;
    }


    // =====================================================================
    // 12. CONFIGURACIÓN INICIAL DE LOS EFECTOS VISUALES
    // =====================================================================

    /// <summary>
    /// Limpia el Muzzle Flash y valida las referencias visuales principales.
    /// </summary>
    private void Start()
    {
        // 10.1. Preparar el Muzzle Flash.
        if (muzzleFlash != null)
        {
            muzzleFlash.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
        else
        {
            Debug.LogWarning(
                "PULSE DEVICE: PS_MuzzleFlash no está asignado.",
                this
            );
        }

        // 10.2. Validar cámara.
        if (playerCamera == null)
        {
            Debug.LogError(
                "PULSE DEVICE: Player Camera no está asignada.",
                this
            );
        }

        // 10.3. Validar punto de origen visual.
        if (muzzlePoint == null)
        {
            Debug.LogWarning(
                "PULSE DEVICE: POINT_Muzzle no está asignado. " +
                "Se utilizará la posición del Muzzle Flash o de la cámara.",
                this
            );
        }

        // 10.4. Validar prefabs.
        if (laserBeamPrefab == null)
        {
            Debug.LogWarning(
                "PULSE DEVICE: PF_LaserBeam no está asignado.",
                this
            );
        }

        if (impactEffectPrefab == null)
        {
            Debug.LogWarning(
                "PULSE DEVICE: PF_ImpactEffect no está asignado.",
                this
            );
        }

        canFire = true;

        if (enableDebugLogs)
        {
            Debug.Log(
                "PULSE DEVICE: Sistema preparado.",
                this
            );
        }
    }


    // =====================================================================
    // 13. RECEPCIÓN DE LA ORDEN DE DISPARO
    // =====================================================================

    /// <summary>
    /// Se ejecuta cuando el jugador activa la acción Fire.
    /// Comprueba el estado del dispositivo y solicita el disparo.
    /// </summary>
    /// <param name="context">Contexto de entrada proporcionado por Input System.</param>
    private void OnFire(InputAction.CallbackContext context)
    {
        // 11.1. Comprobar inicialización.
        if (!isInitialized)
            return;

        // 11.2. Evitar disparos durante el cooldown.
        if (!canFire)
            return;

        // 11.3. Exigir una referencia válida al arma equipada.
        if (heldWeapon == null)
        {
            Debug.LogWarning(
                "PULSE: Held Weapon no está asignado.",
                this
            );

            return;
        }

        if (!heldWeapon.activeInHierarchy)
        {
            if (enableDebugLogs)
            {
                Debug.Log(
                    "PULSE: No weapon equipped.",
                    this
                );
            }

            return;
        }

        // 11.4. Ejecutar el disparo.
        FirePulse();
    }


    // =====================================================================
    // 14. EJECUCIÓN DEL DISPARO
    // =====================================================================

    /// <summary>
    /// Ejecuta el disparo, activa el destello, calcula el impacto
    /// mediante Raycast e inicia la representación visual del láser.
    /// </summary>
    private void FirePulse()
    {
        // 12.1. Validar cámara.
        if (playerCamera == null)
        {
            Debug.LogError(
                "PULSE: No se puede disparar. Player Camera no está asignada.",
                this
            );

            return;
        }

        // 12.2. Bloquear el dispositivo e iniciar el cooldown.
        canFire = false;

        if (cooldownCoroutine != null)
        {
            StopCoroutine(cooldownCoroutine);
        }

        cooldownCoroutine = StartCoroutine(CooldownRoutine());

        // 12.3. Obtener origen y dirección del Raycast.
        Vector3 rayOrigin = playerCamera.transform.position;
        Vector3 rayDirection = playerCamera.transform.forward;

        if (enableDebugLogs)
        {
            Debug.Log(
                "PULSE DIRECTION: " + rayDirection,
                this
            );
        }


        // 12.4. Activar el Muzzle Flash.
        ActivateMuzzleFlash();

        // 12.4.1. Reproducir sonido del disparo.
        PlayLaserShotSound();

        // 12.5. Ejecutar Raycast inmediatamente.
        Vector3 hitPoint =
            rayOrigin + rayDirection * pulseRange;

        bool hasHit = Physics.Raycast(
            rayOrigin,
            rayDirection,
            out RaycastHit hit,
            pulseRange,
            hitLayers,
            QueryTriggerInteraction.Ignore
        );

        if (hasHit)
        {
            hitPoint = hit.point;

            if (enableDebugLogs)
            {
                Debug.Log("PULSE HIT POINT: " + hit.point, this);
                Debug.Log("PULSE IMPACT: " + hit.collider.name, this);
            }
        }
        else if (enableDebugLogs)
        {
            Debug.Log(
                "PULSE: No surface detected within range.",
                this
            );
        }

        // 12.6. Mostrar dirección del Raycast.
        if (showDebugRay)
        {
            Debug.DrawRay(
                rayOrigin,
                rayDirection * pulseRange,
                Color.cyan,
                beamTravelDuration + beamHoldDuration
            );
        }

        // 12.7. Capturar la posición ORIGINAL de la boca del arma.
        // Esto ocurre antes de iniciar el retroceso.
        Vector3 visualOrigin = GetMuzzlePosition(rayOrigin);

        // 12.8. Iniciar el rayo visual desde la posición capturada.
        StartCoroutine(
            AnimateLaserBeam(
                visualOrigin,
                hitPoint,
                hasHit,
                hasHit ? hit : default
            )
        );

        // 12.9. Iniciar el retroceso después de registrar el disparo.
        StartWeaponRecoil();

    }


    // =====================================================================
    // 15. CONTROL DEL RETROCESO DEL ARMA
    // =====================================================================

    /// <summary>
    /// Almacena la posición y rotación locales originales del pivote de retroceso.
    /// </summary>
    private void CacheRecoilInitialPose()
    {
        if (weaponRecoilRoot == null)
        {
            Debug.LogWarning(
                "PULSE DEVICE: GO_WeaponRecoil no está asignado. El recoil estará desactivado.",
                this
            );
            recoilPoseCached = false;
            return;
        }

        recoilInitialLocalPosition = weaponRecoilRoot.localPosition;
        recoilInitialLocalRotation = weaponRecoilRoot.localRotation;
        recoilPoseCached = true;
    }

    /// <summary>
    /// Inicia el retroceso y evita que una corrutina anterior deje el arma desplazada.
    /// </summary>
    private void StartWeaponRecoil()
    {
        if (weaponRecoilRoot == null || !recoilPoseCached)
            return;

        if (recoilCoroutine != null)
        {
            StopCoroutine(recoilCoroutine);
            recoilCoroutine = null;
        }

        RestoreRecoilInitialPose();
        recoilCoroutine = StartCoroutine(WeaponRecoilRoutine());
    }

    /// <summary>
    /// Ejecuta una fase corta de retroceso y una recuperación suave.
    /// </summary>
    private IEnumerator WeaponRecoilRoutine()
    {
        if (weaponRecoilRoot == null)
            yield break;

        Vector3 kickPosition = recoilInitialLocalPosition -
                               Vector3.forward * recoilDistance;

        // Una rotación X negativa eleva el eje Z local del arma.
        Quaternion kickRotation = recoilInitialLocalRotation *
                                  Quaternion.Euler(-recoilAngle, 0f, 0f);

        float kickDuration = Mathf.Max(recoilKickDuration, 0.01f);
        float recoveryDuration = Mathf.Max(recoilRecoveryDuration, 0.01f);
        float elapsed = 0f;

        // 14.1. Retroceso rápido.
        while (elapsed < kickDuration)
        {
            if (weaponRecoilRoot == null)
                yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / kickDuration);
            t = t * t * (3f - 2f * t);

            weaponRecoilRoot.localPosition = Vector3.Lerp(
                recoilInitialLocalPosition, kickPosition, t);
            weaponRecoilRoot.localRotation = Quaternion.Slerp(
                recoilInitialLocalRotation, kickRotation, t);

            yield return null;
        }

        weaponRecoilRoot.localPosition = kickPosition;
        weaponRecoilRoot.localRotation = kickRotation;

        // 14.2. Recuperación suave.
        elapsed = 0f;
        while (elapsed < recoveryDuration)
        {
            if (weaponRecoilRoot == null)
                yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / recoveryDuration);
            t = t * t * (3f - 2f * t);

            weaponRecoilRoot.localPosition = Vector3.Lerp(
                kickPosition, recoilInitialLocalPosition, t);
            weaponRecoilRoot.localRotation = Quaternion.Slerp(
                kickRotation, recoilInitialLocalRotation, t);

            yield return null;
        }

        // 14.3. Corregir cualquier desviación acumulada.
        RestoreRecoilInitialPose();
        recoilCoroutine = null;
    }

    /// <summary>
    /// Restaura la posición y rotación locales originales del pivote de recoil.
    /// </summary>
    private void RestoreRecoilInitialPose()
    {
        if (weaponRecoilRoot == null || !recoilPoseCached)
            return;

        weaponRecoilRoot.localPosition = recoilInitialLocalPosition;
        weaponRecoilRoot.localRotation = recoilInitialLocalRotation;
    }


    // =====================================================================
    // 16. OBTENER LA POSICIÓN DE LA BOCA DEL ARMA
    // =====================================================================

    /// <summary>
    /// Obtiene el origen visual del láser.
    /// Prioriza POINT_Muzzle y utiliza referencias alternativas si falta.
    /// </summary>
    /// <param name="cameraPosition">Posición de la cámara del jugador.</param>
    /// <returns>Posición mundial desde la que se dibujará el láser.</returns>
    private Vector3 GetMuzzlePosition(Vector3 cameraPosition)
    {
        if (muzzlePoint != null)
            return muzzlePoint.position;

        if (muzzleFlash != null)
            return muzzleFlash.transform.position;

        return cameraPosition;
    }


    // =====================================================================
    // 17. ACTIVACIÓN DEL MUZZLE FLASH
    // =====================================================================

    /// <summary>
    /// Reproduce el efecto de partículas del dispositivo.
    /// El Particle System debe estar ubicado correctamente en POINT_Muzzle.
    /// </summary>
    private void ActivateMuzzleFlash()
    {
        if (muzzleFlash == null)
        {
            if (enableDebugLogs)
            {
                Debug.LogWarning(
                    "MUZZLE FLASH: Particle System no asignado.",
                    this
                );
            }

            return;
        }

        if (!muzzleFlash.gameObject.activeInHierarchy)
        {
            Debug.LogWarning(
                "MUZZLE FLASH: El objeto PS_MuzzleFlash está inactivo.",
                this
            );

            return;
        }

        muzzleFlash.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        muzzleFlash.Play(true);

        if (enableDebugLogs)
        {
            Debug.Log(
                "MUZZLE FLASH: ACTIVATED",
                this
            );
        }
    }
        
        // =====================================================================
        // REPRODUCCIÓN DEL SONIDO DEL DISPARO
        // =====================================================================

        /// <summary>
        /// Reproduce el sonido del disparo energético.
        /// </summary>
        private void PlayLaserShotSound()
        {
            if (pulseAudioSource == null)
            {
                Debug.LogWarning(
                    "PULSE AUDIO: AudioSource no está asignado.",
                    this
                );

                return;
            }

            if (laserShotClip == null)
            {
                Debug.LogWarning(
                    "PULSE AUDIO: LaserShotClip no está asignado.",
                    this
                );

                return;
            }

            pulseAudioSource.PlayOneShot(
                laserShotClip,
                laserShotVolume
            );

            if (enableDebugLogs)
            {
                Debug.Log(
                    "PULSE AUDIO: LASER SHOT PLAYED.",
                    this
                );
            }
        }

    // =====================================================================
    // 18. ANIMACIÓN DEL RAYO ENERGÉTICO
    // =====================================================================

    /// <summary>
    /// Instancia y anima PF_LaserBeam desde POINT_Muzzle hasta el punto final.
    /// El cilindro de Unity tiene una altura base de dos unidades.
    /// </summary>
    /// <param name="origin">Posición inicial del rayo.</param>
    /// <param name="destination">Punto final del rayo.</param>
    /// <param name="hasHit">Indica si el Raycast detectó una superficie.</param>
    /// <param name="hit">Información del impacto detectado.</param>
    private IEnumerator AnimateLaserBeam(
        Vector3 origin,
        Vector3 destination,
        bool hasHit,
        RaycastHit hit)
    {
        if (laserBeamPrefab == null)
            yield break;

        Vector3 displacement = destination - origin;
        float totalDistance = displacement.magnitude;

        if (totalDistance <= 0.001f)
            yield break;

        Vector3 direction = displacement.normalized;

        // El cilindro estándar de Unity utiliza el eje Y como eje longitudinal.
        Quaternion beamRotation = Quaternion.FromToRotation(
            Vector3.up,
            direction
        );

        GameObject beam = Instantiate(
            laserBeamPrefab,
            origin,
            beamRotation
        );

        // Programa la destrucción aunque el componente se deshabilite
        // mientras la corrutina está en ejecución.
        float totalVisualLifetime =
            Mathf.Max(beamTravelDuration, 0.01f) +
            beamHoldDuration +
            0.1f;

        Destroy(beam, totalVisualLifetime);

        Vector3 prefabScale = laserBeamPrefab.transform.localScale;

        float elapsed = 0f;
        float safeDuration = Mathf.Max(beamTravelDuration, 0.01f);

        // 15.1. Animar el avance del extremo del rayo.
        while (elapsed < safeDuration)
        {
            if (beam == null)
                yield break;

            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / safeDuration);
            float currentDistance = totalDistance * progress;

            // El centro del cilindro debe quedar a mitad de su longitud.
            beam.transform.position =
                origin + direction * (currentDistance * 0.5f);

            // La altura de la malla Cylinder es dos unidades.
            beam.transform.localScale = new Vector3(
                prefabScale.x,
                Mathf.Max(0.001f, currentDistance * 0.5f),
                prefabScale.z
            );

            yield return null;
        }

        // 15.2. Ajustar el rayo a su longitud final.
        if (beam != null)
        {
            beam.transform.position =
                origin + direction * (totalDistance * 0.5f);

            beam.transform.localScale = new Vector3(
                prefabScale.x,
                totalDistance * 0.5f,
                prefabScale.z
            );
        }

        // 15.3. Mantener visible el rayo completo brevemente.
        if (beamHoldDuration > 0f)
            yield return new WaitForSeconds(beamHoldDuration);

        // 15.4. Crear el efecto de impacto después de completar el recorrido.
        if (hasHit)
        {
            SpawnImpactEffect(hit);
        }
    }


    // =====================================================================
    // 19. INSTANCIACIÓN DEL EFECTO DE IMPACTO
    // =====================================================================

    /// <summary>
    /// Instancia PF_ImpactEffect en la superficie alcanzada por el Raycast.
    /// Orienta el efecto según la normal de la superficie.
    /// </summary>
    /// <param name="hit">Información del impacto detectado.</param>
    private void SpawnImpactEffect(RaycastHit hit)
    {
        EnemyHealth enemyHealth = hit.collider.GetComponentInParent<EnemyHealth>();
        if (enemyHealth != null)
        {
            enemyHealth.RecibirDisparoPulso();
        }
        if (impactEffectPrefab == null)
        {
            Debug.LogWarning(
                "PULSE: PF_ImpactEffect no está asignado.",
                this
            );

            return;
        }

        // 16.1. Separar ligeramente el efecto de la superficie.
        Vector3 impactPosition =
            hit.point + hit.normal * impactSurfaceOffset;

        // 16.2. Orientar el eje Z local hacia la normal de la superficie.
        Quaternion impactRotation =
            Quaternion.LookRotation(hit.normal);

        GameObject impactInstance = Instantiate(
            impactEffectPrefab,
            impactPosition,
            impactRotation
        );

        // 16.3. Reproducir los sistemas de partículas incluidos en el prefab.
        ParticleSystem[] particleSystems =
            impactInstance.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem particles in particleSystems)
        {
            particles.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            particles.Play(true);
        }

        // 16.4. Buscar específicamente el Quad de la marca de quemadura.
        Transform burnMarkModel =
            FindChildByName(impactInstance.transform, "MODEL_BurnMark");

        if (burnMarkModel == null)
        {
            Debug.LogWarning(
                "PULSE: No se encontró MODEL_BurnMark dentro de PF_ImpactEffect.",
                impactInstance
            );

            Destroy(impactInstance, 2f);
            return;
        }

        Renderer burnMarkRenderer =
            burnMarkModel.GetComponent<Renderer>();

        if (burnMarkRenderer == null)
        {
            Debug.LogWarning(
                "PULSE: MODEL_BurnMark no tiene un Renderer.",
                burnMarkModel
            );

            Destroy(impactInstance, 2f);
            return;
        }

        // 16.5. Iniciar el desvanecimiento de la quemadura.
        StartCoroutine(
            FadeBurnMark(
                impactInstance,
                burnMarkRenderer,
                burnMarkDuration
            )
        );
    }


    // =====================================================================
    // 20. BÚSQUEDA DE OBJETOS DENTRO DEL PREFAB
    // =====================================================================

    /// <summary>
    /// Busca un descendiente por nombre dentro de una jerarquía.
    /// La búsqueda incluye objetos inactivos.
    /// </summary>
    /// <param name="root">Transform raíz desde el que comienza la búsqueda.</param>
    /// <param name="targetName">Nombre exacto del objeto que se desea encontrar.</param>
    /// <returns>Transform encontrado o null si no existe.</returns>
    private Transform FindChildByName(
        Transform root,
        string targetName)
    {
        if (root == null)
            return null;

        Transform[] children =
            root.GetComponentsInChildren<Transform>(true);

        foreach (Transform child in children)
        {
            if (child.name == targetName)
                return child;
        }

        return null;
    }


    // =====================================================================
    // 21. DESVANECIMIENTO DE LA MARCA DE QUEMADURA
    // =====================================================================

    /// <summary>
    /// Reduce progresivamente la transparencia del material de la quemadura.
    /// Destruye la instancia completa del efecto al finalizar.
    /// </summary>
    /// <param name="impactInstance">Instancia raíz del efecto de impacto.</param>
    /// <param name="burnMarkRenderer">Renderer del Quad de quemadura.</param>
    /// <param name="duration">Tiempo total de permanencia de la marca.</param>
    private IEnumerator FadeBurnMark(
        GameObject impactInstance,
        Renderer burnMarkRenderer,
        float duration)
    {
        if (impactInstance == null || burnMarkRenderer == null)
            yield break;

        // Acceder a material crea una instancia independiente para este impacto.
        // Así no se modifica el material compartido del proyecto.
        Material burnMaterial = burnMarkRenderer.material;

        if (burnMaterial == null)
        {
            Destroy(impactInstance, duration);
            yield break;
        }

        Color initialColor = burnMaterial.color;
        initialColor.a = 1f;
        burnMaterial.color = initialColor;

        float elapsed = 0f;
        float safeDuration = Mathf.Max(duration, 0.1f);

        // 18.1. Mantener y desvanecer la marca progresivamente.
        while (elapsed < safeDuration)
        {
            if (impactInstance == null || burnMaterial == null)
                yield break;

            elapsed += Time.deltaTime;

            float normalizedTime =
                Mathf.Clamp01(elapsed / safeDuration);

            float alpha = 1f - normalizedTime;

            Color currentColor = burnMaterial.color;
            currentColor.a = alpha;
            burnMaterial.color = currentColor;

            yield return null;
        }

        // 18.2. Destruir el efecto completo y liberar su material instanciado.
        if (impactInstance != null)
        {
            Destroy(impactInstance);
        }
    }


    // =====================================================================
    // 22. CONTROL DEL COOLDOWN
    // =====================================================================

    /// <summary>
    /// Controla el intervalo de espera entre disparos.
    /// Al finalizar, permite volver a utilizar el dispositivo.
    /// </summary>
    private IEnumerator CooldownRoutine()
    {
        yield return new WaitForSeconds(cooldown);

        canFire = true;
        cooldownCoroutine = null;

        if (enableDebugLogs)
        {
            Debug.Log(
                "PULSE: READY TO FIRE.",
                this
            );
        }
    }


    // =====================================================================
    // 23. MÉTODOS DE CONSULTA DEL ESTADO DEL DISPOSITIVO
    // =====================================================================

    /// <summary>
    /// Indica si el dispositivo está disponible para disparar.
    /// </summary>
    /// <returns>True si puede disparar; de lo contrario, false.</returns>
    public bool CanFire()
    {
        return canFire && isInitialized;
    }

    /// <summary>
    /// Devuelve el tiempo de espera configurado entre disparos.
    /// </summary>
    /// <returns>Duración del cooldown en segundos.</returns>
    public float GetCooldown()
    {
        return cooldown;
    }


    // =====================================================================
    // FIN DE PULSE DEVICE
    // THE LAST SIGNAL
    // =====================================================================
}
