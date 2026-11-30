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

    [Header("Mode Solo")]
    public bool singleMecha = false;

    [Header("Équipe Joueur")]
    [SerializeField] private MechaTestProto[] playerMechas = new MechaTestProto[3];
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

    public FightEntity[] PlayerTeam { get; private set; } = new FightEntity[3];
    public FightEntity[] EnemyTeam { get; private set; } = new FightEntity[3];
    public bool IsBattleActive => isBattleActive;
    public int CurrentWaveNumber => currentWaveIndex + 1;
    public int ActivePlayerMechaCount =>
        playerMechas == null ? 0 : (singleMecha ? Mathf.Min(1, playerMechas.Length) : playerMechas.Length);
    
    public int CombatSpeedMultiplier => Mathf.Max(1, combatSpeedMultiplier);

    private readonly GameObject[] spawnedEnemyVisuals = new GameObject[3];
    private readonly List<Coroutine> battleCoroutines = new();

    private int currentWaveIndex;
    private int currentTargetEnemyIndex;
    private int currentTargetPlayerIndex;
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

        ApplySingleMechaState();

        if (!manualMode && GlobalRuntimeDatas.Instance != null)
            LoadPlayerDatas();

        InitPlayerTeam();

        currentWaveIndex = 0;
        isTransitioningWave = false;
        InitCurrentWave();

        SelectRandomTarget(PlayerTeam, ref currentTargetPlayerIndex);

        OnFMReady?.Invoke(); //ETHAN
    }

    private void ApplySingleMechaState()
    {
        if (!singleMecha || playerMechas == null) return;

        for (int i = 1; i < playerMechas.Length; i++)
        {
            if (playerMechas[i] != null)
            {
                playerMechas[i].gameObject.SetActive(false);
            }
        }
    }

    private void LoadPlayerDatas()
    {
        if (playerMechas == null || GlobalRuntimeDatas.Instance?.mechas == null) return;

        int count = Mathf.Min(ActivePlayerMechaCount, GlobalRuntimeDatas.Instance.mechas.Length);
        for (int i = 0; i < count; i++)
        {
            MechaTestProto currentMecha = playerMechas[i];
            MechaTestProto mechaToLoad = GlobalRuntimeDatas.Instance.mechas[i];
            if (currentMecha == null || mechaToLoad == null) continue;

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
        if (playerMechas == null) return;

        int activeCount = Mathf.Min(ActivePlayerMechaCount, PlayerTeam.Length);

        for (int i = 0; i < PlayerTeam.Length; i++)
        {
            if (PlayerTeam[i] != null)
            {
                PlayerTeam[i].OnDeath -= HandlePlayerDeath;
                PlayerTeam[i] = null;
            }

            if (i < activeCount && playerMechas[i]?.BaseData != null)
            {
                var runtimeData = new EntityRuntimeData(playerMechas[i].BaseData, playerMechas[i].Modules);
                PlayerTeam[i] = new FightEntity(runtimeData, playerMechas[i].name, playerMechas[i].EquippedSkill);
                PlayerTeam[i].OnDeath += HandlePlayerDeath;
            }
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
        if (mecha == null || playerMechas == null) return null;

        int count = Mathf.Min(ActivePlayerMechaCount, PlayerTeam.Length);
        for (int i = 0; i < count; i++)
        {
            if (playerMechas[i] == mecha)
                return PlayerTeam[i];
        }
        return null;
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
        if (!IsTeamAlive(PlayerTeam) || !IsTeamAlive(EnemyTeam))
            return;

        isBattleActive = true;
        ApplyCombatSpeed();

        StartTeamCoroutines(PlayerTeam, true);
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

            SelectRandomTarget(PlayerTeam, ref currentTargetPlayerIndex);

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

        bool playerAlive = IsTeamAlive(PlayerTeam);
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

    [ContextMenu("Debug - Tuer tous les joueurs")]
    private void DebugKillAllPlayers()
    {
        KillTeam(PlayerTeam, "joueurs");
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
            Debug.LogWarning($"[Debug] Impossible de tuer les {teamLabel} : aucun combat actif.");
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