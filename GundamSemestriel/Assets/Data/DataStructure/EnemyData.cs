using UnityEngine;

[CreateAssetMenu(menuName = "Data/Enemy/Enemy")]
public class EnemyData : EntityBaseData
{
    [Header("Visuel")]
    [SerializeField] private GameObject visualPrefab;

    [Header("Enemy Skill")]
    [SerializeField] private SkillData equippedSkill;
    [Header("Si le cooldown démarre au début du combat au lieu de lancer le skill immédiatement.")]
    [SerializeField] private bool startSkillOnCooldown;

    [Header("Enemy Reward (not implemented)")]
    [SerializeField] private int reward;

    public GameObject VisualPrefab => visualPrefab;
    public SkillData EquippedSkill => equippedSkill;
    public bool StartSkillOnCooldown => startSkillOnCooldown;

    public EntityRuntimeData ToRuntimeData()
    {
        return new EntityRuntimeData(Hp, Attack, Def, Speed, CritRate, CritDamage);
    }
}