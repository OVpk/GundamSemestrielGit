using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public enum MechaPartType
{
    Tete,
    Torse,
    BrasGauche,
    BrasDroit,
    JambeGauche,
    JambeDroite
}

[CreateAssetMenu(menuName = "Data/Mecha/Inventory")]
public class MechaInventory : ScriptableObject
{
    // --- Données d'origine (éditables dans l'Inspector, jamais modifiées en runtime) ---

    [Header("Torso (MechaBaseData)")]
    [SerializeField, FormerlySerializedAs("torses")]
    private List<MechaBaseData> initialTorses = new List<MechaBaseData>();

    [Header("Modules (ModuleData)")]
    [SerializeField, FormerlySerializedAs("tetes")]
    private List<ModuleData> initialTetes = new List<ModuleData>();

    [SerializeField, FormerlySerializedAs("brasGauches")]
    private List<ModuleData> initialBrasGauches = new List<ModuleData>();

    [SerializeField, FormerlySerializedAs("brasDroits")]
    private List<ModuleData> initialBrasDroits = new List<ModuleData>();

    [SerializeField, FormerlySerializedAs("jambesGauches")]
    private List<ModuleData> initialJambesGauches = new List<ModuleData>();

    [SerializeField, FormerlySerializedAs("jambesDroites")]
    private List<ModuleData> initialJambesDroites = new List<ModuleData>();

    [Header("Skills (SkillData)")]
    [SerializeField, FormerlySerializedAs("skills")]
    private List<SkillData> initialSkills = new List<SkillData>();

    [Header("Palettes (ColorPaletteData)")]
    [SerializeField, FormerlySerializedAs("palettes")]
    private List<ColorPaletteData> initialPalettes = new List<ColorPaletteData>();

    // --- Copies runtime (jamais sauvegardées sur l'asset) ---

    [NonSerialized] private List<MechaBaseData> runtimeTorses;
    [NonSerialized] private List<ModuleData> runtimeTetes;
    [NonSerialized] private List<ModuleData> runtimeBrasGauches;
    [NonSerialized] private List<ModuleData> runtimeBrasDroits;
    [NonSerialized] private List<ModuleData> runtimeJambesGauches;
    [NonSerialized] private List<ModuleData> runtimeJambesDroites;
    [NonSerialized] private List<SkillData> runtimeSkills;
    [NonSerialized] private List<ColorPaletteData> runtimePalettes;

    // --- Propriétés transparentes (mêmes noms qu'avant pour tes autres scripts) ---

    public List<MechaBaseData> torses
    {
        get => GetList(ref runtimeTorses, initialTorses);
        set => SetList(ref runtimeTorses, ref initialTorses, value);
    }

    public List<ModuleData> tetes
    {
        get => GetList(ref runtimeTetes, initialTetes);
        set => SetList(ref runtimeTetes, ref initialTetes, value);
    }

    public List<ModuleData> brasGauches
    {
        get => GetList(ref runtimeBrasGauches, initialBrasGauches);
        set => SetList(ref runtimeBrasGauches, ref initialBrasGauches, value);
    }

    public List<ModuleData> brasDroits
    {
        get => GetList(ref runtimeBrasDroits, initialBrasDroits);
        set => SetList(ref runtimeBrasDroits, ref initialBrasDroits, value);
    }

    public List<ModuleData> jambesGauches
    {
        get => GetList(ref runtimeJambesGauches, initialJambesGauches);
        set => SetList(ref runtimeJambesGauches, ref initialJambesGauches, value);
    }

    public List<ModuleData> jambesDroites
    {
        get => GetList(ref runtimeJambesDroites, initialJambesDroites);
        set => SetList(ref runtimeJambesDroites, ref initialJambesDroites, value);
    }

    public List<SkillData> skills
    {
        get => GetList(ref runtimeSkills, initialSkills);
        set => SetList(ref runtimeSkills, ref initialSkills, value);
    }

