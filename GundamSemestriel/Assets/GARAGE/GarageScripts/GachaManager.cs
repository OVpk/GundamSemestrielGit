using System.Collections.Generic;
using UnityEngine;

public class GachaManager : MonoBehaviour
{
    [SerializeField] private MechaInventory inventoryData;
    [SerializeField] private GachaData gachaData;
    
    [ContextMenu("Debug/Drop x1")]
    public void DebugDrop() => DropGacha();
    
    public ScriptableObject DropGacha()
    {
        if (gachaData == null || inventoryData == null) return null;

        GachaRarityTier tier = PickTier();
        if (tier == null) return null;

        GachaItem picked = tier.items[Random.Range(0, tier.items.Count)];
        if (picked == null || picked.item == null) return null;

        Debug.Log($"Picked [{tier.name}] {picked.item.name}");

        return AddToInventory(picked) ? picked.item : null;
    }

    public List<ScriptableObject> DropGachaX10()
    {
        List<ScriptableObject> results = new List<ScriptableObject>();
        for (int i = 0; i < 10; i++)
        {
            ScriptableObject item = DropGacha();
            if (item != null) results.Add(item);
        }
        return results;
    }
    
    private GachaRarityTier PickTier()
    {
        float total = 0f;
        foreach (var tier in gachaData.tiers)
        {
            if (IsUsable(tier)) total += tier.dropRate;
        }

        if (total <= 0f) return null;

        float roll = Random.Range(0f, total);
        foreach (var tier in gachaData.tiers)
        {
            if (!IsUsable(tier)) continue;

            if (roll < tier.dropRate) return tier;
            roll -= tier.dropRate;
        }

        return null;
    }

    private static bool IsUsable(GachaRarityTier tier)
    {
        return tier != null && tier.dropRate > 0f && tier.items != null && tier.items.Count > 0;
    }
    
    private bool AddToInventory(GachaItem picked)
    {
        switch (picked.item)
        {
            case MechaBaseData torso:
                inventoryData.torses.Add(torso);
                return true;

            case ModuleData module:
                List<ModuleData> list = GetModuleList(picked.partType);
                if (list == null)
                {
                    Debug.LogWarning($"No inventory category for {picked.item.name} ({picked.partType})");
                    return false;
                }
                list.Add(module);
                return true;

            default:
                Debug.LogWarning($"{picked.item.name} has no matching inventory category");
                return false;
        }
    }

    private List<ModuleData> GetModuleList(MechaPartType partType)
    {
        return partType switch
        {
            MechaPartType.Tete => inventoryData.tetes,
            MechaPartType.BrasGauche => inventoryData.brasGauches,
            MechaPartType.BrasDroit => inventoryData.brasDroits,
            MechaPartType.JambeGauche => inventoryData.jambesGauches,
            MechaPartType.JambeDroite => inventoryData.jambesDroites,
            _ => null
        };
    }
}