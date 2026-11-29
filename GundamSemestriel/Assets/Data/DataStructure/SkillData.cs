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

public abstract class SkillData : ScriptableObject
{
    [Header("Infos générales")]
    [SerializeField] private string skillName;
    [TextArea]
    [SerializeField] private string description;

    [Header("Cooldown")]
    [SerializeField] private float cooldown;

    public string SkillName => skillName;
    public string Description => description;
    public float Cooldown => cooldown;
}