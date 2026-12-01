using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MissionListUI : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private MissionUI missionPrefab;
    [SerializeField] private Transform contentContainer;
    [SerializeField] private ScrollRect scrollRect;

    [SerializeField] private List<MissionData> initialMissions = new();

    private readonly List<MissionUI> spawnedCards = new();

    private void Start()
    {
        if (initialMissions.Count > 0)
        {
            Populate(initialMissions);
        }
    }

    public void Populate(IReadOnlyList<MissionData> missions)
    {
        if (missionPrefab == null || contentContainer == null)
        {
            Debug.LogError($"[{nameof(MissionListUI)}] Prefab ou Content manquant.", this);
            return;
        }

        int targetCount = missions != null ? missions.Count : 0;

        while (spawnedCards.Count < targetCount)
        {
            MissionUI card = Instantiate(missionPrefab, contentContainer);
            spawnedCards.Add(card);
        }

        for (int i = 0; i < spawnedCards.Count; i++)
        {
            bool shouldBeActive = i < targetCount;
            spawnedCards[i].gameObject.SetActive(shouldBeActive);

            if (shouldBeActive)
            {
                spawnedCards[i].LoadMission(missions[i]);
            }
        }

        ResetScrollToTop();
    }

    public void ResetScrollToTop()
    {
        if (scrollRect == null) return;

        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 1f;
    }
}