    public List<ColorPaletteData> palettes
    {
        get => GetList(ref runtimePalettes, initialPalettes);
        set => SetList(ref runtimePalettes, ref initialPalettes, value);
    }

    // --- Gestion automatique du runtime ---

    private List<T> GetList<T>(ref List<T> runtimeList, List<T> initialList)
    {
        if (!Application.isPlaying)
            return initialList;

        if (runtimeList == null)
            runtimeList = initialList != null ? new List<T>(initialList) : new List<T>();

        return runtimeList;
    }

    private void SetList<T>(ref List<T> runtimeList, ref List<T> initialList, List<T> value)
    {
        if (!Application.isPlaying)
            initialList = value;
        else
            runtimeList = value;
    }

    /// <summary>
    /// Réinitialise les données runtime aux valeurs initiales (utile pour une nouvelle partie en build).
    /// </summary>
    public void ResetRuntimeData()
    {
        runtimeTorses = null;
        runtimeTetes = null;
        runtimeBrasGauches = null;
        runtimeBrasDroits = null;
        runtimeJambesGauches = null;
        runtimeJambesDroites = null;
        runtimeSkills = null;
        runtimePalettes = null;
    }

#if UNITY_EDITOR
    private void OnEnable()
    {
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private void OnDisable()
    {
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
    }

    private void OnPlayModeStateChanged(UnityEditor.PlayModeStateChange state)
    {
        if (state == UnityEditor.PlayModeStateChange.ExitingEditMode ||
            state == UnityEditor.PlayModeStateChange.ExitingPlayMode)
        {
            ResetRuntimeData();
        }
    }
#endif

    // --- Tes méthodes existantes (utilisent désormais automatiquement les listes runtime) ---

    public List<SkillData> GetAvailableSkills(MechaTestProto mecha)
    {
        List<SkillData> available = new List<SkillData>();

        foreach (SkillData skill in skills)
        {
            if (skill != null)
                available.Add(skill);
        }

        if (mecha != null && mecha.EquippedSkills != null)
        {
            foreach (SkillData equipped in mecha.EquippedSkills)
            {
                if (equipped != null)
                    available.Remove(equipped);
            }
        }

        return available;
    }

    public List<SetData> GetOwnedSetsForPart(MechaPartType partType)
    {
        List<SetData> ownedSets = new List<SetData>();

        if (partType == MechaPartType.Torse)
        {
            foreach (var data in torses)
            {
                if (data != null && data.Set != null && !ownedSets.Contains(data.Set))
                    ownedSets.Add(data.Set);
            }
        }
        else
        {
            List<ModuleData> modules = GetModuleList(partType);
            foreach (var data in modules)
            {
                if (data != null && data.Set != null && !ownedSets.Contains(data.Set))
                    ownedSets.Add(data.Set);
            }
        }

        return ownedSets;
    }

    public List<ScriptableObject> GetItemsByPartAndSet(MechaPartType partType, SetData targetSet)
    {
        List<ScriptableObject> results = new List<ScriptableObject>();
        if (targetSet == null) return results;

        if (partType == MechaPartType.Torse)
        {
            foreach (var data in torses)
            {
                if (data != null && data.Set == targetSet)
                    results.Add(data);
            }
        }
        else
        {
            List<ModuleData> modules = GetModuleList(partType);
            foreach (var data in modules)
            {
                if (data != null && data.Set == targetSet)
                    results.Add(data);
            }
        }

        return results;
    }

    private List<ModuleData> GetModuleList(MechaPartType partType)
    {
        return partType switch
        {
            MechaPartType.Tete => tetes,
            MechaPartType.BrasGauche => brasGauches,
            MechaPartType.BrasDroit => brasDroits,
            MechaPartType.JambeGauche => jambesGauches,
            MechaPartType.JambeDroite => jambesDroites,
            _ => new List<ModuleData>()
        };
    }
}