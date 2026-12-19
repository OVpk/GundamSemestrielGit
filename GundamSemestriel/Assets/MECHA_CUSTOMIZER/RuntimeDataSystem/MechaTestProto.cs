using System;
using System.Collections.Generic;
using UnityEngine;

public class MechaTestProto : MonoBehaviour
{
    public const int MaxSkillSlots = 3;

    [Header("Visuel")]
    [SerializeField] private MechaVisualAssembler visualAssembler;

    [Header("Base")]
    [SerializeField] private MechaBaseData baseData;

    [Header("Modules")]
    [SerializeField] private ModuleData headModule;
    [SerializeField] private ModuleData leftArmModule;
    [SerializeField] private ModuleData rightArmModule;
    [SerializeField] private ModuleData leftLegModule;
    [SerializeField] private ModuleData rightLegModule;

    [Header("Skills")]
    [SerializeField] private SkillData[] equippedSkills = new SkillData[MaxSkillSlots];

    public MechaBaseData BaseData => baseData;

    public ModuleData[] Modules => new ModuleData[]
    {
        headModule,
        leftArmModule,
        rightArmModule,
        leftLegModule,
        rightLegModule
    };

    public SkillData[] EquippedSkills
    {
        get
        {
            EnsureSkillSlotsSize();
            return equippedSkills;
        }
    }

    // Rétrocompatibilité avec les scripts qui lisent encore un seul skill
    public SkillData EquippedSkill => GetEquippedSkill(0);

    private void OnValidate()
    {
        EnsureSkillSlotsSize();
    }

    private void EnsureSkillSlotsSize()
    {
        if (equippedSkills == null || equippedSkills.Length != MaxSkillSlots)
        {
            Array.Resize(ref equippedSkills, MaxSkillSlots);
        }
    }

    public SkillData GetEquippedSkill(int slotIndex)
    {
        EnsureSkillSlotsSize();
        if (slotIndex < 0 || slotIndex >= MaxSkillSlots) return null;
        return equippedSkills[slotIndex];
    }

    public void EquipSkill(SkillData skill)
    {
        EquipSkill(0, skill);
    }

    public void EquipSkill(int slotIndex, SkillData skill)
    {
        EnsureSkillSlotsSize();
        if (slotIndex < 0 || slotIndex >= MaxSkillSlots) return;
        equippedSkills[slotIndex] = skill;
    }

    public void UnequipSkill(int slotIndex)
    {
        EnsureSkillSlotsSize();
        if (slotIndex < 0 || slotIndex >= MaxSkillSlots) return;
        equippedSkills[slotIndex] = null;
    }

    public void SwapSkills(int slotIndexA, int slotIndexB)
    {
        EnsureSkillSlotsSize();
        if (slotIndexA < 0 || slotIndexA >= MaxSkillSlots) return;
        if (slotIndexB < 0 || slotIndexB >= MaxSkillSlots) return;
        if (slotIndexA == slotIndexB) return;

        (equippedSkills[slotIndexA], equippedSkills[slotIndexB]) =
            (equippedSkills[slotIndexB], equippedSkills[slotIndexA]);
    }

    public bool IsSkillEquipped(SkillData skill)
    {
        if (skill == null) return false;
        EnsureSkillSlotsSize();

        for (int i = 0; i < equippedSkills.Length; i++)
        {
            if (equippedSkills[i] == skill)
                return true;
        }
        return false;
    }

    public ScriptableObject GetEquippedPart(MechaPartType partType)
    {
        switch (partType)
        {
            case MechaPartType.Torse: return baseData;
            case MechaPartType.Tete: return headModule;
            case MechaPartType.BrasGauche: return leftArmModule;
            case MechaPartType.BrasDroit: return rightArmModule;
            case MechaPartType.JambeGauche: return leftLegModule;
            case MechaPartType.JambeDroite: return rightLegModule;
            default: return null;
        }
    }

