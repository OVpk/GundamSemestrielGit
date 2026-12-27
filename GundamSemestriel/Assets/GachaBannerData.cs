using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct GachaRewardEntry
{
    [SerializeField] private ScriptableObject reward;

    [Tooltip("Utilisé uniquement si Reward est un ModuleData.")]
    [SerializeField] private MechaPartType modulePartType;

    public ScriptableObject Reward => reward;
    public MechaPartType ModulePartType => modulePartType;

    public bool IsValid => reward switch
    {
        MechaBaseData => true,
        ModuleData => modulePartType != MechaPartType.Torse,
        SkillData => true,
        ColorPaletteData => true,
        _ => false
    };

    public string GetDisplayName()
    {
        return reward switch
        {
            SkillData skill => string.IsNullOrEmpty(skill.SkillName) ? skill.name : skill.SkillName,
            MechaBaseData torso => torso.Set != null ? $"{torso.Set.SetName} - Torse" : torso.name,
            ModuleData module => module.Set != null ? $"{module.Set.SetName} - {modulePartType}" : module.name,
            ColorPaletteData palette => palette.name,
            _ => reward != null ? reward.name : string.Empty
        };
    }

    public bool IsOwnedIn(MechaInventory inventory)
    {
        if (inventory == null || reward == null)
            return false;

        switch (reward)
        {
            case MechaBaseData torso:
                return inventory.torses.Contains(torso);

            case ModuleData module:
                List<ModuleData> moduleList = GetModuleList(inventory, modulePartType);
                return moduleList != null && moduleList.Contains(module);

            case SkillData skill:
                return inventory.skills.Contains(skill);

            case ColorPaletteData palette:
                return inventory.palettes.Contains(palette);

            default:
                return false;
        }
    }

    public bool TryAddTo(MechaInventory inventory)
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning($"[{nameof(GachaRewardEntry)}] Ajout bloqué hors Play Mode pour ne pas modifier l'asset MechaInventory.");
            return false;
        }

        if (inventory == null || !IsValid || IsOwnedIn(inventory))
            return false;

        switch (reward)
        {
            case MechaBaseData torso:
                inventory.torses.Add(torso);
                return true;

            case ModuleData module:
                List<ModuleData> moduleList = GetModuleList(inventory, modulePartType);
                if (moduleList == null) return false;
                moduleList.Add(module);
                return true;

            case SkillData skill:
                inventory.skills.Add(skill);
                return true;

            case ColorPaletteData palette:
                inventory.palettes.Add(palette);
                return true;

            default:
                return false;
        }
    }

    private static List<ModuleData> GetModuleList(MechaInventory inventory, MechaPartType partType)
    {
        return partType switch
        {
            MechaPartType.Tete => inventory.tetes,
            MechaPartType.BrasGauche => inventory.brasGauches,
            MechaPartType.BrasDroit => inventory.brasDroits,
            MechaPartType.JambeGauche => inventory.jambesGauches,
            MechaPartType.JambeDroite => inventory.jambesDroites,
            _ => null
        };
    }
}

[CreateAssetMenu(menuName = "Data/Gacha/Banner")]
public class GachaBannerData : ScriptableObject
{
    [Header("Slot UI")]
    [SerializeField] private string title;
    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private Sprite bannerImage;
    [Min(0)]
    [SerializeField] private int pullPrice = 100;

    [Header("Popup Info")]
    [TextArea]
    [SerializeField] private string infoDescription;
    [SerializeField] private Sprite infoIcon;

    [Header("Lots dans l'ordre d'obtention")]
    [SerializeField] private List<GachaRewardEntry> rewards = new();

    public string Title => title;
    public Sprite BackgroundSprite => backgroundSprite;
    public Sprite BannerImage => bannerImage;
    public int PullPrice => pullPrice;
    public string InfoDescription => infoDescription;
    public Sprite InfoIcon => infoIcon;
    public IReadOnlyList<GachaRewardEntry> Rewards => rewards;

    public bool TryGetNextAvailableReward(MechaInventory inventory, out GachaRewardEntry nextReward)
    {
        if (inventory != null)
        {
            for (int i = 0; i < rewards.Count; i++)
            {
                GachaRewardEntry entry = rewards[i];
                if (entry.IsValid && !entry.IsOwnedIn(inventory))
                {
                    nextReward = entry;
                    return true;
                }
            }
        }

        nextReward = default;
        return false;
    }

    public bool HasAvailableRewards(MechaInventory inventory)
    {
        return TryGetNextAvailableReward(inventory, out _);
    }
}