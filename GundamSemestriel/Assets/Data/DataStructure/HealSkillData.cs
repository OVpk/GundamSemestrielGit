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
}