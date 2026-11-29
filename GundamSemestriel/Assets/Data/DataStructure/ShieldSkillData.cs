using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Mecha/Skills/Shield")]
public class ShieldSkillData : SkillData
{
    [Header("Effet du bouclier")]
    [SerializeField] private SkillTargetType target;
    [SerializeField] private Stat affectedStat;
    [SerializeField] private SkillValueMode boostMode;

    [Min(0f)]
    [Header("Valeur ajoutée (fixe ou pourcentage selon le mode).")]
    [SerializeField] private float boostValue;

    [Min(0f)]
    [Header("Durée du bouclier en secondes.")]
    [SerializeField] private float duration;

    public SkillTargetType Target => target;
    public Stat AffectedStat => affectedStat;
    public SkillValueMode BoostMode => boostMode;
    public float BoostValue => boostValue;
    public float Duration => duration;

    public override void Execute(SkillContext context)
    {
        base.Execute(context);

        if (boostValue <= 0f || duration <= 0f || context.FightManager == null)
            return;

        List<FightEntity> targets = context.GetTargets(target);
        if (targets.Count == 0)
            return;

        SubStatType modifierType = boostMode == SkillValueMode.Flat
            ? SubStatType.Flat
            : SubStatType.Percent;

        StatModifier modifier = new StatModifier(affectedStat, modifierType, boostValue, 0);
        string suffix = boostMode == SkillValueMode.Percentage ? "%" : "";

        foreach (FightEntity entity in targets)
        {
            entity.AddModifier(modifier);
            Debug.Log($"[Skill] {entity.Name} gagne +{boostValue}{suffix} {affectedStat} pendant {duration}s");
        }

        context.FightManager.StartCoroutine(RemoveModifierAfterDuration(targets, modifier));
    }

    private IEnumerator RemoveModifierAfterDuration(List<FightEntity> targets, StatModifier modifier)
    {
        yield return new WaitForSeconds(duration);

        foreach (FightEntity entity in targets)
        {
            entity.RemoveModifier(modifier);
            Debug.Log($"[Skill] Fin du boost {affectedStat} sur {entity.Name}");
        }
    }
}