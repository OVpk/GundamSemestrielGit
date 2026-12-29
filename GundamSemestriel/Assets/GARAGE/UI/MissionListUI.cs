using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class MissionListUI : MonoBehaviour
{
    public event Action<MissionData> OnMissionSelected;

    [Header("Mission Principale (Slot déjà placé dans la scène)")]
    [SerializeField] private MissionUI mainMissionCard;
    [SerializeField] private List<MissionData> mainMissions = new();

    [Header("Missions de Farm (en vrac)")]
    [SerializeField] private List<MissionData> farmMissions = new();
    [Min(1)]
    [SerializeField] private int activeFarmMissionCount = 3;

    [Header("Scroller Vertical")]
    [SerializeField] private MissionUI missionPrefab;
    [SerializeField] private Transform contentContainer;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private bool allowReplayCompletedMissions = true;

    [Header("Popup Info Icône")]
    [SerializeField] private PopupController popupController;

    [Header("Fade")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float fadeDuration = 0.25f;

    private readonly List<MissionUI> spawnedCards = new();
    private Coroutine fadeCoroutine;
    private bool isMainCardSubscribed;

    private void Awake()
    {
        EnsureCanvasGroup();
        EnsureMainCardSubscribed();
    }

    private void Start()
    {
        RefreshMissions();
    }

    private void OnDestroy()
    {
        if (mainMissionCard != null && isMainCardSubscribed)
        {
            mainMissionCard.OnClicked -= HandleCardClicked;
            mainMissionCard.OnIconClicked -= HandleIconClicked;
            isMainCardSubscribed = false;
        }

        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null)
            {
                spawnedCards[i].OnClicked -= HandleCardClicked;
                spawnedCards[i].OnIconClicked -= HandleIconClicked;
            }
        }
    }

    private CanvasGroup EnsureCanvasGroup()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        return canvasGroup;
    }

    private void EnsureMainCardSubscribed()
    {
        if (mainMissionCard == null || isMainCardSubscribed) return;

        mainMissionCard.OnClicked += HandleCardClicked;
        mainMissionCard.OnIconClicked += HandleIconClicked;
        isMainCardSubscribed = true;
    }

    public void Show()
    {
        CanvasGroup cg = EnsureCanvasGroup();

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        if (!gameObject.activeSelf)
        {
            cg.alpha = 0f;
            gameObject.SetActive(true);
        }

        EnsureMainCardSubscribed();
        RefreshMissions();

        cg.interactable = true;
        cg.blocksRaycasts = true;

        fadeCoroutine = StartCoroutine(FadeRoutine(1f, disableOnComplete: false));
    }

    public void Hide()
    {
        if (!gameObject.activeSelf) return;

        CanvasGroup cg = EnsureCanvasGroup();
        cg.interactable = false;
        cg.blocksRaycasts = false;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeRoutine(0f, disableOnComplete: true));
    }

    public void HideImmediate()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        CanvasGroup cg = EnsureCanvasGroup();
        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;
        gameObject.SetActive(false);
    }

    private IEnumerator FadeRoutine(float targetAlpha, bool disableOnComplete)
    {
        CanvasGroup cg = EnsureCanvasGroup();
        float startAlpha = cg.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = fadeDuration > 0f ? Mathf.Clamp01(elapsed / fadeDuration) : 1f;
            cg.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            yield return null;
        }

        cg.alpha = targetAlpha;
        fadeCoroutine = null;

        if (disableOnComplete)
            gameObject.SetActive(false);
    }

    public void RefreshMissions()
    {
        MissionData currentMainMission = null;
        IReadOnlyList<MissionData> activeFarms;
        IReadOnlyList<MissionData> completed;

        if (GlobalRuntimeDatas.Instance != null)
        {
            GlobalRuntimeDatas.Instance.InitializeMissionsIfNeeded(mainMissions, farmMissions, activeFarmMissionCount);
            currentMainMission = GlobalRuntimeDatas.Instance.GetCurrentMainMission();
            activeFarms = GlobalRuntimeDatas.Instance.ActiveFarmMissions;
            completed = GlobalRuntimeDatas.Instance.CompletedMissions;
        }
        else
        {
            Debug.LogWarning($"[{nameof(MissionListUI)}] GlobalRuntimeDatas.Instance est null : affichage local sans persistance.", this);
            currentMainMission = mainMissions.Count > 0 ? mainMissions[0] : null;
            int fallbackCount = Mathf.Min(activeFarmMissionCount, farmMissions.Count);
            activeFarms = farmMissions.GetRange(0, fallbackCount);
            completed = Array.Empty<MissionData>();
        }

        UpdateMainMissionCard(currentMainMission);
        PopulateScroller(activeFarms, completed);
    }

    private void UpdateMainMissionCard(MissionData currentMainMission)
    {
        if (mainMissionCard == null) return;

        bool hasMainMission = currentMainMission != null;
        mainMissionCard.gameObject.SetActive(hasMainMission);

        if (hasMainMission)
        {
            mainMissionCard.LoadMission(currentMainMission, isCompleted: false);
        }
    }

    private void PopulateScroller(IReadOnlyList<MissionData> activeFarms, IReadOnlyList<MissionData> completed)
    {
        if (missionPrefab == null || contentContainer == null)
        {
            Debug.LogError($"[{nameof(MissionListUI)}] Prefab ou Content manquant.", this);
            return;
        }

        int activeCount = activeFarms != null ? activeFarms.Count : 0;
        int completedCount = completed != null ? completed.Count : 0;
        int totalCount = activeCount + completedCount;

        while (spawnedCards.Count < totalCount)
        {
            MissionUI card = Instantiate(missionPrefab, contentContainer);
            card.OnClicked += HandleCardClicked;
            card.OnIconClicked += HandleIconClicked;
            spawnedCards.Add(card);
        }

        int cardIndex = 0;

        // Haut du scroller : les 3 missions de farm actives
        for (int i = 0; i < activeCount; i++)
        {
            MissionUI card = spawnedCards[cardIndex];
            card.gameObject.SetActive(true);
            card.transform.SetSiblingIndex(cardIndex);
            card.LoadMission(activeFarms[i], isCompleted: false);
            cardIndex++;
        }

        // Bas du scroller : toutes les missions déjà gagnées (principales + farm), grisées
        for (int i = 0; i < completedCount; i++)
        {
            MissionUI card = spawnedCards[cardIndex];
            card.gameObject.SetActive(true);
            card.transform.SetSiblingIndex(cardIndex);
            card.LoadMission(completed[i], isCompleted: true, allowReplay: allowReplayCompletedMissions);
            cardIndex++;
        }

        for (int i = cardIndex; i < spawnedCards.Count; i++)
        {
            spawnedCards[i].gameObject.SetActive(false);
        }

        ResetScrollToTop();
    }

    public void ResetScrollToTop()
    {
        if (scrollRect == null) return;

        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 1f;
    }

    private void HandleCardClicked(MissionData mission)
    {
        OnMissionSelected?.Invoke(mission);
    }

    private void HandleIconClicked(MissionIconData iconData)
    {
        if (popupController == null)
        {
            Debug.LogWarning($"[{nameof(MissionListUI)}] PopupController non assigné sur {gameObject.name}.", this);
            return;
        }

        popupController.ShowPopup(iconData.Description, iconData.Sprite);
    }
}