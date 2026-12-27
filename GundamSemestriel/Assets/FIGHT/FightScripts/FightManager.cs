using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class FightManager : MonoBehaviour
{
    public static event Action OnFMReady; //ETHAN
    public static event Action<int> OnWaveChanged;
    public event Action<FightEntity, SkillData> OnSkillTriggered;
    public event Action<FightEntity, float> OnAttackCooldownStarted;

    [Header("Mecha Joueur")]
    [SerializeField] private MechaTestProto playerMecha;
    public bool manualMode = false;

    [Header("Mission & Slots Ennemis")]
    [SerializeField] private MissionData missionData;
    [SerializeField] private GameObject[] enemySlots = new GameObject[3];

    [Header("Combat")]
    [SerializeField] private float targetSwitchInterval = 5f;
    [SerializeField] private GameObject focusIndicator;
    [SerializeField] private Transform[] focusPositions = new Transform[3];

    [Header("Transition de Vague (UI)")]
    [SerializeField] private Image waveFadeImage;
    [SerializeField] private TMP_Text waveFadeText;
    [SerializeField] private float fadeDuration = 0.6f;
    [SerializeField] private float waveHoldDuration = 1f;

    [Header("Vitesse de combat")]
    [SerializeField] private TMP_Text speedButtonText;
    [Min(1)]
    [SerializeField] private int combatSpeedMultiplier = 1;

    public FightEntity[] PlayerTeam { get; private set; } = new FightEntity[1];
    public FightEntity PlayerEntity => PlayerTeam[0];
    public FightEntity[] EnemyTeam { get; private set; } = new FightEntity[3];
    public bool IsBattleActive => isBattleActive;
    public int CurrentWaveNumber => currentWaveIndex + 1;
    public int CombatSpeedMultiplier => Mathf.Max(1, combatSpeedMultiplier);

    private readonly GameObject[] spawnedEnemyVisuals = new GameObject[3];
    private readonly List<Coroutine> battleCoroutines = new();

    private int currentWaveIndex;
    private int currentTargetEnemyIndex;
    private bool isBattleActive;
    private bool isTransitioningWave;
    private bool isManualFocusActive;

    private void Start()
    {
        InitFight();

        if (missionData != null && missionData.WaveCount > 0)
        {
            StartBattle();
        }
    }

    public void InitFight()
    {
        SetCombatSpeed(1);
        if (waveFadeImage != null)
            waveFadeImage.gameObject.SetActive(true);
        SetFadeAlpha(0f);
        if (waveFadeImage != null)
            waveFadeImage.gameObject.SetActive(false);

        if (!manualMode && GlobalRuntimeDatas.Instance != null)
        {
            LoadPlayerDatas();

            if (GlobalRuntimeDatas.Instance.selectedMission != null)
                missionData = GlobalRuntimeDatas.Instance.selectedMission;
        }

        InitPlayer();

        currentWaveIndex = 0;
        isTransitioningWave = false;
        InitCurrentWave();

        OnFMReady?.Invoke(); //ETHAN
    }

    private void LoadPlayerDatas()
    {
        if (playerMecha == null || GlobalRuntimeDatas.Instance?.mechas == null || GlobalRuntimeDatas.Instance.mechas.Length == 0)
            return;

        MechaTestProto mechaToLoad = GlobalRuntimeDatas.Instance.mechas[0];
        if (mechaToLoad == null) return;

        playerMecha.EquipPart(MechaPartType.Torse, mechaToLoad.GetEquippedPart(MechaPartType.Torse));
        playerMecha.EquipPart(MechaPartType.Tete, mechaToLoad.GetEquippedPart(MechaPartType.Tete));
        playerMecha.EquipPart(MechaPartType.BrasGauche, mechaToLoad.GetEquippedPart(MechaPartType.BrasGauche));
        playerMecha.EquipPart(MechaPartType.BrasDroit, mechaToLoad.GetEquippedPart(MechaPartType.BrasDroit));
        playerMecha.EquipPart(MechaPartType.JambeGauche, mechaToLoad.GetEquippedPart(MechaPartType.JambeGauche));
        playerMecha.EquipPart(MechaPartType.JambeDroite, mechaToLoad.GetEquippedPart(MechaPartType.JambeDroite));

        for (int i = 0; i < MechaTestProto.MaxSkillSlots; i++)
        {
            SkillData skill = mechaToLoad.GetEquippedSkill(i);
            if (skill != null)
                playerMecha.EquipSkill(i, skill);
            else
                playerMecha.UnequipSkill(i);
        }
    }

    private void InitPlayer()
    {
        if (PlayerTeam[0] != null)
        {
            PlayerTeam[0].OnDeath -= HandlePlayerDeath;
            PlayerTeam[0] = null;
        }

        if (playerMecha != null && playerMecha.BaseData != null)
        {
            var runtimeData = new EntityRuntimeData(playerMecha.BaseData, playerMecha.Modules);

            SkillData[] equippedSkills = new SkillData[MechaTestProto.MaxSkillSlots];
            for (int i = 0; i < MechaTestProto.MaxSkillSlots; i++)
            {
                equippedSkills[i] = playerMecha.GetEquippedSkill(i);
            }

            PlayerTeam[0] = new FightEntity(runtimeData, playerMecha.name, equippedSkills);
            PlayerTeam[0].OnDeath += HandlePlayerDeath;
        }
    }

    private void InitCurrentWave()
    {
        ClearCurrentWave();

        if (missionData == null || currentWaveIndex >= missionData.WaveCount)
        {
            Debug.LogWarning("[Combat] Aucune MissionData ou vague valide assignée dans FightManager.");
            return;
        }

        WaveData wave = missionData.Waves[currentWaveIndex];
        if (wave?.Enemies == null) return;

        int slotCount = Mathf.Min(WaveData.MaxEnemiesPerWave, wave.Enemies.Length);

        for (int i = 0; i < slotCount; i++)
        {
            EnemyData enemyData = wave.Enemies[i];
            if (enemyData == null) continue;

            EnemyTeam[i] = new FightEntity(
                new EntityRuntimeData(enemyData),
                $"{enemyData.name} (vague {CurrentWaveNumber}, slot {i})",
                enemyData.EquippedSkill
            );
            EnemyTeam[i].OnDeath += HandleEnemyDeath;

            if (enemyData.VisualPrefab != null && i < enemySlots.Length && enemySlots[i] != null)
            {
                Transform slotTransform = enemySlots[i].transform;
                spawnedEnemyVisuals[i] = Instantiate(
                    enemyData.VisualPrefab,
                    slotTransform.position,
                    slotTransform.rotation,
                    slotTransform
                );
            }
        }

        SelectRandomTarget(EnemyTeam, ref currentTargetEnemyIndex);
        OnWaveChanged?.Invoke(CurrentWaveNumber);
    }

    private void ClearCurrentWave()
    {
        isManualFocusActive = false;
        if (focusIndicator != null)
            focusIndicator.SetActive(false);

        for (int i = 0; i < EnemyTeam.Length; i++)
        {
            if (EnemyTeam[i] != null)
            {
                EnemyTeam[i].OnDeath -= HandleEnemyDeath;
                EnemyTeam[i] = null;
            }

            if (spawnedEnemyVisuals[i] != null)
            {
                Destroy(spawnedEnemyVisuals[i]);
                spawnedEnemyVisuals[i] = null;
            }
        }
    }

    //ETHAN
    public FightEntity GetPlayerEntity(MechaTestProto mecha)
    {
        return mecha != null && mecha == playerMecha ? PlayerEntity : null;
    }

    public bool TryTriggerPlayerSkill(int slotIndex = 0)
    {
        return TryTriggerSkill(PlayerEntity, slotIndex);
    }

    public bool TryTriggerSkill(MechaTestProto mecha, int slotIndex = 0)
    {
        FightEntity caster = GetPlayerEntity(mecha);
        return TryTriggerSkill(caster, slotIndex);
    }

    public bool TryTriggerSkill(FightEntity caster, int slotIndex = 0)
    {
        if (!isBattleActive || caster == null || !caster.IsSkillReadyAt(slotIndex))
            return false;

        SkillData skill = caster.GetEquippedSkill(slotIndex);
        if (skill == null)
            return false;

        bool isPlayer = caster == PlayerEntity;

        FightEntity[] allies = isPlayer ? PlayerTeam : EnemyTeam;
        FightEntity[] enemies = isPlayer ? EnemyTeam : PlayerTeam;
        FightEntity currentTarget = isPlayer
            ? EnemyTeam[currentTargetEnemyIndex]
            : PlayerEntity;

        SkillContext context = new SkillContext(caster, allies, enemies, currentTarget, this);

        caster.StartSkillCooldown(slotIndex);
        skill.Execute(context);
        Debug.Log($"[Skill Cast] {caster.Name} a lancé {skill.SkillName} (CD: {skill.Cooldown}s, Restant: {caster.RemainingSkillCooldown}s)");
        OnSkillTriggered?.Invoke(caster, skill);

        return true;
    }

    private void HandlePlayerDeath(FightEntity deadEntity)
    {
        CheckBattleStatus();
    }

    private void HandleEnemyDeath(FightEntity deadEntity)
    {
        for (int i = 0; i < EnemyTeam.Length; i++)
        {
            if (EnemyTeam[i] == deadEntity)
            {
                if (spawnedEnemyVisuals[i] != null)
                    spawnedEnemyVisuals[i].SetActive(false);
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
        if (!IsPlayerAlive() || !IsTeamAlive(EnemyTeam))
            return;

        isBattleActive = true;
        ApplyCombatSpeed();

        battleCoroutines.Add(StartCoroutine(EntityAttackRoutine(PlayerEntity, true)));
        StartTeamCoroutines(EnemyTeam, false);
        StartEnemySkillCoroutines();

        battleCoroutines.Add(StartCoroutine(TargetSwitchRoutine()));
    }

    private void StopBattleCoroutines()
    {
        foreach (Coroutine routine in battleCoroutines)
        {
            if (routine != null)
                StopCoroutine(routine);
        }
        battleCoroutines.Clear();
    }

    private void StartTeamCoroutines(FightEntity[] team, bool isPlayerTeam)
    {
        foreach (FightEntity entity in team)
        {
            if (entity != null && !entity.IsDead)
                battleCoroutines.Add(StartCoroutine(EntityAttackRoutine(entity, isPlayerTeam)));
        }
    }

    private void StartEnemySkillCoroutines()
    {
        WaveData currentWave = missionData != null && currentWaveIndex < missionData.WaveCount
            ? missionData.Waves[currentWaveIndex]
            : null;

        for (int i = 0; i < EnemyTeam.Length; i++)
        {
            FightEntity enemy = EnemyTeam[i];
            if (enemy == null || enemy.IsDead || enemy.EquippedSkill == null)
                continue;

            EnemyData enemyData = currentWave?.Enemies != null && i < currentWave.Enemies.Length
                ? currentWave.Enemies[i]
                : null;

            if (enemyData != null && enemyData.StartSkillOnCooldown)
                enemy.StartSkillCooldown();

            battleCoroutines.Add(StartCoroutine(EnemySkillRoutine(enemy)));
        }
    }

    private IEnumerator EnemySkillRoutine(FightEntity enemy)
    {
        if (enemy.EquippedSkill.Cooldown <= 0f)
        {
            Debug.LogWarning($"[Skill] {enemy.Name} a un skill '{enemy.EquippedSkill.SkillName}' avec un cooldown <= 0. Auto-cast désactivé.");
            yield break;
        }

        while (isBattleActive && !enemy.IsDead)
        {
            if (!enemy.IsSkillReady)
            {
                float waitTime = enemy.RemainingSkillCooldown;
                if (waitTime > 0f)
                    yield return new WaitForSeconds(waitTime);
                else
                    yield return null;

                continue;
            }

            if (TryTriggerSkill(enemy))
                yield return new WaitForSeconds(enemy.EquippedSkill.Cooldown);
            else
                yield return null;
        }
    }

    private IEnumerator TargetSwitchRoutine()
    {
        while (isBattleActive)
        {
            yield return new WaitForSeconds(targetSwitchInterval);

            if (!isBattleActive) yield break;

            if (!isManualFocusActive)
            {
                SelectRandomTarget(EnemyTeam, ref currentTargetEnemyIndex);
            }
        }
    }

    private IEnumerator EntityAttackRoutine(FightEntity attacker, bool isPlayerTeam)
    {
        while (isBattleActive && !attacker.IsDead)
        {
            float cooldown = 100f / Mathf.Max(1, attacker.Speed);
            OnAttackCooldownStarted?.Invoke(attacker, cooldown);

            yield return new WaitForSeconds(cooldown);

            if (!isBattleActive || attacker.IsDead) yield break;

            FightEntity target = isPlayerTeam
                ? EnemyTeam[currentTargetEnemyIndex]
                : PlayerEntity;

            if (target != null && !target.IsDead)
            {
                attacker.AttackTarget(target);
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

    private void CheckBattleStatus()
    {
        if (!isBattleActive || isTransitioningWave)
            return;

        bool playerAlive = IsPlayerAlive();
        bool enemyAlive = IsTeamAlive(EnemyTeam);

        if (playerAlive && enemyAlive)
            return;

        isBattleActive = false;
        ResetTimeScale();
        StopBattleCoroutines();

        if (!playerAlive && !enemyAlive)
        {
            Debug.Log("ÉGALITÉ");
            StopAllCoroutines();
            if (!manualMode) SceneManager.LoadScene("GarageSceneTest");
        }
        else if (!playerAlive)
        {
            Debug.Log("DÉFAITE JOUEUR");
            StopAllCoroutines();
            if (!manualMode) SceneManager.LoadScene("GarageSceneTest");
        }
        else
        {
            bool hasNextWave = missionData != null && currentWaveIndex + 1 < missionData.WaveCount;

            if (hasNextWave)
            {
                StartCoroutine(NextWaveTransitionRoutine());
            }
            else
            {
                Debug.Log($"VICTOIRE JOUEUR : Toutes les vagues ({missionData?.WaveCount ?? 0}) ont été vaincues !");

                if (!manualMode && GlobalRuntimeDatas.Instance != null && missionData != null)
                {
                    GlobalRuntimeDatas.Instance.MarkMissionCompleted(missionData);
                    
                    if (missionData.MustUnlockSkillMenu)
                        GlobalRuntimeDatas.Instance.areSkillsUnlocked = true;
                    if (missionData.MustUnlockPaletteMenu)
                        GlobalRuntimeDatas.Instance.arePalettesUnlocked = true;
                    
                    GlobalRuntimeDatas.Instance.AddCurrency(missionData.Reward);
                }

                StopAllCoroutines();
                if (!manualMode) SceneManager.LoadScene("GarageSceneTest");
            }
        }
    }

    private IEnumerator NextWaveTransitionRoutine()
    {
        isTransitioningWave = true;

        int nextWaveIndex = currentWaveIndex + 1;

        if (waveFadeText != null)
            waveFadeText.text = $"Vague {nextWaveIndex + 1}";

        if (waveFadeImage != null)
            waveFadeImage.gameObject.SetActive(true);

        yield return FadeRoutine(0f, 1f);

        currentWaveIndex = nextWaveIndex;
        InitCurrentWave();

        if (waveHoldDuration > 0f)
            yield return new WaitForSecondsRealtime(waveHoldDuration);

        yield return FadeRoutine(1f, 0f);

        if (waveFadeImage != null)
            waveFadeImage.gameObject.SetActive(false);

        isTransitioningWave = false;
        StartBattle();
    }

    private IEnumerator FadeRoutine(float fromAlpha, float toAlpha)
    {
        if (fadeDuration <= 0f)
        {
            SetFadeAlpha(toAlpha);
            yield break;
        }

        float elapsed = 0f;
        SetFadeAlpha(fromAlpha);

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            SetFadeAlpha(Mathf.Lerp(fromAlpha, toAlpha, t));
            yield return null;
        }

        SetFadeAlpha(toAlpha);
    }

    private void SetFadeAlpha(float alpha)
    {
        if (waveFadeImage != null)
        {
            Color imageColor = waveFadeImage.color;
            imageColor.a = alpha;
            waveFadeImage.color = imageColor;
        }

        if (waveFadeText != null)
        {
            Color textColor = waveFadeText.color;
            textColor.a = alpha;
            waveFadeText.color = textColor;
        }
    }

    private bool IsPlayerAlive()
    {
        return PlayerEntity != null && !PlayerEntity.IsDead;
    }

    private bool IsTeamAlive(FightEntity[] team)
    {
        foreach (FightEntity entity in team)
        {
            if (entity != null && !entity.IsDead) return true;
        }
        return false;
    }

    public void SetManualEnemyTarget(int index)
    {
        if (!isBattleActive || index < 0 || index >= EnemyTeam.Length) return;
        if (EnemyTeam[index] == null || EnemyTeam[index].IsDead) return;

        isManualFocusActive = true;
        currentTargetEnemyIndex = index;

        if (focusIndicator != null && focusPositions.Length > index && focusPositions[index] != null)
        {
            focusIndicator.transform.position = focusPositions[index].position;
            focusIndicator.SetActive(true);
        }
    }

    public void ToggleCombatSpeed()
    {
        int nextSpeed = CombatSpeedMultiplier == 1 ? 2 : 1;
        SetCombatSpeed(nextSpeed);
    }

    public void SetCombatSpeed(int multiplier)
    {
        combatSpeedMultiplier = Mathf.Max(1, multiplier);
        ApplyCombatSpeed();
        UpdateSpeedButtonUI();
    }

    private void UpdateSpeedButtonUI()
    {
        if (speedButtonText != null)
            speedButtonText.text = $"x{CombatSpeedMultiplier}";
    }

    private void ApplyCombatSpeed()
    {
        Time.timeScale = isBattleActive ? CombatSpeedMultiplier : 1f;
    }

    private void ResetTimeScale()
    {
        Time.timeScale = 1f;
    }

    private void OnValidate()
    {
        combatSpeedMultiplier = Mathf.Max(1, combatSpeedMultiplier);

        if (Application.isPlaying)
        {
            ApplyCombatSpeed();
        }
    }

    private void OnDisable()
    {
        ResetTimeScale();
    }

    private void OnDestroy()
    {
        ResetTimeScale();
    }

    #region Debug ContextMenu

    [ContextMenu("Debug - Tuer tous les ennemis")]
    private void DebugKillAllEnemies()
    {
        KillTeam(EnemyTeam, "ennemis");
    }

    [ContextMenu("Debug - Tuer le joueur")]
    private void DebugKillPlayer()
    {
        KillTeam(PlayerTeam, "joueur");
    }

    private void KillTeam(FightEntity[] team, string teamLabel)
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[Debug] Ces boutons fonctionnent uniquement en mode Play.");
            return;
        }

        if (!isBattleActive || team == null)
        {
            Debug.LogWarning($"[Debug] Impossible de tuer le/les {teamLabel} : aucun combat actif.");
            return;
        }

        foreach (FightEntity entity in team)
        {
            if (!isBattleActive)
                break;

            if (entity != null && !entity.IsDead)
            {
                entity.TakeSkillDamage(entity.CurrentHp, null, false, true);
            }
        }
    }

    #endregion
}