    public void EquipPart(MechaPartType partType, ScriptableObject data)
    {
        GameObject prefabToEquip = null;

        if (partType == MechaPartType.Torse && data is MechaBaseData bd)
        {
            baseData = bd;
            if (bd.Set != null)
            {
                prefabToEquip = bd.Set.GetPrefab(partType);
            }
        }
        else if (data is ModuleData md)
        {
            switch (partType)
            {
                case MechaPartType.Tete: headModule = md; break;
                case MechaPartType.BrasGauche: leftArmModule = md; break;
                case MechaPartType.BrasDroit: rightArmModule = md; break;
                case MechaPartType.JambeGauche: leftLegModule = md; break;
                case MechaPartType.JambeDroite: rightLegModule = md; break;
            }
            if (md.Set != null)
            {
                prefabToEquip = md.Set.GetPrefab(partType);
            }
        }

        if (visualAssembler != null && prefabToEquip != null)
        {
            visualAssembler.UpdatePartVisual(partType, prefabToEquip);
        }
    }

    public int GetEquippedSetCount(SetData targetSet)
    {
        if (targetSet == null) return 0;

        int count = 0;
        if (baseData != null && baseData.Set == targetSet) count++;

        foreach (ModuleData module in Modules)
        {
            if (module != null && module.Set == targetSet) count++;
        }

        return count;
    }

    public EntityRuntimeData GetCalculatedStats()
    {
        return new EntityRuntimeData(BaseData, Modules);
    }

    public Dictionary<SetData, int> GetEquippedSetsCounts()
    {
        var counts = new Dictionary<SetData, int>();

        if (baseData != null && baseData.Set != null)
        {
            counts[baseData.Set] = 1;
        }

        foreach (ModuleData module in Modules)
        {
            if (module == null || module.Set == null) continue;

            if (counts.ContainsKey(module.Set))
                counts[module.Set]++;
            else
                counts[module.Set] = 1;
        }

        return counts;
    }

    public EntityRuntimeData GetSimulatedStats(MechaPartType partType, ScriptableObject candidatePart)
    {
        MechaBaseData simBase = baseData;
        ModuleData simHead = headModule;
        ModuleData simLeftArm = leftArmModule;
        ModuleData simRightArm = rightArmModule;
        ModuleData simLeftLeg = leftLegModule;
        ModuleData simRightLeg = rightLegModule;

        if (partType == MechaPartType.Torse && candidatePart is MechaBaseData bd)
        {
            simBase = bd;
        }
        else if (candidatePart is ModuleData md)
        {
            switch (partType)
            {
                case MechaPartType.Tete: simHead = md; break;
                case MechaPartType.BrasGauche: simLeftArm = md; break;
                case MechaPartType.BrasDroit: simRightArm = md; break;
                case MechaPartType.JambeGauche: simLeftLeg = md; break;
                case MechaPartType.JambeDroite: simRightLeg = md; break;
            }
        }

        ModuleData[] simModules = new ModuleData[]
        {
            simHead,
            simLeftArm,
            simRightArm,
            simLeftLeg,
            simRightLeg
        };

        return new EntityRuntimeData(simBase, simModules);
    }

    public void DisplayCalculatedStats()
    {
        var runtimeData = new EntityRuntimeData(BaseData, Modules);

        Debug.Log($"Stats finales en jeu :\n" +
                  $"HP : {runtimeData.Hp}\n" +
                  $"Attack : {runtimeData.Attack}\n" +
                  $"Def : {runtimeData.Def}\n" +
                  $"Speed : {runtimeData.Speed}\n" +
                  $"CritRate : {runtimeData.CritRate}\n" +
                  $"CritDamage : {runtimeData.CritDamage}");
    }
    
    
    [Header("Palette")]
    [SerializeField] private ColorPaletteData equippedPalette;

    public ColorPaletteData EquippedPalette => equippedPalette;

    private void Start()
    {
        if (equippedPalette != null)
        {
            ApplyColorPalette(equippedPalette);
        }
    }

    public void ApplyColorPalette(ColorPaletteData palette)
    {
        equippedPalette = palette;

        if (visualAssembler != null)
        {
            visualAssembler.ApplyColorPalette(palette);
        }
    }
}