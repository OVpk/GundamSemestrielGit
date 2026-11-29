using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum DamageValueMode
{
    Flat,
    PercentOfCasterAttack,
    PercentOfTargetMaxHp
}

[CreateAssetMenu(menuName = "Data/Mecha/Skills/DPSskill")]
public class DPSSkillData : SkillData
{
    [Header("Ciblage & Dégâts")]
    [SerializeField] private SkillTargetType target;
    [SerializeField] private DamageValueMode damageMode;

    [Min(0f)]
    [Header("Dégâts par coup (valeur fixe ou pourcentage selon le mode choisi).")]
    [SerializeField] private float damageValue;

    [Min(0)]
    [Header("Nombre de frappes effectuées.")]
    [SerializeField] private int hitCount;

    [Min(0f)]
    [Header("Délai en secondes entre chaque frappe")]
    [SerializeField] private float delayBetweenHits;

    [Header("Règles de calcul")]
    [SerializeField] private bool canCrit;
    [SerializeField] private bool ignoreDefense;

    public SkillTargetType Target => target;
    public DamageValueMode DamageMode => damageMode;
    public float DamageValue => damageValue;
    public int HitCount => hitCount;
    public float DelayBetweenHits => delayBetweenHits;
    public bool CanCrit => canCrit;
    public bool IgnoreDefense => ignoreDefense;

    public override void Execute(SkillContext context)
    {
        base.Execute(context);

        if (damageValue <= 0f || hitCount <= 0)
            return;

        if (hitCount == 1 || delayBetweenHits <= 0f || context.FightManager == null)
        {
            for (int i = 0; i < hitCount; i++)
            {
                if (context.FightManager != null && !context.FightManager.IsBattleActive)
                    return;

                ApplyHit(context);
            }
        }
        else
        {
            context.FightManager.StartCoroutine(MultiHitRoutine(context));
        }
    }

    private IEnumerator MultiHitRoutine(SkillContext context)
    {
        WaitForSeconds wait = new WaitForSeconds(delayBetweenHits);

        for (int i = 0; i < hitCount; i++)
        {
            if (!context.FightManager.IsBattleActive)
                yield break;

            ApplyHit(context);

            if (i < hitCount - 1)
                yield return wait;
        }
    }

    private void ApplyHit(SkillContext context)
    {
        List<FightEntity> targets = context.GetTargets(target);

        foreach (FightEntity enemy in targets)
        {
            if (context.FightManager != null && !context.FightManager.IsBattleActive)
                return;

            float baseDamage = CalculateBaseDamage(context.Caster, enemy);
            enemy.TakeSkillDamage(baseDamage, context.Caster, canCrit, ignoreDefense);
        }
    }

    private float CalculateBaseDamage(FightEntity caster, FightEntity enemy)
    {
        return damageMode switch
        {
            DamageValueMode.Flat => damageValue,
            DamageValueMode.PercentOfCasterAttack => caster != null ? caster.Attack * (damageValue / 100f) : 0f,
            DamageValueMode.PercentOfTargetMaxHp => enemy.BaseStats.Hp * (damageValue / 100f),
            _ => 0f
        };
    }
}