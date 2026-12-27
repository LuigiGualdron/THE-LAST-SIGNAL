using UnityEngine;

/// <summary>
/// Vida del jugador. Cada golpe del enemigo quita 10% de la vida.
/// Al llegar a 0 se reinicia el juego.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] private float vidaMaxima = 100f;
    [SerializeField] private float vidaActual = 100f;

    [Header("UI")]
    [SerializeField] private HealthBarUI barraVida;

    private bool muerto = false;

    private void Start()
    {
        vidaActual = vidaMaxima;
        ActualizarUI();
    }

    public void RecibirDanoPorcentaje(float porcentaje)
    {
        if (muerto)
            return;

        float dano = vidaMaxima * (porcentaje / 100f);
        RecibirDano(dano);
    }

    public void TakeDamage(float cantidad)
    {
        RecibirDano(cantidad);
    }

    public void RecibirDano(float cantidad)
    {
        if (muerto || cantidad <= 0f)
            return;

        vidaActual = Mathf.Max(0f, vidaActual - cantidad);
        ActualizarUI();

        Debug.Log($"[PlayerHealth] Vida restante: {vidaActual:F1}/{vidaMaxima}");

        if (vidaActual <= 0f)
        {
            muerto = true;
            Debug.Log("[PlayerHealth] Jugador sin vida. Reiniciando juego...");
            GameManager.ReiniciarJuego();
        }
    }

    private void ActualizarUI()
    {
        if (barraVida != null)
            barraVida.ActualizarVida(vidaActual, vidaMaxima);
    }
}