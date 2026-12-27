using System;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// =====================================================================
/// THE LAST SIGNAL
/// SCRIPT: EnemyPatrol (IA + Legacy Animation mejorado)
/// =====================================================================
/// - Patrulla: Walking_Scan_with_Sudden_Look_Back
/// - Giro: Walk_Turn_Left_with_Weapon
/// - Persigue al jugador: Running
/// - Ataca: Triple_Combo_Attack (3 golpes, 10% vida por golpe)
/// - Recibe pulso: EnemyHealth (2% vida) + PulseTarget (incapacitación)
/// =====================================================================
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyPatrol : MonoBehaviour
{
    private enum EstadoIA
    {
        Patrullando,
        Persiguiendo,
        Atacando,
        Incapacitado
    }

    [Header("Configuración de Paseo")]
    [SerializeField, Min(1f)] private float distanciaPaseo = 8f;
    [SerializeField, Min(0.5f)] private float distanciaMinimaDestino = 1f;
    [SerializeField, Min(0f)] private float tiempoEspera = 0.6f;
    [SerializeField, Range(1, 30)] private int maxIntentosDestino = 20;
    [SerializeField, Min(0f)] private float margenBordeNavMesh = 0.15f;

    [Header("Evasión de Atascos")]
    [SerializeField, Min(0.05f)] private float tiempoDeteccionAtasco = 0.35f;
    [SerializeField, Min(0.01f)] private float velocidadMinimaMovimiento = 0.25f;
    [SerializeField, Min(1f)] private float distanciaEvasion = 4f;
    [SerializeField, Range(45f, 170f)] private float anguloEvasion = 110f;

    [Header("Visión y Combate")]
    [SerializeField] private Transform jugador;
    [SerializeField, Min(1f)] private float rangoVision = 12f;
    [SerializeField, Range(20f, 360f)] private float anguloVision = 110f;
    [SerializeField] private float alturaOjos = 1.2f;
    [SerializeField] private LayerMask capasBloqueoVision = ~0;

    [SerializeField, Min(0.5f)] private float rangoAtaque = 2.2f;
    [Tooltip("Porcentaje de vida que quita cada golpe del combo (10 = 10%).")]
    [SerializeField, Range(1f, 100f)] private float porcentajeDanoPorGolpe = 10f;
    [SerializeField, Min(0f)] private float cooldownAtaque = 0.8f;
    [SerializeField, Min(0f)] private float margenGolpeAtaque = 0.7f;
    [SerializeField] private bool usarTresGolpesCombo = true;

    [Header("Configuración de Animación (Legacy)")]
    [SerializeField] private Animation animationLegacy;
    [SerializeField] private string nombreClipCaminar = "Walking_Scan_with_Sudden_Look_Back";
    [SerializeField] private string nombreClipPersecucion = "Running";
    [SerializeField] private string nombreClipGiro = "Walk_Turn_Left_with_Weapon";
    [SerializeField] private string nombreClipAtaque = "Triple_Combo_Attack";

    [SerializeField, Range(0.2f, 2.5f)] private float velocidadAnimacionCaminar = 1f;
    [SerializeField, Range(0.2f, 2.5f)] private float velocidadAnimacionPersecucion = 1f;
    [SerializeField, Min(0.1f)] private float velocidadAgenteReferencia = 3.5f;
    [SerializeField] private bool sincronizarAnimacionConVelocidad = true;
    [SerializeField] private float umbralVelocidadAnimacion = 0.15f;

    [Header("Giro")]
    [SerializeField, Range(15f, 120f)] private float anguloUmbralGiro = 40f;
    [SerializeField, Min(0.2f)] private float duracionMaximaGiro = 2f;
    [SerializeField, Min(0.5f)] private float cooldownGiro = 2.5f;
    [SerializeField, Min(0f)] private float velocidadTransicionAnimacion = 0.18f;

    [Header("Integración con Combate")]
    [SerializeField] private PulseTarget pulseTarget;

    [Header("Depuración")]
    [SerializeField] private bool mostrarLogs = true;

    private NavMeshAgent agent;
    private EstadoIA estadoActual = EstadoIA.Patrullando;

    private string clipCaminarReal;
    private string clipPersecucionReal;
    private string clipGiroReal;
    private string clipAtaqueReal;

    private bool tieneClipCaminar;
    private bool tieneClipPersecucion;
    private bool tieneClipGiro;
    private bool tieneClipAtaque;

    private string estadoAnimacionActual = "";

    private bool estaEsperando;
    private float temporizadorEspera;
    private bool estaIncapacitado;

    private float temporizadorAtasco;
    private int contadorEvasion;

    private float temporizadorGiroRestante;
    private float temporizadorCooldownGiro;
    private bool enGiro;

    private float temporizadorAtaque;
    private float temporizadorCooldownAtaque;
    private int golpesAplicados;
    private float duracionClipAtaque = 4.333f;
    private float duracionClipGiro = 2.2f;
    private float duracionAtaqueEfectiva = 4.333f;

    private Vector3 ultimaPosicionConocidaJugador;
    private bool tieneUltimaPosicionJugador;
    private float temporizadorActualizarRutaJugador;
    private float temporizadorReintentoNavMesh;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        if (pulseTarget == null)
            pulseTarget = GetComponent<PulseTarget>();
        if (pulseTarget == null)
            pulseTarget = GetComponentInParent<PulseTarget>();

        ResolverJugador();
        ConfigurarParametrosAgente();
        ConfigurarAnimacion();
        ConfigurarSkinnedMeshes();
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
            Debug.LogWarning("[EnemyPatrol] No está sobre NavMesh al iniciar. Se reintentará.", this);
        }
        else
        {
            IniciarBusquedaNuevoDestino(false);
        }
    }

    private void Update()
    {
        if (agent == null || !agent.isActiveAndEnabled)
            return;

        if (!agent.isOnNavMesh)
        {
            temporizadorReintentoNavMesh -= Time.deltaTime;
            if (temporizadorReintentoNavMesh <= 0f)
            {
                temporizadorReintentoNavMesh = 1f;
                AsegurarAgenteEnNavMesh();
            }
            return;
        }

        if (temporizadorCooldownAtaque > 0f)
            temporizadorCooldownAtaque -= Time.deltaTime;

        if (temporizadorCooldownGiro > 0f)
            temporizadorCooldownGiro -= Time.deltaTime;

        if (estaIncapacitado)
        {
            estadoActual = EstadoIA.Incapacitado;
            CongelarAnimacion();
            return;
        }

        if (jugador == null)
            ResolverJugador();

        bool veJugador = false;
        float distanciaJugador = float.MaxValue;

        if (jugador != null)
        {
            distanciaJugador = Vector3.Distance(transform.position, jugador.position);
            veJugador = PuedeVerJugador(distanciaJugador);

            if (veJugador)
            {
                ultimaPosicionConocidaJugador = jugador.position;
                tieneUltimaPosicionJugador = true;
            }
        }

        if (enGiro)
        {
            temporizadorGiroRestante -= Time.deltaTime;
            if (temporizadorGiroRestante <= 0f)
                enGiro = false;
        }

        if (estadoActual == EstadoIA.Atacando)
        {
            ProcesarAtaque(veJugador, distanciaJugador);
            return;
        }

        if (veJugador && distanciaJugador <= rangoAtaque)
        {
            if (temporizadorCooldownAtaque > 0f)
            {
                estadoActual = EstadoIA.Persiguiendo;
                agent.isStopped = true;
                MirarAlJugador();
                ActualizarAnimacionMovimiento(false);
                return;
            }

            IniciarEstadoAtaque();
            return;
        }

        if (veJugador)
        {
            estadoActual = EstadoIA.Persiguiendo;
            PerseguirJugador();
            ActualizarAnimacionMovimiento(true);
            DetectarGiroSiCorresponde();
            return;
        }

        estadoActual = EstadoIA.Patrullando;
        ActualizarPatrullaNoVeJugador();
        ActualizarAnimacionMovimiento(false);
        DetectarGiroSiCorresponde();
    }

    private void ResolverJugador()
    {
        if (jugador != null)
            return;

        GameObject goPlayer = null;
        try { goPlayer = GameObject.FindGameObjectWithTag("Player"); }
        catch (UnityException) { }

        if (goPlayer != null)
        {
            jugador = goPlayer.transform;
            return;
        }

        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc != null)
            jugador = pc.transform;
    }

    private bool PuedeVerJugador(float distancia)
    {
        if (jugador == null || distancia > rangoVision)
            return false;

        Vector3 origen = transform.position + Vector3.up * alturaOjos;
        Vector3 objetivo = jugador.position + Vector3.up * alturaOjos;
        Vector3 direccionAlJugador = objetivo - origen;
        float distanciaLinea = direccionAlJugador.magnitude;

        if (distanciaLinea < 0.001f)
            return true;

        Vector3 dirPlano = direccionAlJugador;
        dirPlano.y = 0f;

        if (anguloVision < 359.5f && dirPlano.sqrMagnitude > 0.0001f)
        {
            float angulo = Vector3.Angle(transform.forward, dirPlano.normalized);
            if (angulo > anguloVision * 0.5f)
                return false;
        }

        RaycastHit[] hits = Physics.RaycastAll(
            origen,
            direccionAlJugador.normalized,
            distanciaLinea,
            capasBloqueoVision,
            QueryTriggerInteraction.Ignore
        );

        if (hits == null || hits.Length == 0)
            return true;

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Transform t = hit.transform;
            if (t == transform || t.IsChildOf(transform))
                continue;
            if (t == jugador || t.IsChildOf(jugador))
                return true;
            return false;
        }

        return true;
    }

    private void PerseguirJugador()
    {
        if (jugador == null)
            return;

        agent.isStopped = false;
        estaEsperando = false;
        temporizadorEspera = 0f;

        temporizadorActualizarRutaJugador -= Time.deltaTime;
        if (temporizadorActualizarRutaJugador <= 0f)
        {
            temporizadorActualizarRutaJugador = 0.15f;
            agent.SetDestination(jugador.position);
        }
    }

    private void ActualizarPatrullaNoVeJugador()
    {
        if (tieneUltimaPosicionJugador)
        {
            agent.isStopped = false;

            if (!agent.pathPending &&
                (agent.pathStatus == NavMeshPathStatus.PathInvalid ||
                 (agent.pathStatus == NavMeshPathStatus.PathComplete &&
                  agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 0.4f))))
            {
                tieneUltimaPosicionJugador = false;
            }
            else
            {
                temporizadorActualizarRutaJugador -= Time.deltaTime;
                if (temporizadorActualizarRutaJugador <= 0f)
                {
                    temporizadorActualizarRutaJugador = 0.25f;
                    if (NavMesh.SamplePosition(ultimaPosicionConocidaJugador, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                    {
                        NavMeshPath p = new NavMeshPath();
                        if (NavMesh.CalculatePath(transform.position, hit.position, NavMesh.AllAreas, p) &&
                            p.status == NavMeshPathStatus.PathComplete)
                        {
                            agent.SetDestination(hit.position);
                            return;
                        }
                    }
                    tieneUltimaPosicionJugador = false;
                }
                else
                {
                    return;
                }
            }
        }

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
            IniciarBusquedaNuevoDestino(true);
            return;
        }

        Vector3 horizontalVelocity = agent.velocity;
        horizontalVelocity.y = 0f;
        float velocidadActual = horizontalVelocity.magnitude;

        if (!agent.pathPending && agent.hasPath &&
            agent.remainingDistance > Mathf.Max(agent.stoppingDistance, 0.35f))
        {
            if (velocidadActual < velocidadMinimaMovimiento)
            {
                temporizadorAtasco += Time.deltaTime;
                if (temporizadorAtasco >= tiempoDeteccionAtasco)
                {
                    temporizadorAtasco = 0f;
                    contadorEvasion++;
                    IniciarBusquedaNuevoDestino(true);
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
        }
    }

    private void IniciarEstadoAtaque()
    {
        if (!tieneClipAtaque)
        {
            Debug.LogError($"[EnemyPatrol] Falta el clip '{nombreClipAtaque}' en Animation.", this);
            estadoActual = EstadoIA.Persiguiendo;
            agent.isStopped = true;
            MirarAlJugador();
            return;
        }

        estadoActual = EstadoIA.Atacando;
        golpesAplicados = 0;
        temporizadorAtaque = 0f;
        duracionAtaqueEfectiva = Mathf.Max(0.5f, duracionClipAtaque);
        temporizadorCooldownAtaque = duracionAtaqueEfectiva + cooldownAtaque;

        agent.isStopped = true;

        ReproducirClip(clipAtaqueReal, false, velocidadTransicionAnimacion);
        estadoAnimacionActual = clipAtaqueReal;

        if (mostrarLogs)
            Debug.Log($"[EnemyPatrol] Iniciando Triple_Combo_Attack ({duracionAtaqueEfectiva:F2}s).", this);
    }

    private void ProcesarAtaque(bool veJugador, float distanciaJugador)
    {
        agent.isStopped = true;
        MirarAlJugador();

        temporizadorAtaque += Time.deltaTime;

        if (usarTresGolpesCombo)
        {
            float[] fracciones = { 0.25f, 0.50f, 0.75f };
            for (int i = 0; i < fracciones.Length; i++)
            {
                if (golpesAplicados <= i &&
                    temporizadorAtaque >= duracionAtaqueEfectiva * fracciones[i])
                {
                    golpesAplicados = i + 1;
                    AplicarDanoSiEstaEnRango(i + 1);
                }
            }
        }
        else
        {
            if (golpesAplicados == 0 && temporizadorAtaque >= duracionAtaqueEfectiva * 0.4f)
            {
                golpesAplicados = 1;
                AplicarDanoSiEstaEnRango(1);
            }
        }

        if (temporizadorAtaque >= duracionAtaqueEfectiva)
        {
            estadoAnimacionActual = "";
            estadoActual = EstadoIA.Patrullando;

            if (veJugador && temporizadorCooldownAtaque <= 0f)
                IniciarEstadoAtaque();
            else if (veJugador)
                estadoActual = EstadoIA.Persiguiendo;
            else
                IniciarBusquedaNuevoDestino(false);
        }
    }

    private void AplicarDanoSiEstaEnRango(int numeroGolpe)
    {
        if (jugador == null)
            return;

        float distanciaActual = Vector3.Distance(transform.position, jugador.position);

        if (distanciaActual <= rangoAtaque + margenGolpeAtaque)
        {
            PlayerHealth playerHealth = jugador.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.RecibirDanoPorcentaje(porcentajeDanoPorGolpe);
            }
            else
            {
                // Compatibilidad con scripts antiguos que usen SendMessage.
                jugador.SendMessage("TakeDamage", porcentajeDanoPorGolpe, SendMessageOptions.DontRequireReceiver);
            }

            if (mostrarLogs)
                Debug.Log($"[EnemyPatrol] Golpe {numeroGolpe} del combo aplicado (-{porcentajeDanoPorGolpe}%).", this);
        }
    }

    private void MirarAlJugador()
    {
        if (jugador == null)
            return;

        Vector3 dir = jugador.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f)
            return;

        Quaternion rotObjetivo = Quaternion.LookRotation(dir.normalized);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, rotObjetivo, 300f * Time.deltaTime);
    }

    private void DetectarGiroSiCorresponde()
    {
        if (!tieneClipGiro || enGiro || temporizadorCooldownGiro > 0f)
            return;

        if (estadoActual == EstadoIA.Atacando || estaIncapacitado)
            return;

        if (agent.velocity.sqrMagnitude < 0.05f)
            return;

        Vector3 dirMovimiento = agent.velocity;
        dirMovimiento.y = 0f;
        if (dirMovimiento.sqrMagnitude < 0.001f)
            return;

        float angulo = Vector3.Angle(transform.forward, dirMovimiento.normalized);
        if (angulo >= anguloUmbralGiro)
        {
            enGiro = true;
            temporizadorGiroRestante = Mathf.Min(duracionClipGiro, duracionMaximaGiro);
            temporizadorCooldownGiro = cooldownGiro;

            ReproducirClip(clipGiroReal, true, velocidadTransicionAnimacion);
            estadoAnimacionActual = clipGiroReal;
        }
    }

    private void IniciarBusquedaNuevoDestino(bool esEvasion)
    {
        agent.isStopped = false;
        temporizadorAtasco = 0f;

        if (BuscarPuntoNavMeshValido(out Vector3 destino, esEvasion))
        {
            agent.SetDestination(destino);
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
                float signo = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                float angulo = UnityEngine.Random.Range(45f, anguloEvasion) * signo;
                Vector3 dir = Quaternion.Euler(0f, angulo, 0f) * transform.forward;
                float dist = UnityEngine.Random.Range(distanciaEvasion, distanciaPaseo);
                candidato = transform.position + dir.normalized * dist;
            }
            else
            {
                Vector2 circulo = UnityEngine.Random.insideUnitCircle * distanciaPaseo;
                candidato = transform.position + new Vector3(circulo.x, 0f, circulo.y);
            }

            if (!NavMesh.SamplePosition(candidato, out NavMeshHit hit, distanciaPaseo, NavMesh.AllAreas))
                continue;

            float distancia = Vector3.Distance(transform.position, hit.position);
            float minima = esEvasion ? Mathf.Min(distanciaEvasion, distanciaMinimaDestino) : distanciaMinimaDestino;

            if (distancia < minima)
                continue;

            if (margenBordeNavMesh > 0f &&
                NavMesh.FindClosestEdge(hit.position, out NavMeshHit edgeHit, NavMesh.AllAreas))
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
                return true;
        }

        return false;
    }

    private void ConfigurarParametrosAgente()
    {
        agent.autoBraking = false;
        agent.updateRotation = true;

        if (agent.obstacleAvoidanceType == ObstacleAvoidanceType.NoObstacleAvoidance)
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;

        if (agent.stoppingDistance <= 0.05f)
            agent.stoppingDistance = 0.15f;
    }

    private void ConfigurarSkinnedMeshes()
    {
        // Evita que el personaje desaparezca por culling de bounds al animarse.
        SkinnedMeshRenderer[] renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (SkinnedMeshRenderer smr in renderers)
        {
            if (smr != null)
            {
                smr.updateWhenOffscreen = true;
            }
        }
    }

    private void ConfigurarAnimacion()
    {
        Animator anim = GetComponentInChildren<Animator>(true);
        if (anim != null)
            anim.enabled = false;

        if (animationLegacy == null)
            animationLegacy = GetComponentInChildren<Animation>(true);

        if (animationLegacy == null)
        {
            Debug.LogError("[EnemyPatrol] No se encontró componente Animation (Legacy).", this);
            return;
        }

        animationLegacy.enabled = true;
        animationLegacy.playAutomatically = false;
        animationLegacy.cullingType = AnimationCullingType.AlwaysAnimate;

        clipCaminarReal = ResolverClip(nombreClipCaminar);
        tieneClipCaminar = !string.IsNullOrEmpty(clipCaminarReal);

        clipPersecucionReal = ResolverClip(nombreClipPersecucion);
        tieneClipPersecucion = !string.IsNullOrEmpty(clipPersecucionReal);

        clipGiroReal = ResolverClip(nombreClipGiro);
        tieneClipGiro = !string.IsNullOrEmpty(clipGiroReal);

        clipAtaqueReal = ResolverClip(nombreClipAtaque);
        tieneClipAtaque = !string.IsNullOrEmpty(clipAtaqueReal);

        if (tieneClipCaminar)
            animationLegacy[clipCaminarReal].wrapMode = WrapMode.Loop;

        if (tieneClipPersecucion)
            animationLegacy[clipPersecucionReal].wrapMode = WrapMode.Loop;

        if (tieneClipGiro)
            animationLegacy[clipGiroReal].wrapMode = WrapMode.Loop;

        if (tieneClipAtaque)
        {
            animationLegacy[clipAtaqueReal].wrapMode = WrapMode.Once;
            AnimationClip clipAtaque = animationLegacy.GetClip(clipAtaqueReal);
            if (clipAtaque != null)
                duracionClipAtaque = Mathf.Max(0.5f, clipAtaque.length);
        }

        if (tieneClipGiro)
        {
            AnimationClip clipGiro = animationLegacy.GetClip(clipGiroReal);
            if (clipGiro != null)
                duracionClipGiro = Mathf.Max(0.2f, clipGiro.length);
        }
    }

    private string ResolverClip(string nombreBuscado)
    {
        if (string.IsNullOrWhiteSpace(nombreBuscado) || animationLegacy == null)
            return null;

        nombreBuscado = nombreBuscado.Trim();
        if (animationLegacy.GetClip(nombreBuscado) != null)
            return nombreBuscado;

        return null;
    }

    private void ReproducirClip(string nombreClip, bool loop, float fade)
    {
        if (animationLegacy == null || string.IsNullOrEmpty(nombreClip))
            return;

        AnimationState estado = animationLegacy[nombreClip];
        if (estado == null)
            return;

        estado.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
        estado.speed = 1f;

        animationLegacy.CrossFade(nombreClip, fade);
    }

    private void ActualizarAnimacionMovimiento(bool persiguiendo)
    {
        if (animationLegacy == null)
            return;

        if (enGiro && tieneClipGiro)
        {
            if (estadoAnimacionActual != clipGiroReal)
            {
                ReproducirClip(clipGiroReal, true, velocidadTransicionAnimacion);
                estadoAnimacionActual = clipGiroReal;
            }
            return;
        }

        Vector3 horizontalVelocity = agent.velocity;
        horizontalVelocity.y = 0f;
        float velocidadReal = horizontalVelocity.magnitude;
        bool caminando = velocidadReal > umbralVelocidadAnimacion && !estaEsperando;

        if (caminando)
        {
            string clipObjetivo = (persiguiendo && tieneClipPersecucion)
                ? clipPersecucionReal
                : (tieneClipCaminar ? clipCaminarReal : null);

            if (clipObjetivo == null)
                return;

            if (estadoAnimacionActual != clipObjetivo)
            {
                ReproducirClip(clipObjetivo, true, velocidadTransicionAnimacion);
                estadoAnimacionActual = clipObjetivo;
            }

            AnimationState estado = animationLegacy[clipObjetivo];
            if (estado != null)
            {
                float factor = 1f;
                if (sincronizarAnimacionConVelocidad)
                    factor = agent.speed / Mathf.Max(0.1f, velocidadAgenteReferencia);

                float baseSpeed = persiguiendo ? velocidadAnimacionPersecucion : velocidadAnimacionCaminar;
                estado.speed = Mathf.Clamp(baseSpeed * factor, 0.2f, 2.5f);
            }
        }
        else if (tieneClipCaminar)
        {
            // En lugar de Stop() (que resetea la pose y hace parpadear/desaparecer),
            // mantenemos el clip de caminar con velocidad muy baja o 0.
            if (estadoAnimacionActual != clipCaminarReal)
            {
                ReproducirClip(clipCaminarReal, true, velocidadTransicionAnimacion);
                estadoAnimacionActual = clipCaminarReal;
            }

            AnimationState estado = animationLegacy[clipCaminarReal];
            if (estado != null)
                estado.speed = 0.05f;
        }
    }

    private void CongelarAnimacion()
    {
        if (animationLegacy == null || string.IsNullOrEmpty(estadoAnimacionActual))
            return;

        AnimationState estado = animationLegacy[estadoAnimacionActual];
        if (estado != null)
            estado.speed = 0f;
    }

    private void OnIncapacitationChanged(bool isIncapacitated)
    {
        estaIncapacitado = isIncapacitated;

        if (agent == null || !agent.isOnNavMesh)
            return;

        if (estaIncapacitado)
        {
            estadoActual = EstadoIA.Incapacitado;
            enGiro = false;
            agent.isStopped = true;
            CongelarAnimacion();
        }
        else
        {
            estadoActual = EstadoIA.Patrullando;
            agent.isStopped = false;
            estaEsperando = false;
            temporizadorEspera = 0f;
            temporizadorAtasco = 0f;
            IniciarBusquedaNuevoDestino(false);
        }
    }
}