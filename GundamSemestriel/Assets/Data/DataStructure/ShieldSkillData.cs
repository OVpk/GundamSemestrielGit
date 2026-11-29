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
}