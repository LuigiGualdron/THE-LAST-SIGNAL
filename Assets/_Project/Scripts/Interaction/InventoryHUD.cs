
using System.Text;
using UnityEngine;
using TMPro;

/// <summary>
/// FASE 01 - HUD DE INVENTARIO
///
/// Muestra los objetos que posee el jugador
/// en el lateral izquierdo de la pantalla.
///
/// Se actualiza mediante eventos del InventoryManager.
/// THE LAST SIGNAL - Unity 6
/// </summary>

public class InventoryHUD : MonoBehaviour
{
    // =========================================
    // 01. REFERENCIAS
    // =========================================

    [Header("01. Referencias del inventario")]

    [Tooltip("Gestor central del inventario del jugador.")]
    [SerializeField] private InventoryManager inventoryManager;

    [Header("02. Interfaz visual")]

    [Tooltip("Texto que muestra el listado de objetos.")]
    [SerializeField] private TMP_Text inventoryListText;

    [Tooltip("Texto que muestra la cantidad de objetos.")]
    [SerializeField] private TMP_Text inventoryCountText;

    [Header("03. Configuración visual")]

    [Tooltip("Texto mostrado cuando el inventario está vacío.")]
    [SerializeField]
    private string emptyInventoryMessage =
        "NO ITEMS COLLECTED";

    [Tooltip("Mostrar la categoría de cada objeto.")]
    [SerializeField] private bool showItemCategory = true;

    [Tooltip("Mostrar la cantidad de objetos.")]
    [SerializeField] private bool showItemCount = true;

    // =========================================
    // 04. INICIALIZACIÓN
    // =========================================

    private void Awake()
    {
        if (inventoryManager == null)
        {
            Debug.LogError(
                "INVENTORY HUD: InventoryManager no asignado.",
                this
            );

            enabled = false;
            return;
        }

        if (inventoryListText == null)
        {
            Debug.LogError(
                "INVENTORY HUD: InventoryListText no asignado.",
                this
            );

            enabled = false;
            return;
        }
    }

    private void OnEnable()
    {
        if (inventoryManager == null)
            return;

        inventoryManager.OnInventoryChanged += RefreshInventory;

        RefreshInventory();
    }

    private void OnDisable()
    {
        if (inventoryManager != null)
        {
            inventoryManager.OnInventoryChanged -= RefreshInventory;
        }
    }

    // =========================================
    // 05. ACTUALIZAR INVENTARIO
    // =========================================

    /// <summary>
    /// Actualiza el listado visual según los objetos existentes.
    /// </summary>
    public void RefreshInventory()
    {
        if (inventoryManager == null ||
            inventoryListText == null)
            return;

        var items = inventoryManager.GetItems();

        StringBuilder inventoryText = new StringBuilder();

        if (items.Count == 0)
        {
            inventoryText.Append(emptyInventoryMessage);
        }
        else
        {
            foreach (InventoryItemData item in items)
            {
                inventoryText.Append(
                    "<color=#70DCEB>•</color> "
                );

                inventoryText.Append(
                    "<color=#FFFFFF>"
                );

                inventoryText.Append(item.DisplayName);

                inventoryText.Append("</color>");

                if (showItemCategory)
                {
                    inventoryText.Append("\n");

                    inventoryText.Append(
                        "<size=10><color=#8CA5B5>"
                    );

                    inventoryText.Append(item.Category);

                    inventoryText.Append(
                        "</color></size>"
                    );
                }

                inventoryText.Append("\n\n");
            }
        }

        inventoryListText.text = inventoryText.ToString();

        if (inventoryCountText != null && showItemCount)
        {
            inventoryCountText.text =
                "ITEMS: " + items.Count.ToString("00");
        }
    }
}
