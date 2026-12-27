using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Reinicia la escena actual cuando el jugador o el enemigo llegan a 0% de vida.
/// </summary>
public class GameManager : MonoBehaviour
{
    private static bool reinicioEnProceso = false;

    public static void ReiniciarJuego()
    {
        if (reinicioEnProceso)
            return;

        reinicioEnProceso = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        // Se vuelve a permitir un nuevo reinicio cuando la escena cargue de nuevo.
        // Usamos InvokeRepeating estático sencillo o reiniciamos con un MonoBehaviour.
        GameObject runner = new GameObject("GameManager_RestartReset");
        DontDestroyOnLoad(runner);
        runner.AddComponent<ResetReinicioFlag>();
    }
}

public class ResetReinicioFlag : MonoBehaviour
{
    private void Start()
    {
        // Al iniciar la nueva escena, limpiamos el flag y nos destruimos.
        GameManagerReinicioHelper.ResetFlag();
        Destroy(gameObject);
    }
}

public static class GameManagerReinicioHelper
{
    public static void ResetFlag()
    {
        // Usamos reflexión simple para mantener encapsulado el flag estático.
        var campo = typeof(GameManager).GetField(
            "reinicioEnProceso",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static
        );
        if (campo != null)
            campo.SetValue(null, false);
    }
}