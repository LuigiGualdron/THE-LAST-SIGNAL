
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Gestiona el resaltado visual de objetos interactuables.
/// Utiliza una geometría secundaria para dibujar el Outline.
/// THE LAST SIGNAL - Unity 6 URP
/// </summary>
public class InteractableHighlight : MonoBehaviour
{
    [Header("Outline Material")]
    [SerializeField] private Material outlineMaterial;

    [Header("Outline Colors")]
    [SerializeField]
    private Color availableColor =
        new Color(0f, 1f, 1f, 1f);

    [SerializeField]
    private Color unavailableColor =
        new Color(1f, 0.05f, 0.05f, 1f);

    [Header("Outline Configuration")]
    [SerializeField, Range(0.001f, 0.05f)]
    private float outlineWidth = 0.012f;

    private readonly List<Renderer> outlineRenderers = new();
    private readonly List<GameObject> outlineObjects = new();

    private MaterialPropertyBlock propertyBlock;

    private bool initialized;
    private bool highlighted;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
        InitializeOutline();
        ClearHighlight();
    }

    private void InitializeOutline()
    {
        if (initialized)
            return;

        initialized = true;

        if (outlineMaterial == null)
        {
            Debug.LogWarning(
                "OUTLINE: Material no asignado en " + gameObject.name,
                this);

            return;
        }

        Renderer[] sourceRenderers =
            GetComponentsInChildren<Renderer>(true);

        foreach (Renderer source in sourceRenderers)
        {
            if (source is MeshRenderer meshRenderer)
            {
                CreateMeshOutline(meshRenderer);
            }
            else if (source is SkinnedMeshRenderer skinnedRenderer)
            {
                CreateSkinnedOutline(skinnedRenderer);
            }
        }
    }

    private void CreateMeshOutline(MeshRenderer source)
    {
        MeshFilter sourceFilter =
            source.GetComponent<MeshFilter>();

        if (sourceFilter == null ||
            sourceFilter.sharedMesh == null)
            return;

        GameObject outlineObject =
            new GameObject("Outline_" + source.name);

        outlineObject.layer = source.gameObject.layer;
        outlineObject.transform.SetParent(source.transform, false);

        MeshFilter outlineFilter =
            outlineObject.AddComponent<MeshFilter>();

        outlineFilter.sharedMesh = sourceFilter.sharedMesh;

        MeshRenderer outlineRenderer =
            outlineObject.AddComponent<MeshRenderer>();

        ConfigureRenderer(
            outlineRenderer,
            sourceFilter.sharedMesh.subMeshCount);

        outlineRenderers.Add(outlineRenderer);
        outlineObjects.Add(outlineObject);
    }

    private void CreateSkinnedOutline(
        SkinnedMeshRenderer source)
    {
        if (source.sharedMesh == null)
            return;

        GameObject outlineObject =
            new GameObject("Outline_" + source.name);

        outlineObject.layer = source.gameObject.layer;
        outlineObject.transform.SetParent(source.transform, false);

        SkinnedMeshRenderer outlineRenderer =
            outlineObject.AddComponent<SkinnedMeshRenderer>();

        outlineRenderer.sharedMesh = source.sharedMesh;
        outlineRenderer.bones = source.bones;
        outlineRenderer.rootBone = source.rootBone;
        outlineRenderer.localBounds = source.localBounds;
        outlineRenderer.quality = source.quality;
        outlineRenderer.updateWhenOffscreen =
            source.updateWhenOffscreen;

        ConfigureRenderer(
            outlineRenderer,
            source.sharedMesh.subMeshCount);

        outlineRenderers.Add(outlineRenderer);
        outlineObjects.Add(outlineObject);
    }

    private void ConfigureRenderer(
        Renderer outlineRenderer,
        int subMeshCount)
    {
        Material[] materials =
            new Material[Mathf.Max(1, subMeshCount)];

        for (int i = 0; i < materials.Length; i++)
        {
            materials[i] = outlineMaterial;
        }

        outlineRenderer.sharedMaterials = materials;

        outlineRenderer.shadowCastingMode =
            ShadowCastingMode.Off;

        outlineRenderer.receiveShadows = false;

        outlineRenderer.lightProbeUsage =
            LightProbeUsage.Off;

        outlineRenderer.reflectionProbeUsage =
            ReflectionProbeUsage.Off;

        outlineRenderer.motionVectorGenerationMode =
            MotionVectorGenerationMode.ForceNoMotion;
        outlineRenderer.allowOcclusionWhenDynamic = false;
        outlineRenderer.enabled = false;
    }

    public void ShowAvailable()
    {
        SetHighlight(availableColor);
    }

    public void ShowUnavailable()
    {
        SetHighlight(unavailableColor);
    }

    private void SetHighlight(Color color)
    {
        if (outlineRenderers.Count == 0)
            return;

        highlighted = true;

        foreach (Renderer outlineRenderer in outlineRenderers)
        {
            if (outlineRenderer == null)
                continue;

            outlineRenderer.GetPropertyBlock(propertyBlock);

            propertyBlock.SetColor("_OutlineColor", color);
            propertyBlock.SetFloat("_OutlineWidth", outlineWidth);

            outlineRenderer.SetPropertyBlock(propertyBlock);
            outlineRenderer.enabled = true;
        }
    }

    public void ClearHighlight()
    {
        highlighted = false;

        foreach (Renderer outlineRenderer in outlineRenderers)
        {
            if (outlineRenderer != null)
                outlineRenderer.enabled = false;
        }
    }

    private void OnDestroy()
    {
        foreach (GameObject outlineObject in outlineObjects)
        {
            if (outlineObject != null)
                Destroy(outlineObject);
        }

        outlineObjects.Clear();
        outlineRenderers.Clear();
    }
}
