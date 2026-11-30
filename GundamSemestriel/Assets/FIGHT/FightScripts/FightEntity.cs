using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class FightEntity
{
    public event Action<FightEntity> OnDeath;
    public event Action<FightEntity, int, bool> OnDamaged; //ETHAN
    public event Action<FightEntity, int> OnHealed;
    
    public event Action<FightEntity, StatModifier> OnModifierAdded;
    public event Action<FightEntity, StatModifier> OnModifierRemoved;
    
    public bool IsDead => CurrentHp <= 0;
    public EntityRuntimeData BaseStats { get; private set; }
    
    public int CurrentHp { get; private set; }
    public int Attack => GetEffectiveStat(BaseStats.Attack, Stat.Attack);
    public int Def => GetEffectiveStat(BaseStats.Def, Stat.Def);
    public int Speed => GetEffectiveStat(BaseStats.Speed, Stat.Speed);
    public int CritRate => GetEffectiveStat(BaseStats.CritRate, Stat.CritRate);
    public int CritDamage => GetEffectiveStat(BaseStats.CritDamage, Stat.CritDamage);
    
    private readonly List<StatModifier> activeModifiers = new();

    public string Name { get; private set; }
    
    public SkillData EquippedSkill { get; private set; }
    private float nextSkillReadyTime;
    
    public FightEntity(EntityRuntimeData baseStats, string name = "???", SkillData equippedSkill = null)
    {
        BaseStats = baseStats;
        Name = name;
        CurrentHp = BaseStats.Hp;
        EquippedSkill = equippedSkill;
        nextSkillReadyTime = 0f;
    }
    
    private int GetEffectiveStat(int baseStatValue, Stat statType)
    {
        float flatSum = 0f;
        float percentSum = 0f;

        foreach (StatModifier modifier in activeModifiers)
        {
            if (modifier.Stat != statType) continue;

            if (modifier.Type == SubStatType.Flat)
                flatSum += modifier.Value;
            else
                percentSum += modifier.Value;
        }

        float result = (baseStatValue * (1f + percentSum / 100f)) + flatSum;
        return Mathf.Max(0, Mathf.RoundToInt(result));
    }
    
    public void AttackTarget(FightEntity target)
    {
        if (IsDead || target == null || target.IsDead) return;

        float rawDamage = Attack;
        Debug.Log($"[Combat] {Name} attaque {target.Name} (brut : {rawDamage})");
        
        rawDamage *= 245;//ETHAN
        int finalDamage = Mathf.RoundToInt(rawDamage);
        
        target.TakeDamage(finalDamage);
    }

    #region PV
    
    public void TakeDamage(int amount)
    {
        //ETHAN
        int actualDamage = Mathf.RoundToInt(Mathf.Max(1, amount/((6*Def/1)+80)-12.5f)); //replace /1 by /percAr 
        
        bool isCrit = Random.Range(0f, 100f) < CritRate;
        if (isCrit)
        {
            actualDamage *= (CritDamage / 100);
        }
        //ETHAN
    
        Debug.Log($"[Combat] {Name} subit {actualDamage} dégâts{(isCrit ? " (CRIT)" : "")} with {Def} def  → PV : {CurrentHp - actualDamage}/{BaseStats.Hp}"); //ETHAN
        CurrentHp = Mathf.Max(0, CurrentHp - actualDamage);
        
        OnDamaged?.Invoke(this, actualDamage, isCrit); //ETHAN
        
        Debug.Log("ActualDamages " + actualDamage);//ETHAN
        
        if (IsDead)
            Die();
    }
    
    public void TakeSkillDamage(float baseDamage, FightEntity attacker, bool canCrit, bool ignoreDefense)
    {
        if (IsDead || baseDamage <= 0f) return;

        float damage = ignoreDefense
            ? baseDamage
            : Mathf.Max(1f, (baseDamage * 245f) / ((6f * Def) + 80f) - 12.5f);

        bool isCrit = canCrit && attacker != null && Random.Range(0f, 100f) < attacker.CritRate;
        if (isCrit && attacker.CritDamage > 0)
        {
            damage *= attacker.CritDamage / 100f;
        }

        int actualDamage = Mathf.Max(1, Mathf.RoundToInt(damage));

        CurrentHp = Mathf.Max(0, CurrentHp - actualDamage);
        Debug.Log($"[Skill] {Name} subit {actualDamage} dégâts{(isCrit ? " (CRIT)" : "")}{(ignoreDefense ? " (Ignore Def)" : $" (Def: {Def})")} → PV : {CurrentHp}/{BaseStats.Hp}");

        OnDamaged?.Invoke(this, actualDamage, isCrit);

        if (IsDead)
            Die();
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;

        int previousHp = CurrentHp;
        CurrentHp = Mathf.Min(BaseStats.Hp, CurrentHp + amount);
        int actualHeal = CurrentHp - previousHp;

        Debug.Log($"[Combat] {Name} récupère {actualHeal} PV (demandé : {amount}) → PV : {CurrentHp}/{BaseStats.Hp}");

        if (actualHeal > 0)
            OnHealed?.Invoke(this, actualHeal);
    }

    private void Die() => OnDeath?.Invoke(this);
    
    #endregion

    #region Buff/Debuff
    
    public void AddModifier(StatModifier modifier)
    {
        if (modifier == null) return;

        activeModifiers.Add(modifier);
        OnModifierAdded?.Invoke(this, modifier);
    }

    public void RemoveModifier(StatModifier modifier)
    {
        if (modifier == null) return;

        if (activeModifiers.Remove(modifier))
        {
            OnModifierRemoved?.Invoke(this, modifier);
        }
    }

    public void TickTurnEnd()
    {
        for (int i = activeModifiers.Count - 1; i >= 0; i--)
        {
            activeModifiers[i].DurationTurns--;
            if (activeModifiers[i].DurationTurns <= 0)
            {
                activeModifiers.RemoveAt(i);
            }
        }
    }

    #endregion


    #region Competence

    public bool IsSkillReady => EquippedSkill != null && !IsDead && Time.time >= nextSkillReadyTime - 0.05f;
    
    public float RemainingSkillCooldown => Mathf.Max(0f, nextSkillReadyTime - Time.time);
    
    public void StartSkillCooldown()
    {
        if (EquippedSkill == null) return;
        nextSkillReadyTime = Time.time + EquippedSkill.Cooldown;
    }

    #endregion
    
}