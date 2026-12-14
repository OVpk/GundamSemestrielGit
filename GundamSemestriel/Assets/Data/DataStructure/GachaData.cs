using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GachaItem
{
    [Tooltip("MechaBaseData (torso) or ModuleData")]
    public ScriptableObject item;

    [Tooltip("Only used when the item is a ModuleData (head, arms, legs)")]
    public MechaPartType partType = MechaPartType.Tete;
}

[Serializable]
public class GachaRarityTier
{
    public string name = "Common";

    [Tooltip("Drop chance in %. All tiers together should add up to 100.")]
    [Range(0f, 100f)] public float dropRate = 70f;

    public List<GachaItem> items = new List<GachaItem>();
}

[CreateAssetMenu(menuName = "Data/Mecha/Gacha")]
public class GachaData : ScriptableObject
{
    public List<GachaRarityTier> tiers = new List<GachaRarityTier>();

    public float TotalDropRate
    {
        get
        {
            float total = 0f;
            foreach (var tier in tiers)
            {
                if (tier != null) total += tier.dropRate;
            }
            return total;
        }
    }

    public bool IsDropRateValid => Mathf.Abs(TotalDropRate - 100f) < 0.01f;
}