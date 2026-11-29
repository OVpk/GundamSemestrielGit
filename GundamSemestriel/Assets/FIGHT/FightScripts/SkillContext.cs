using System.Collections.Generic;

public readonly struct SkillContext
{
    public FightEntity Caster { get; }
    public FightEntity[] Allies { get; }
    public FightEntity[] Enemies { get; }
    public FightEntity CurrentEnemyTarget { get; }
    public FightManager FightManager { get; }

    public SkillContext(
        FightEntity caster,
        FightEntity[] allies,
        FightEntity[] enemies,
        FightEntity currentEnemyTarget,
        FightManager fightManager)
    {
        Caster = caster;
        Allies = allies;
        Enemies = enemies;
        CurrentEnemyTarget = currentEnemyTarget;
        FightManager = fightManager;
    }

    public List<FightEntity> GetTargets(SkillTargetType targetType)
    {
        List<FightEntity> targets = new();

        switch (targetType)
        {
            case SkillTargetType.Self:
                if (Caster != null && !Caster.IsDead)
                    targets.Add(Caster);
                break;

            case SkillTargetType.AllAllies:
                AddLivingEntities(Allies, targets);
                break;

            case SkillTargetType.SingleEnemy:
                if (CurrentEnemyTarget != null && !CurrentEnemyTarget.IsDead)
                    targets.Add(CurrentEnemyTarget);
                break;

            case SkillTargetType.AllEnemies:
                AddLivingEntities(Enemies, targets);
                break;
        }

        return targets;
    }

    private static void AddLivingEntities(FightEntity[] team, List<FightEntity> destination)
    {
        if (team == null) return;

        foreach (FightEntity entity in team)
        {
            if (entity != null && !entity.IsDead)
                destination.Add(entity);
        }
    }
}