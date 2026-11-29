using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

public class FightManager : MonoBehaviour
{
    
    public static event Action OnFMReady; //ETHAN
    
    [SerializeField] private MechaTestProto[] playerMechas = new MechaTestProto[3];
    public bool manualMode = false;
    [SerializeField] private EnemyData[] enemyDatas = new EnemyData[3];
    
    [Header("Visuels Ennemis")]
    [SerializeField] private GameObject[] enemyVisuals = new GameObject[3];
    
    [SerializeField] private float targetSwitchInterval = 5f;
    
    public FightEntity[] PlayerTeam { get; private set; } = new FightEntity[3];
    public FightEntity[] EnemyTeam { get; private set; } = new FightEntity[3];

    private int currentTargetEnemyIndex;
    private int currentTargetPlayerIndex;

    private bool isBattleActive;
    
    // COMPETENCES
    public event Action<FightEntity, SkillData> OnSkillTriggered;
    public bool IsBattleActive => isBattleActive;

    private void Start()
    {
        InitFight();
        StartBattle();
    }

    public void InitFight()
    {
        if (!manualMode && GlobalRuntimeDatas.Instance != null)
            LoadPlayerDatas();
        
        InitPlayerTeam();
        InitEnemyTeam();

        SelectRandomTarget(EnemyTeam, ref currentTargetEnemyIndex);
        SelectRandomTarget(PlayerTeam, ref currentTargetPlayerIndex);
        
        OnFMReady?.Invoke(); //ETHAN
    }

    private void LoadPlayerDatas()
    {
        for (int i = 0; i < 3; i++)
        {
            MechaTestProto currentMecha = playerMechas[i];
            MechaTestProto mechaToLoad = GlobalRuntimeDatas.Instance.mechas[i];
        
            currentMecha.EquipPart(MechaPartType.Torse, mechaToLoad.GetEquippedPart(MechaPartType.Torse));
            currentMecha.EquipPart(MechaPartType.Tete, mechaToLoad.GetEquippedPart(MechaPartType.Tete));
            currentMecha.EquipPart(MechaPartType.BrasGauche, mechaToLoad.GetEquippedPart(MechaPartType.BrasGauche));
            currentMecha.EquipPart(MechaPartType.BrasDroit, mechaToLoad.GetEquippedPart(MechaPartType.BrasDroit));
            currentMecha.EquipPart(MechaPartType.JambeGauche, mechaToLoad.GetEquippedPart(MechaPartType.JambeGauche));
            currentMecha.EquipPart(MechaPartType.JambeDroite, mechaToLoad.GetEquippedPart(MechaPartType.JambeDroite));
            currentMecha.EquipSkill(mechaToLoad.EquippedSkill);
        }
    }

    private void InitPlayerTeam()
    {
        for (int i = 0; i < playerMechas.Length; i++)
        {
            if (playerMechas[i]?.BaseData != null)
            {
                if (PlayerTeam[i] != null) 
                    PlayerTeam[i].OnDeath -= HandlePlayerDeath;

                var runtimeData = new EntityRuntimeData(playerMechas[i].BaseData, playerMechas[i].Modules);
                PlayerTeam[i] = new FightEntity(runtimeData, playerMechas[i].name, playerMechas[i].EquippedSkill);
                
                PlayerTeam[i].OnDeath += HandlePlayerDeath;
            }
        }
    }

    private void InitEnemyTeam()
    {
        for (int i = 0; i < enemyDatas.Length; i++)
        {
            if (enemyDatas[i] != null)
            {
                if (EnemyTeam[i] != null) 
                    EnemyTeam[i].OnDeath -= HandleEnemyDeath;

                EnemyTeam[i] = new FightEntity(new EntityRuntimeData(enemyDatas[i]), $"{enemyDatas[i].name} (slot {i})");
                EnemyTeam[i].OnDeath += HandleEnemyDeath;
            }
        }
    }
    
    //ETHAN
    public FightEntity GetPlayerEntity(MechaTestProto mecha)
    {
        for (int i = 0; i < playerMechas.Length; i++)
        {
            if (playerMechas[i] == mecha)
                return PlayerTeam[i];
        }
        return null;
    }

    private void HandlePlayerDeath(FightEntity deadEntity)
    {
        if (PlayerTeam[currentTargetPlayerIndex] == deadEntity)
        {
            SelectRandomTarget(PlayerTeam, ref currentTargetPlayerIndex);
        }
        
        CheckBattleStatus();
    }

    private void HandleEnemyDeath(FightEntity deadEntity)
    {
        for (int i = 0; i < EnemyTeam.Length; i++)
        {
            if (EnemyTeam[i] == deadEntity)
            {
                if (enemyVisuals[i] != null) 
                    enemyVisuals[i].SetActive(false);
                break;
            }
        }

        if (EnemyTeam[currentTargetEnemyIndex] == deadEntity)
        {
            if (isManualFocusActive)
            {
                isManualFocusActive = false;
                if (focusIndicator != null) focusIndicator.SetActive(false);
            }

            SelectRandomTarget(EnemyTeam, ref currentTargetEnemyIndex);
        }
    
        CheckBattleStatus();
    }

