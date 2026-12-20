using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// =====================================================================
/// THE LAST SIGNAL
/// SCRIPT: EnemyPatrol (Legacy Animation + Velocidad Estable)
/// =====================================================================
/// - Patrulla sobre NavMesh sin quedarse atascado.
/// - Evita el efecto "lento/rápido": animación a velocidad fija mientras
///   camina y parada limpia cuando espera o está incapacitado.
/// - Integración con PulseTarget.
/// =====================================================================
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyPatrol : MonoBehaviour
{
    // =====================================================================
    // 01. CONFIGURACIÓN DE PASEO
    // =====================================================================

    [Header("Configuración de Paseo")]
    [SerializeField, Min(1f)] private float distanciaPaseo = 10f;
    [SerializeField, Min(0.5f)] private float distanciaMinimaDestino = 2f;
    [SerializeField, Min(0f)] private float tiempoEspera = 0.8f;
    [SerializeField, Range(1, 30)] private int maxIntentosDestino = 15;

    [Tooltip("Margen mínimo desde el destino hasta el borde del NavMesh/pared.")]
    [SerializeField, Min(0f)] private float margenBordeNavMesh = 0.6f;


    // =====================================================================
    // 02. EVASIÓN DE ATASCOS
    // =====================================================================

    [Header("Evasión de Atascos")]
    [SerializeField, Min(0.05f)] private float tiempoDeteccionAtasco = 0.35f;
    [SerializeField, Min(0.01f)] private float velocidadMinimaMovimiento = 0.25f;
    [SerializeField, Min(1f)] private float distanciaEvasion = 4f;
    [SerializeField, Range(45f, 170f)] private float anguloEvasion = 110f;


    // =====================================================================
    // 03. CONFIGURACIÓN DE ANIMACIÓN (LEGACY)
    // =====================================================================

    [Header("Configuración de Animación (Legacy)")]
    [Tooltip("Componente Animation del modelo. Si está vacío, se busca en los hijos.")]
    [SerializeField] private Animation animationLegacy;

    [Tooltip("Nombre exacto del clip de caminar dentro del componente Animation.")]
    [SerializeField] private string nombreClipCaminar = "Walking_Scan_with_Sudden_Look_Back";

    [Tooltip("Nombre opcional del clip de reposo/Idle. Si está vacío, se detiene la caminata al esperar.")]
    [SerializeField] private string nombreClipIdle = "";

    [Tooltip("Velocidad fija del clip de caminar. 1 = velocidad original del clip.")]
    [SerializeField, Range(0.2f, 2.5f)] private float velocidadAnimacionCaminar = 1f;

    [Tooltip("Si está activo, usa velocidad fija y evita que la animación acelere/frene en giros.")]
    [SerializeField] private bool usarVelocidadAnimacionFija = true;

    [Tooltip("Solo se usa si 'Usar Velocidad Animación Fija' está desactivado.")]
    [SerializeField, Range(0.5f, 1.5f)] private float velocidadMinimaEscalada = 0.75f;
    [SerializeField, Range(0.5f, 2f)] private float velocidadMaximaEscalada = 1.2f;

    [Tooltip("Velocidad mínima del agente para considerar que está caminando.")]
    [SerializeField] private float umbralVelocidadAnimacion = 0.15f;

    [Tooltip("Tiempo de mezcla (CrossFade) entre clips.")]
    [SerializeField, Min(0f)] private float velocidadTransicionAnimacion = 0.12f;


    // =====================================================================
    // 04. INTEGRACIÓN CON COMBATE
    // =====================================================================

    [Header("Integración con Combate (Opcional)")]
    [SerializeField] private PulseTarget pulseTarget;


    // =====================================================================
    // 05. DEPURACIÓN
    // =====================================================================

    [Header("Depuración")]
    [SerializeField] private bool mostrarLogs = true;


    // =====================================================================
    // 06. VARIABLES INTERNAS
    // =====================================================================

    private NavMeshAgent agent;

    private bool tieneClipCaminar;
    private bool tieneClipIdle;
    private string estadoAnimacionActual = "";
    private float multiplicadorVelocidadAnim = 1f;

    private bool estaEsperando;
    private float temporizadorEspera;
    private bool estaIncapacitado;

    private float temporizadorAtasco;
    private int contadorEvasion;


    // =====================================================================
    // 07. CICLO DE VIDA
    // =====================================================================

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        // Evita que un Rigidbody del prefab frene al NavMeshAgent.
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        if (pulseTarget == null)
            pulseTarget = GetComponentInParent<PulseTarget>();

        ConfigurarParametrosAgente();
        ConfigurarAnimacion();
    }

    private void OnEnable()
    {
        if (pulseTarget != null)
            pulseTarget.IncapacitationChanged += OnIncapacitationChanged;
    }

    private void OnDisable()
    {
        if (pulseTarget != null)
            pulseTarget.IncapacitationChanged -= OnIncapacitationChanged;
    }

    private void Start()
    {
        if (!AsegurarAgenteEnNavMesh())
        {
            enabled = false;
            return;
        }

        IniciarBusquedaNuevoDestino(false);
    }

    private void Update()
    {
        if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
            return;

        if (estaIncapacitado)
        {
            ActualizarAnimacion(false, true);
            return;
        }

        ActualizarAnimacion(!estaEsperando, false);

        if (estaEsperando)
        {
            temporizadorEspera += Time.deltaTime;
            if (temporizadorEspera >= tiempoEspera)
            {
                temporizadorEspera = 0f;
                estaEsperando = false;
                IniciarBusquedaNuevoDestino(false);
            }
            return;
        }

        if (!agent.pathPending &&
            (agent.pathStatus == NavMeshPathStatus.PathInvalid ||
             agent.pathStatus == NavMeshPathStatus.PathPartial))
        {
            if (mostrarLogs)
                Debug.Log("[EnemyPatrol] Ruta parcial/inválida. Buscando nueva dirección...", this);

            IniciarBusquedaNuevoDestino(true);
            return;
        }

        // Detección de atasco usando velocidad horizontal real.
        Vector3 horizontalVelocity = agent.velocity;
        horizontalVelocity.y = 0f;
        float velocidadActual = horizontalVelocity.magnitude;

        if (!agent.pathPending &&
            agent.hasPath &&
            agent.remainingDistance > Mathf.Max(agent.stoppingDistance, 0.35f))
        {
            if (velocidadActual < velocidadMinimaMovimiento)
            {
                temporizadorAtasco += Time.deltaTime;
                if (temporizadorAtasco >= tiempoDeteccionAtasco)
                {
                    temporizadorAtasco = 0f;
                    contadorEvasion++;

                    if (mostrarLogs)
                        Debug.Log("[EnemyPatrol] Obstáculo detectado. Cambiando de dirección.", this);

                    IniciarBusquedaNuevoDestino(true);
                    return;
                }
            }
            else
            {
                temporizadorAtasco = 0f;
                contadorEvasion = 0;
            }
        }

        if (!agent.pathPending &&
            agent.pathStatus == NavMeshPathStatus.PathComplete &&
            agent.hasPath &&
            agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 0.25f))
        {
            agent.isStopped = true;
            estaEsperando = true;
            temporizadorEspera = 0f;
            temporizadorAtasco = 0f;

            if (mostrarLogs)
                Debug.Log("[EnemyPatrol] Destino alcanzado. Esperando...", this);
        }
    }


    // =====================================================================
    // 08. CONFIGURACIÓN DEL NAVMESHAGENT
    // =====================================================================

    private void ConfigurarParametrosAgente()
    {
        agent.autoBraking = false;
        agent.updateRotation = true;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;

        if (agent.stoppingDistance <= 0.05f)
            agent.stoppingDistance = 0.15f;

        // Aceleración y giro más altos para que no se note frenada en curvas.
        if (agent.angularSpeed < 260f)
            agent.angularSpeed = 260f;

        if (agent.acceleration < 30f)
            agent.acceleration = 30f;

        // Evita frenadas automáticas por prioridad de evasión.
        agent.avoidancePriority = 40;
    }


    // =====================================================================
    // 09. BÚSQUEDA DE DESTINOS Y EVASIÓN
    // =====================================================================

    private void IniciarBusquedaNuevoDestino(bool esEvasion)
    {
        agent.isStopped = false;
        temporizadorAtasco = 0f;

        // Fuerza el reinicio limpio de la animación de caminar al arrancar.
        if (tieneClipCaminar)
        {
            AnimationState estado = animationLegacy[nombreClipCaminar];
            if (estado != null)
                estado.speed = velocidadAnimacionCaminar;
        }

        if (BuscarPuntoNavMeshValido(out Vector3 destino, esEvasion))
        {
            agent.SetDestination(destino);

            if (mostrarLogs)
                Debug.Log(
                    esEvasion
                        ? $"[EnemyPatrol] Evasión hacia: {destino}"
                        : $"[EnemyPatrol] Nuevo destino: {destino}",
                    this
                );
        }
        else
        {
            estaEsperando = true;
            temporizadorEspera = 0f;
        }
    }

    private bool BuscarPuntoNavMeshValido(out Vector3 destino, bool esEvasion)
    {
        destino = transform.position;

        for (int i = 0; i < maxIntentosDestino; i++)
        {
            Vector3 candidato;

            if (esEvasion)
            {
                float signo = Random.value < 0.5f ? -1f : 1f;
                float angulo = Random.Range(45f, anguloEvasion) * signo;
                Vector3 dir = Quaternion.Euler(0f, angulo, 0f) * transform.forward;
                float dist = Random.Range(distanciaEvasion, distanciaPaseo);
                candidato = transform.position + dir.normalized * dist;
            }
            else
            {
                Vector2 circulo = Random.insideUnitCircle * distanciaPaseo;
                candidato = transform.position + new Vector3(circulo.x, 0f, circulo.y);
            }

            if (!NavMesh.SamplePosition(candidato, out NavMeshHit hit, distanciaPaseo, NavMesh.AllAreas))
                continue;

            float distancia = Vector3.Distance(transform.position, hit.position);
            float minima = esEvasion ? Mathf.Min(distanciaEvasion, distanciaMinimaDestino) : distanciaMinimaDestino;

            if (distancia < minima)
                continue;

            if (NavMesh.FindClosestEdge(hit.position, out NavMeshHit edgeHit, NavMesh.AllAreas))
            {
                if (edgeHit.distance < margenBordeNavMesh)
                    continue;
            }

            NavMeshPath path = new NavMeshPath();
            if (NavMesh.CalculatePath(transform.position, hit.position, NavMesh.AllAreas, path) &&
                path.status == NavMeshPathStatus.PathComplete)
            {
                destino = hit.position;
                return true;
            }
        }

        return false;
    }

    private bool AsegurarAgenteEnNavMesh()
    {
        if (agent.isOnNavMesh)
            return true;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 10f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);

            if (agent.isOnNavMesh)
            {
                Debug.Log("[EnemyPatrol] Agente reubicado en el NavMesh con Warp.", this);
                return true;
            }
        }

        Debug.LogError(
            "[EnemyPatrol] El NavMeshAgent NO está sobre un NavMesh. " +
            "Hornea el NavMeshSurface y verifica que el enemigo esté sobre la zona azul.",
            this
        );

        return false;
    }


    // =====================================================================
    // 10. ANIMACIÓN LEGACY ESTABLE
    // =====================================================================

    private void ConfigurarAnimacion()
    {
        if (animationLegacy == null)
            animationLegacy = GetComponentInChildren<Animation>(true);

        if (animationLegacy == null)
        {
            Debug.LogWarning("[EnemyPatrol] No se encontró componente Animation (Legacy).", this);
            return;
        }

        animationLegacy.playAutomatically = false;

        AnimationClip clipCaminar = animationLegacy.GetClip(nombreClipCaminar);
        tieneClipCaminar = clipCaminar != null;

        if (tieneClipCaminar)
        {
            clipCaminar.wrapMode = WrapMode.Loop;
            multiplicadorVelocidadAnim = velocidadAnimacionCaminar;
        }
        else
        {
            string disponibles = "";
            foreach (AnimationState estado in animationLegacy)
                disponibles += estado.name + ", ";

            Debug.LogWarning(
                $"[EnemyPatrol] No se encontró el clip '{nombreClipCaminar}'. " +
                $"Disponibles: {disponibles}",
                this
            );
        }

        if (!string.IsNullOrEmpty(nombreClipIdle))
        {
            AnimationClip clipIdle = animationLegacy.GetClip(nombreClipIdle);
            tieneClipIdle = clipIdle != null;

            if (tieneClipIdle)
                clipIdle.wrapMode = WrapMode.Loop;
        }
    }

    private void ActualizarAnimacion(bool deberiaCaminar, bool forzarQuieto)
    {
        if (animationLegacy == null)
            return;

        Vector3 horizontalVelocity = agent.velocity;
        horizontalVelocity.y = 0f;
        float velocidadReal = horizontalVelocity.magnitude;

        bool caminando = !forzarQuieto &&
                         deberiaCaminar &&
                         velocidadReal > umbralVelocidadAnimacion;

        if (caminando && tieneClipCaminar)
        {
            if (estadoAnimacionActual != nombreClipCaminar)
            {
                animationLegacy.CrossFade(nombreClipCaminar, velocidadTransicionAnimacion);
                estadoAnimacionActual = nombreClipCaminar;
            }

            AnimationState estado = animationLegacy[nombreClipCaminar];
            if (estado != null)
            {
                if (usarVelocidadAnimacionFija)
                {
                    // Velocidad constante: nunca frena en giros ni acelera de golpe.
                    estado.speed = velocidadAnimacionCaminar;
                }
                else
                {
                    float velocidadBase = Mathf.Max(0.01f, agent.speed);
                    float objetivo = velocidadReal / velocidadBase;
                    objetivo = Mathf.Clamp(objetivo, velocidadMinimaEscalada, velocidadMaximaEscalada);

                    multiplicadorVelocidadAnim = Mathf.MoveTowards(
                        multiplicadorVelocidadAnim,
                        objetivo,
                        4f * Time.deltaTime
                    );

                    estado.speed = multiplicadorVelocidadAnim;
                }
            }
        }
        else
        {
            if (tieneClipIdle)
            {
                if (estadoAnimacionActual != nombreClipIdle)
                {
                    animationLegacy.CrossFade(nombreClipIdle, velocidadTransicionAnimacion);
                    estadoAnimacionActual = nombreClipIdle;
                }
            }
            else
            {
                // En lugar de arrastrar la velocidad del clip a 0.05,
                // detiene la reproducción de forma limpia cuando no debe caminar.
                if (animationLegacy.isPlaying && estadoAnimacionActual == nombreClipCaminar)
                    animationLegacy.Stop(nombreClipCaminar);

                estadoAnimacionActual = "";
            }
        }
    }


    // =====================================================================
    // 11. REACCIÓN AL PULSO
    // =====================================================================

    private void OnIncapacitationChanged(bool isIncapacitated)
    {
        estaIncapacitado = isIncapacitated;

        if (agent == null || !agent.isOnNavMesh)
            return;

        if (estaIncapacitado)
        {
            agent.isStopped = true;
            ActualizarAnimacion(false, true);
        }
        else
        {
            agent.isStopped = false;
            estaEsperando = false;
            temporizadorEspera = 0f;
            temporizadorAtasco = 0f;
            IniciarBusquedaNuevoDestino(false);
        }
    }
}
