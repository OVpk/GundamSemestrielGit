using UnityEngine;

public enum SkillTargetType
{
    Self,
    AllAllies,
    SingleEnemy,
    AllEnemies
}

public enum SkillValueMode
{
    Flat,
    Percentage
}

public enum SkillCategory
{
    Bleu,
    Rouge,
    Vert
}

public abstract class SkillData : ScriptableObject
{
    [Header("Infos générales")]
    [SerializeField] private string skillName;
    [TextArea]
    [SerializeField] private string description;

    [SerializeField] private SkillCategory category;
    
    [Header("Cooldown")]
    [SerializeField] private float cooldown;
    
    [SerializeField] private Sprite icon;

    public string SkillName => skillName;
    public string Description => description;
    public SkillCategory Category => category;
    public Sprite Icon => icon;
    public float Cooldown => cooldown;
    
    public virtual void Execute(SkillContext context)
    {
        Debug.Log($"[Skill] {context.Caster.Name} déclenche '{SkillName}' ({GetType().Name}) - Cooldown : {Cooldown}s");
    }
}