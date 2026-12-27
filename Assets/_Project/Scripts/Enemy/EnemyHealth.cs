using UnityEngine;

/// <summary>
/// Vida del enemigo. Cada disparo del jugador quita 2% de la vida.
/// Al llegar a 0 se reinicia el juego.
/// </summary>
public class EnemyHealth : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] private float vidaMaxima = 100f;
    [SerializeField] private float vidaActual = 100f;

    [Header("UI")]
    [SerializeField] private HealthBarUI barraVida;

    [Header("Incapacitación")]
    [SerializeField] private PulseTarget pulseTarget;

    private bool muerto = false;

    private void Start()
    {
        vidaActual = vidaMaxima;

        if (pulseTarget == null)
            pulseTarget = GetComponent<PulseTarget>();

        ActualizarUI();
    }

    /// <summary>
    /// Llamado por PulseDevice cuando el rayo impacta al enemigo.
    /// </summary>
    public void RecibirDisparoPulso()
    {
        if (muerto)
            return;

        float dano = vidaMaxima * 0.02f; // 2%
        vidaActual = Mathf.Max(0f, vidaActual - dano);
        ActualizarUI();

        Debug.Log($"[EnemyHealth] Impacto de pulso (-2%). Vida: {vidaActual:F1}/{vidaMaxima}");

        // Incapacita temporalmente al enemigo al recibir el pulso.
        if (pulseTarget != null)
            pulseTarget.OnPulseHit();

        if (vidaActual <= 0f)
        {
            muerto = true;
            Debug.Log("[EnemyHealth] Enemigo derrotado. Reiniciando juego...");
            GameManager.ReiniciarJuego();
        }
    }

    private void ActualizarUI()
    {
        if (barraVida != null)
            barraVida.ActualizarVida(vidaActual, vidaMaxima);
    }
}