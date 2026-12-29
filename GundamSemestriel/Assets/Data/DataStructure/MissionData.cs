using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct MissionIconData
{
    [SerializeField] private Sprite sprite;
    [SerializeField, TextArea(2, 4)] private string description;

    public Sprite Sprite => sprite;
    public string Description => description;
    public bool HasSprite => sprite != null;

    public MissionIconData(Sprite sprite, string description = "")
    {
        this.sprite = sprite;
        this.description = description;
    }
}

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

    [Header("Visuel global de la mission")]
    [SerializeField] private Sprite visual;

    [Header("Icones indicatives")]
    [SerializeField] private MissionIconData icon1Data;
    [SerializeField] private MissionIconData icon2Data;
    [SerializeField] private MissionIconData icon3Data;

    [Header("Reward")]
    [SerializeField] private int reward;

    [Header("Vagues (max 3 ennemis par vague)")]
    [SerializeField] private List<WaveData> waves = new();

    [Header("DEBLOQUE QQCHOSE ?")]
    [SerializeField] private bool mustUnlockSkillMenu;
    [SerializeField] private bool mustUnlockPaletteMenu;

    public string MissionName => missionName;
    public Sprite Visual => visual;
    public MissionIconData Icon1 => icon1Data;
    public MissionIconData Icon2 => icon2Data;
    public MissionIconData Icon3 => icon3Data;
    public int Reward => reward;
    public IReadOnlyList<WaveData> Waves => waves;
    public int WaveCount => waves != null ? waves.Count : 0;

    public bool MustUnlockSkillMenu => mustUnlockSkillMenu;
    public bool MustUnlockPaletteMenu => mustUnlockPaletteMenu;

    private void OnValidate()
    {
        if (waves == null) return;

        foreach (WaveData wave in waves)
        {
            wave?.EnforceMaxSize();
        }
    }
}