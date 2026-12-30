
/// <summary>
/// Contrato común para todos los objetos
/// interactivos de THE LAST SIGNAL.
/// </summary>
public interface IInteractable
{
    /// <summary>
    /// Determina si el jugador puede interactuar.
    /// </summary>
    bool CanInteract();

    /// <summary>
    /// Devuelve el texto que mostrará la interfaz.
    /// </summary>
    string GetInteractionPrompt();

    /// <summary>
    /// Ejecuta la interacción correspondiente.
    /// </summary>
    void Interact();
}
