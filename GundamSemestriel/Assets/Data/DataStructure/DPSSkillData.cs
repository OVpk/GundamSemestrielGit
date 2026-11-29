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
}