    public void StartBattle()
    {
        isBattleActive = true;
        
        StartTeamCoroutines(PlayerTeam, true);
        StartTeamCoroutines(EnemyTeam, false);

        StartCoroutine(TargetSwitchRoutine());
    }

    private IEnumerator TargetSwitchRoutine()
    {
        while (isBattleActive)
        {
            yield return new WaitForSeconds(targetSwitchInterval);

            if (!isBattleActive) yield break;

            SelectRandomTarget(PlayerTeam, ref currentTargetPlayerIndex);
            
            if (!isManualFocusActive)
            {
                SelectRandomTarget(EnemyTeam, ref currentTargetEnemyIndex);
            }
        }
    }

    private void SelectRandomTarget(FightEntity[] team, ref int currentTargetIndex)
    {
        int livingCount = 0;
        for (int i = 0; i < team.Length; i++)
        {
            if (team[i] != null && !team[i].IsDead) 
                livingCount++;
        }

        if (livingCount == 0) return;

        int randomPick = Random.Range(0, livingCount);
        int currentAliveFound = 0;

        for (int i = 0; i < team.Length; i++)
        {
            if (team[i] != null && !team[i].IsDead)
            {
                if (currentAliveFound == randomPick)
                {
                    currentTargetIndex = i;
                    return;
                }
                currentAliveFound++;
            }
        }
    }

    private void StartTeamCoroutines(FightEntity[] team, bool isPlayerTeam)
    {
        foreach (var entity in team)
        {
            if (entity != null)
                StartCoroutine(EntityAttackRoutine(entity, isPlayerTeam));
        }
    }

    private IEnumerator EntityAttackRoutine(FightEntity attacker, bool isPlayerTeam)
    {
        while (isBattleActive && !attacker.IsDead)
        {
            yield return new WaitForSeconds(100f / Mathf.Max(1, attacker.Speed));

            if (!isBattleActive || attacker.IsDead) yield break;

            FightEntity target = isPlayerTeam 
                ? EnemyTeam[currentTargetEnemyIndex] 
                : PlayerTeam[currentTargetPlayerIndex];

            if (target != null && !target.IsDead)
            {
                attacker.AttackTarget(target);
            }
        }
    }

    private void CheckBattleStatus()
    {
        bool playerAlive = IsTeamAlive(PlayerTeam);
        bool enemyAlive = IsTeamAlive(EnemyTeam);

        if (!playerAlive || !enemyAlive)
        {
            isBattleActive = false;
            StopAllCoroutines();

            if (!playerAlive && !enemyAlive) Debug.Log("ÉGALITÉ");
            else if (playerAlive) Debug.Log("VICTOIRE JOUEUR");
            else Debug.Log("DÉFAITE JOUEUR");
            
            SceneManager.LoadScene("GarageSceneTest");
        }
    }

    private bool IsTeamAlive(FightEntity[] team)
    {
        foreach (var entity in team)
        {
            if (entity != null && !entity.IsDead) return true;
        }
        return false;
    }
    
    [SerializeField] private GameObject focusIndicator;
    [SerializeField] private Transform[] focusPositions = new Transform[3];
    
    private bool isManualFocusActive = false;

    public void SetManualEnemyTarget(int index)
    {
        if (EnemyTeam[index] == null || EnemyTeam[index].IsDead) return;

        isManualFocusActive = true;
        currentTargetEnemyIndex = index;

        if (focusIndicator != null && focusPositions.Length > index)
        {
            focusIndicator.transform.position = focusPositions[index].position;
            focusIndicator.SetActive(true);
        }
    }
    
    
    
    public bool TryTriggerSkill(MechaTestProto mecha)
    {
        FightEntity caster = GetPlayerEntity(mecha);
        return TryTriggerSkill(caster);
    }

    public bool TryTriggerSkill(FightEntity caster)
    {
        if (!isBattleActive || caster == null || !caster.IsSkillReady)
            return false;

        bool isPlayer = Array.IndexOf(PlayerTeam, caster) >= 0;

        FightEntity[] allies = isPlayer ? PlayerTeam : EnemyTeam;
        FightEntity[] enemies = isPlayer ? EnemyTeam : PlayerTeam;
        FightEntity currentTarget = isPlayer
            ? EnemyTeam[currentTargetEnemyIndex]
            : PlayerTeam[currentTargetPlayerIndex];

        SkillContext context = new SkillContext(caster, allies, enemies, currentTarget, this);

        caster.StartSkillCooldown();
        caster.EquippedSkill.Execute(context);
        OnSkillTriggered?.Invoke(caster, caster.EquippedSkill);

        return true;
    }
}