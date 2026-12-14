
using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// =====================================================================
/// THE LAST SIGNAL
/// SISTEMA DE COMBATE Y DEFENSA
/// =====================================================================
/// Nombre: PulseTarget
/// Versión: 1.0
/// Responsabilidad:
/// Gestionar la recepción de pulsos energéticos y controlar la
/// incapacitación temporal de los objetivos impactados.
///
/// IMPORTANTE:
/// Este componente no destruye al objetivo ni modifica directamente
/// su sistema de movimiento o inteligencia artificial.
///
/// Expone un estado y un evento para que los futuros sistemas de IA,
/// animación y audio puedan reaccionar a la incapacitación.
/// =====================================================================
/// </summary>

public class PulseTarget : MonoBehaviour
{
    // =================================================================
    // 01. CONFIGURACIÓN DE INCAPACITACIÓN
    // =================================================================

    [Header("Incapacitation Configuration")]

    [Tooltip("Tiempo durante el cual el objetivo permanece incapacitado.")]
    [SerializeField, Min(0.1f)]
    private float incapacitationDuration = 4f;

    [Tooltip("Impide recibir nuevos impactos mientras el objetivo está incapacitado.")]
    [SerializeField]
    private bool ignoreRepeatedHits = true;


    // =================================================================
    // 02. CONFIGURACIÓN DE DEPURACIÓN
    // =================================================================

    [Header("Debug Configuration")]

    [Tooltip("Activa los mensajes de diagnóstico en la consola.")]
    [SerializeField]
    private bool enableDebugLogs = true;


    // =================================================================
    // 03. ESTADO INTERNO
    // =================================================================

    // Indica si el objetivo se encuentra incapacitado.
    private bool isIncapacitated;

    // Referencia a la corrutina responsable de recuperar al objetivo.
    private Coroutine recoveryCoroutine;


    // =================================================================
    // 04. EVENTOS Y PROPIEDADES PÚBLICAS
    // =================================================================

    /// <summary>
    /// Evento que informa cuando cambia el estado de incapacitación.
    /// true: objetivo incapacitado.
    /// false: objetivo recuperado.
    ///
    /// Permitirá conectar posteriormente animaciones, audio e IA.
    /// </summary>
    public event Action<bool> IncapacitationChanged;

    /// <summary>
    /// Permite consultar desde otros componentes si el objetivo
    /// está actualmente incapacitado.
    /// </summary>
    public bool IsIncapacitated => isIncapacitated;


    // =================================================================
    // 05. RECEPCIÓN DEL PULSO
    // =================================================================

    /// <summary>
    /// Método público invocado cuando PulseDevice detecta un impacto.
    ///
    /// Debe conservar este nombre para mantener la compatibilidad
    /// con la llamada SendMessageUpwards("OnPulseHit").
    /// </summary>
    public void OnPulseHit()
    {
        // Evita procesar impactos repetidos durante la incapacitación.
        if (ignoreRepeatedHits && isIncapacitated)
        {
            if (enableDebugLogs)
            {
                Debug.Log(
                    "PULSE TARGET: Impacto ignorado. Objetivo incapacitado.",
                    this
                );
            }

            return;
        }

        // Si se permite recibir nuevos impactos, reinicia el tiempo.
        if (isIncapacitated && recoveryCoroutine != null)
        {
            StopCoroutine(recoveryCoroutine);
            recoveryCoroutine = null;
        }

        // Activa el estado de incapacitación.
        SetIncapacitated(true);

        // Inicia el proceso de recuperación.
        recoveryCoroutine = StartCoroutine(RecoveryRoutine());

        if (enableDebugLogs)
        {
            Debug.Log(
                "PULSE TARGET: Objetivo incapacitado durante " +
                incapacitationDuration + " segundos.",
                this
            );
        }
    }


    // =================================================================
    // 06. CONTROL DEL ESTADO DE INCAPACITACIÓN
    // =================================================================

    /// <summary>
    /// Actualiza el estado de incapacitación y notifica a los sistemas
    /// externos únicamente cuando existe un cambio real.
    /// </summary>
    /// <param name="state">Nuevo estado de incapacitación.</param>
    private void SetIncapacitated(bool state)
    {
        // Evita notificaciones duplicadas.
        if (isIncapacitated == state)
            return;

        // Actualiza el estado interno.
        isIncapacitated = state;

        // Notifica a los componentes suscritos.
        IncapacitationChanged?.Invoke(isIncapacitated);

        if (enableDebugLogs)
        {
            Debug.Log(
                "PULSE TARGET: Estado actualizado. Incapacitado = " +
                isIncapacitated,
                this
            );
        }
    }


    // =================================================================
    // 07. PROCESO DE RECUPERACIÓN
    // =================================================================

    /// <summary>
    /// Mantiene al objetivo incapacitado durante el tiempo configurado.
    /// Al finalizar, restaura su estado funcional.
    /// </summary>
    private IEnumerator RecoveryRoutine()
    {
        // Espera la duración establecida en el Inspector.
        yield return new WaitForSeconds(incapacitationDuration);

        // Restaura el estado del objetivo.
        SetIncapacitated(false);

        // Limpia la referencia de la corrutina.
        recoveryCoroutine = null;

        if (enableDebugLogs)
        {
            Debug.Log(
                "PULSE TARGET: Objetivo recuperado. Listo para actuar.",
                this
            );
        }
    }


    // =================================================================
    // 08. LIMPIEZA DEL COMPONENTE
    // =================================================================

    /// <summary>
    /// Detiene los procesos activos cuando el componente se deshabilita.
    /// Evita mantener una referencia a una corrutina interrumpida.
    /// </summary>
    private void OnDisable()
    {
        if (recoveryCoroutine != null)
        {
            StopCoroutine(recoveryCoroutine);
            recoveryCoroutine = null;
        }

        // Restablece el estado para evitar que el objetivo permanezca
        // marcado como incapacitado después de reactivarse.
        SetIncapacitated(false);
    }
}
