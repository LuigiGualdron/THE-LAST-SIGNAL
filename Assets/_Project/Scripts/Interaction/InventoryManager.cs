
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// FASE 01 - SISTEMA DE INVENTARIO
///
/// Administra los objetos recogidos por el jugador.
/// Conserva sus identificadores, nombres, categorías
/// y reglas de consumo.
///
/// Notifica los cambios mediante eventos para actualizar
/// automáticamente el HUD sin consultar cada fotograma.
/// THE LAST SIGNAL - Unity 6
/// </summary>

[Serializable]
public class InventoryItemData
{
    [SerializeField] private string itemID;
    [SerializeField] private string displayName;
    [SerializeField] private string category;
    [SerializeField] private bool consumable;

    public string ItemID => itemID;
    public string DisplayName => displayName;
    public string Category => category;
    public bool Consumable => consumable;

    public InventoryItemData(
        string id,
        string name,
        string itemCategory,
        bool isConsumable)
    {
        itemID = id;
        displayName = name;
        category = itemCategory;
        consumable = isConsumable;
    }
}

public class InventoryManager : MonoBehaviour
{
    // =========================================
    // 01. CONFIGURACIÓN
    // =========================================

    [Header("01. Configuración del inventario")]

    [Tooltip("Activar mensajes de diagnóstico en Console.")]
    [SerializeField] private bool enableDebugLogs = true;

    // =========================================
    // 02. DATOS DEL INVENTARIO
    // =========================================

    private readonly List<InventoryItemData> items =
        new List<InventoryItemData>();

    private readonly Dictionary<string, InventoryItemData> itemLookup =
        new Dictionary<string, InventoryItemData>();

    // =========================================
    // 03. EVENTOS
    // =========================================

    /// <summary>
    /// Se ejecuta cuando cambia el contenido del inventario.
    /// </summary>
    public event Action OnInventoryChanged;

    /// <summary>
    /// Se ejecuta cuando se recoge un objeto.
    /// </summary>
    public event Action<InventoryItemData> OnItemAdded;

    /// <summary>
    /// Se ejecuta cuando se elimina un objeto.
    /// </summary>
    public event Action<InventoryItemData> OnItemRemoved;

    // =========================================
    // 04. AGREGAR OBJETOS
    // =========================================

    /// <summary>
    /// Agrega un objeto utilizando solamente su ID.
    /// Conserva compatibilidad con llamadas anteriores.
    /// </summary>
    public bool AddItem(string itemID)
    {
        return AddItem(
            itemID,
            itemID,
            "GENERAL",
            false
        );
    }

    /// <summary>
    /// Agrega un objeto con sus datos completos.
    /// No permite duplicar identificadores.
    /// </summary>
    public bool AddItem(
        string itemID,
        string displayName,
        string category,
        bool consumable)
    {
        string id = NormalizeID(itemID);

        if (string.IsNullOrEmpty(id))
        {
            LogWarning("Identificador de objeto vacío.");
            return false;
        }

        if (itemLookup.ContainsKey(id))
        {
            LogMessage("El objeto ya existe: " + id);
            return false;
        }

        InventoryItemData newItem = new InventoryItemData(
            id,
            string.IsNullOrWhiteSpace(displayName)
                ? id : displayName.Trim(),
            string.IsNullOrWhiteSpace(category)
                ? "GENERAL" : category.Trim().ToUpperInvariant(),
            consumable
        );

        items.Add(newItem);
        itemLookup.Add(id, newItem);

        LogMessage("OBJETO AGREGADO: " + id);

        OnItemAdded?.Invoke(newItem);
        OnInventoryChanged?.Invoke();

        return true;
    }

    // =========================================
    // 05. CONSULTAR OBJETOS
    // =========================================

    /// <summary>
    /// Comprueba si el jugador posee un objeto.
    /// </summary>
    public bool HasItem(string itemID)
    {
        string id = NormalizeID(itemID);

        return !string.IsNullOrEmpty(id) &&
               itemLookup.ContainsKey(id);
    }

    /// <summary>
    /// Devuelve los datos de un objeto específico.
    /// </summary>
    public InventoryItemData GetItem(string itemID)
    {
        string id = NormalizeID(itemID);

        if (string.IsNullOrEmpty(id))
            return null;

        itemLookup.TryGetValue(id, out InventoryItemData item);

        return item;
    }

    /// <summary>
    /// Devuelve todos los objetos en el orden de recogida.
    /// </summary>
    public IReadOnlyList<InventoryItemData> GetItems()
    {
        return items;
    }

    /// <summary>
    /// Devuelve la cantidad de objetos almacenados.
    /// </summary>
    public int GetItemCount()
    {
        return items.Count;
    }

    // =========================================
    // 06. ELIMINAR OBJETOS
    // =========================================

    /// <summary>
    /// Elimina un objeto por su identificador.
    /// Se utiliza para retiradas administrativas.
    /// </summary>
    public bool RemoveItem(string itemID)
    {
        return RemoveItemInternal(itemID);
    }

    /// <summary>
    /// Consume un objeto únicamente si está marcado
    /// como consumible.
    /// </summary>
    public bool ConsumeItem(string itemID)
    {
        InventoryItemData item = GetItem(itemID);

        if (item == null)
            return false;

        if (!item.Consumable)
        {
            LogWarning(
                "No se puede consumir una autorización permanente: "
                + item.ItemID
            );

            return false;
        }

        return RemoveItemInternal(itemID);
    }

    /// <summary>
    /// Ejecuta la eliminación y notifica al HUD.
    /// </summary>
    private bool RemoveItemInternal(string itemID)
    {
        string id = NormalizeID(itemID);

        if (string.IsNullOrEmpty(id))
            return false;

        if (!itemLookup.TryGetValue(
            id, out InventoryItemData item))
            return false;

        itemLookup.Remove(id);
        items.Remove(item);

        LogMessage("OBJETO RETIRADO: " + id);

        OnItemRemoved?.Invoke(item);
        OnInventoryChanged?.Invoke();

        return true;
    }

    // =========================================
    // 07. UTILIDADES
    // =========================================

    private string NormalizeID(string itemID)
    {
        if (string.IsNullOrWhiteSpace(itemID))
            return string.Empty;

        return itemID.Trim().ToUpperInvariant();
    }

    private void LogMessage(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log("[INVENTORY] " + message, this);
        }
    }

    private void LogWarning(string message)
    {
        Debug.LogWarning("[INVENTORY] " + message, this);
    }
}
