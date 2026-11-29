using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Mecha/Skills/Heal")]
public class HealSkillData : SkillData
{
    [Header("Soin instantané")]
    [SerializeField] private SkillTargetType instantHealTarget;
    [SerializeField] private SkillValueMode instantHealMode;
    [Min(0f)]
    [Header("Montant fixe ou pourcentage des PV max appliqué à la cible.")]
    [SerializeField] private float instantHealValue;

    [Header("Soin sur la durée")]
    [SerializeField] private SkillTargetType overTimeHealTarget;
    [SerializeField] private SkillValueMode overTimeHealMode;
    [Min(0f)]
    [Header("Montant fixe ou pourcentage des PV max rendu à chaque tick.")]
    [SerializeField] private float overTimeHealValue;

    [Min(0f)]
    [Header("Intervalle en secondes entre chaque tick de soin.")]
    [SerializeField] private float tickInterval;

    [Min(0f)]
    [Header("Durée totale du soin sur la durée en secondes.")]
    [SerializeField] private float duration;

    public SkillTargetType InstantHealTarget => instantHealTarget;
    public SkillValueMode InstantHealMode => instantHealMode;
    public float InstantHealValue => instantHealValue;

    public SkillTargetType OverTimeHealTarget => overTimeHealTarget;
    public SkillValueMode OverTimeHealMode => overTimeHealMode;
    public float OverTimeHealValue => overTimeHealValue;
    public float TickInterval => tickInterval;
    public float Duration => duration;

    public override void Execute(SkillContext context)
    {
        base.Execute(context);

        if (instantHealValue > 0f)
        {
            ApplyHeal(context.GetTargets(instantHealTarget), instantHealMode, instantHealValue);
        }

        if (overTimeHealValue > 0f && duration > 0f && tickInterval > 0f && context.FightManager != null)
        {
            context.FightManager.StartCoroutine(HealOverTimeRoutine(context));
        }
    }

    private IEnumerator HealOverTimeRoutine(SkillContext context)
    {
        int totalTicks = Mathf.FloorToInt((duration + 0.0001f) / tickInterval);
        WaitForSeconds wait = new WaitForSeconds(tickInterval);

        for (int i = 0; i < totalTicks; i++)
        {
            yield return wait;

            if (!context.FightManager.IsBattleActive)
                yield break;

            List<FightEntity> targets = context.GetTargets(overTimeHealTarget);
            if (targets.Count == 0)
                yield break;

            ApplyHeal(targets, overTimeHealMode, overTimeHealValue);
        }
    }

    private static void ApplyHeal(List<FightEntity> targets, SkillValueMode mode, float value)
    {
        foreach (FightEntity target in targets)
        {
            int healAmount = CalculateHealAmount(target, mode, value);
            target.Heal(healAmount);
        }
    }

    private static int CalculateHealAmount(FightEntity target, SkillValueMode mode, float value)
    {
        return mode switch
        {
            SkillValueMode.Flat => Mathf.RoundToInt(value),
            SkillValueMode.Percentage => Mathf.RoundToInt(target.BaseStats.Hp * (value / 100f)),
            _ => 0
        };
    }
}