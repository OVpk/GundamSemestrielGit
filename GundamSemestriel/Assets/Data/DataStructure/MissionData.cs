using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class WaveData
{
    public const int MaxEnemiesPerWave = 3;

    [SerializeField] private EnemyData[] enemies = new EnemyData[MaxEnemiesPerWave];

    public EnemyData[] Enemies => enemies;

    public void EnforceMaxSize()
    {
        if (enemies == null)
        {
            enemies = new EnemyData[MaxEnemiesPerWave];
        }
        else if (enemies.Length > MaxEnemiesPerWave)
        {
            Array.Resize(ref enemies, MaxEnemiesPerWave);
        }
    }
}

[CreateAssetMenu(menuName = "Data/Mission/Mission")]
public class MissionData : ScriptableObject
{
    [Header("Infos Mission")]
    [SerializeField] private string missionName;

    [Header("Vagues (max 3 ennemis par vague)")]
    [SerializeField] private List<WaveData> waves = new();

    public string MissionName => missionName;
    public IReadOnlyList<WaveData> Waves => waves;
    public int WaveCount => waves != null ? waves.Count : 0;

    private void OnValidate()
    {
        if (waves == null) return;

        foreach (WaveData wave in waves)
        {
            wave?.EnforceMaxSize();
        }
    }
}