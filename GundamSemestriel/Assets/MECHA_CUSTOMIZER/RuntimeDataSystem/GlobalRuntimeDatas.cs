using System;
using System.Collections.Generic;
using UnityEngine;

public class GlobalRuntimeDatas : MonoBehaviour
{
    public static GlobalRuntimeDatas Instance;

    public MechaTestProto[] mechas;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(this.gameObject);
        }
        else
        {
            Destroy(this.gameObject);
        }
    }
    
    
    #region Missions

public MissionData selectedMission;

private readonly List<MissionData> mainMissionsCatalog = new();
private readonly List<MissionData> farmMissionsCatalog = new();
private readonly List<MissionData> activeFarmMissions = new();
private readonly List<MissionData> completedMissions = new();
private bool missionsInitialized;

public IReadOnlyList<MissionData> ActiveFarmMissions => activeFarmMissions;
public IReadOnlyList<MissionData> CompletedMissions => completedMissions;

public void InitializeMissionsIfNeeded(
    IReadOnlyList<MissionData> mainMissions,
    IReadOnlyList<MissionData> farmMissions,
    int activeFarmSlotCount = 3)
{
    if (missionsInitialized) return;

    mainMissionsCatalog.Clear();
    if (mainMissions != null)
    {
        for (int i = 0; i < mainMissions.Count; i++)
        {
            if (mainMissions[i] != null && !mainMissionsCatalog.Contains(mainMissions[i]))
                mainMissionsCatalog.Add(mainMissions[i]);
        }
    }

    farmMissionsCatalog.Clear();
    if (farmMissions != null)
    {
        for (int i = 0; i < farmMissions.Count; i++)
        {
            if (farmMissions[i] != null && !farmMissionsCatalog.Contains(farmMissions[i]))
                farmMissionsCatalog.Add(farmMissions[i]);
        }
    }

    activeFarmMissions.Clear();
    FillActiveFarmMissions(activeFarmSlotCount);

    missionsInitialized = true;
}

public bool IsMissionCompleted(MissionData mission)
{
    return mission != null && completedMissions.Contains(mission);
}

public MissionData GetCurrentMainMission()
{
    for (int i = 0; i < mainMissionsCatalog.Count; i++)
    {
        if (!completedMissions.Contains(mainMissionsCatalog[i]))
            return mainMissionsCatalog[i];
    }

    return null;
}

public void MarkMissionCompleted(MissionData mission)
{
    if (mission == null) return;

    if (!completedMissions.Contains(mission))
    {
        completedMissions.Add(mission);
    }

    int farmSlotIndex = activeFarmMissions.IndexOf(mission);
    if (farmSlotIndex >= 0)
    {
        MissionData replacement = DrawRandomAvailableFarmMission();
        if (replacement != null)
        {
            activeFarmMissions[farmSlotIndex] = replacement;
        }
        else
        {
            activeFarmMissions.RemoveAt(farmSlotIndex);
        }
    }
}

private void FillActiveFarmMissions(int targetCount)
{
    while (activeFarmMissions.Count < targetCount)
    {
        MissionData drawn = DrawRandomAvailableFarmMission();
        if (drawn == null) break;

        activeFarmMissions.Add(drawn);
    }
}

private MissionData DrawRandomAvailableFarmMission()
{
    List<MissionData> candidates = new();

    for (int i = 0; i < farmMissionsCatalog.Count; i++)
    {
        MissionData candidate = farmMissionsCatalog[i];
        if (candidate == null) continue;
        if (completedMissions.Contains(candidate)) continue;
        if (activeFarmMissions.Contains(candidate)) continue;

        candidates.Add(candidate);
    }

    if (candidates.Count == 0)
        return null;

    int randomIndex = UnityEngine.Random.Range(0, candidates.Count);
    return candidates[randomIndex];
}

#endregion

public bool custoCheckedOneTime = false;

public bool areSkillsUnlocked = false;
public bool skillsCheckedOneTime = false;

public bool arePalettesUnlocked = false;
public bool palettesCheckedOneTime = false;

#region Currency

public event Action<int> OnCurrencyChanged;

[Header("Monnaie")]
[SerializeField, Min(0)] private int currency = 0;

public int Currency => currency;

public bool CanAfford(int amount)
{
    return amount <= 0 || currency >= amount;
}

public void AddCurrency(int amount)
{
    if (amount <= 0) return;

    currency += amount;
    OnCurrencyChanged?.Invoke(currency);
}

public bool TrySpendCurrency(int amount)
{
    if (amount < 0 || currency < amount)
        return false;

    if (amount == 0)
        return true;

    currency -= amount;
    OnCurrencyChanged?.Invoke(currency);
    return true;
}

public void SetCurrency(int amount)
{
    int clamped = Mathf.Max(0, amount);
    if (currency == clamped) return;

    currency = clamped;
    OnCurrencyChanged?.Invoke(currency);
}

#endregion

}
