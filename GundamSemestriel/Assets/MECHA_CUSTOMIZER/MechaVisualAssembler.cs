using System.Collections.Generic;
using UnityEngine;

public class MechaVisualAssembler : MonoBehaviour
{
    private static readonly int ColorAId = Shader.PropertyToID("_ColorA");
    private static readonly int ColorBId = Shader.PropertyToID("_ColorB");
    private static readonly int ColorCId = Shader.PropertyToID("_ColorC");
    private static readonly int ColorDId = Shader.PropertyToID("_ColorD");
    private static readonly int ColorEId = Shader.PropertyToID("_ColorE");
    private static readonly int ColorFId = Shader.PropertyToID("_ColorF");
    private static readonly int ColorGId = Shader.PropertyToID("_ColorG");
    private static readonly int ColorHId = Shader.PropertyToID("_ColorH");

    public Transform mainRootBone;

    private Dictionary<string, Transform> boneMap = new Dictionary<string, Transform>();
    private Dictionary<MechaPartType, GameObject> equippedVisuals = new Dictionary<MechaPartType, GameObject>();

    private MaterialPropertyBlock propertyBlock;
    private ColorPaletteData currentPalette;

    private void Awake()
    {
        BuildBoneMap();
    }

    private void BuildBoneMap()
    {
        boneMap.Clear();
        Transform[] allBones = mainRootBone.GetComponentsInChildren<Transform>(true);
        foreach (Transform bone in allBones)
        {
            if (!boneMap.ContainsKey(bone.name))
            {
                boneMap.Add(bone.name, bone);
            }
        }
    }

    public void UpdatePartVisual(MechaPartType partType, GameObject partPrefab)
    {
        if (equippedVisuals.TryGetValue(partType, out GameObject oldVisual) && oldVisual != null)
        {
            Destroy(oldVisual);
        }

        if (partPrefab == null)
        {
            equippedVisuals.Remove(partType);
            return;
        }

        GameObject tempInstance = Instantiate(partPrefab, transform);
        SkinnedMeshRenderer[] smrs = tempInstance.GetComponentsInChildren<SkinnedMeshRenderer>();

        if (smrs.Length == 0)
        {
            Destroy(tempInstance);
            return;
        }

        GameObject partContainer = new GameObject($"Part_{partType}");
        partContainer.transform.SetParent(transform, false);

        foreach (SkinnedMeshRenderer smr in smrs)
        {
            RemapBones(smr);
            smr.transform.SetParent(partContainer.transform, false);
        }

        Destroy(tempInstance);

        equippedVisuals[partType] = partContainer;

        // Réapplique automatiquement la palette active sur la nouvelle pièce équipée
        if (currentPalette != null)
        {
            ApplyPaletteToPart(partContainer, currentPalette);
        }
    }

    /// <summary>
    /// Applique une palette de couleurs sur toutes les parties actuellement affichées (torse + membres).
    /// Passer null réinitialise les surcharges du MaterialPropertyBlock.
    /// </summary>
    public void ApplyColorPalette(ColorPaletteData palette)
    {
        currentPalette = palette;

        foreach (GameObject partContainer in equippedVisuals.Values)
        {
            if (partContainer == null) continue;
            ApplyPaletteToPart(partContainer, palette);
        }
    }

    private void ApplyPaletteToPart(GameObject partContainer, ColorPaletteData palette)
    {
        Renderer[] renderers = partContainer.GetComponentsInChildren<Renderer>(true);

        if (palette == null)
        {
            foreach (Renderer r in renderers)
            {
                r.SetPropertyBlock(null);
            }
            return;
        }

        propertyBlock ??= new MaterialPropertyBlock();

        foreach (Renderer r in renderers)
        {
            r.GetPropertyBlock(propertyBlock);

            propertyBlock.SetColor(ColorAId, palette.colorA);
            propertyBlock.SetColor(ColorBId, palette.colorB);
            propertyBlock.SetColor(ColorCId, palette.colorC);
            propertyBlock.SetColor(ColorDId, palette.colorD);
            propertyBlock.SetColor(ColorEId, palette.colorE);
            propertyBlock.SetColor(ColorFId, palette.colorF);
            propertyBlock.SetColor(ColorGId, palette.colorG);
            propertyBlock.SetColor(ColorHId, palette.colorH);

            r.SetPropertyBlock(propertyBlock);
        }
    }

    private void RemapBones(SkinnedMeshRenderer smr)
    {
        Transform[] newBones = new Transform[smr.bones.Length];

        for (int i = 0; i < smr.bones.Length; i++)
        {
            if (smr.bones[i] == null) continue;

            string boneName = smr.bones[i].name;
            if (boneMap.TryGetValue(boneName, out Transform targetBone))
            {
                newBones[i] = targetBone;
            }
        }

        smr.bones = newBones;
        smr.rootBone = mainRootBone;
    }
}