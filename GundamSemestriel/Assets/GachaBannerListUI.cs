using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class GachaBannerListUI : MonoBehaviour
{
    public event Action<GachaBannerData, GachaRewardEntry> OnRewardPulled;

    [Header("Inventaire (utilise ses copies runtime en Play Mode)")]
    [SerializeField] private MechaInventory inventory;

    [Header("Bannières")]
    [SerializeField] private List<GachaBannerData> banners = new();
    [SerializeField] private bool moveCompletedToBottom = true;

    [Header("Scroller Vertical")]
    [SerializeField] private GachaBannerUI bannerPrefab;
    [SerializeField] private Transform contentContainer;
    [SerializeField] private ScrollRect scrollRect;

    [Header("Popup Info & Récompense")]
    [SerializeField] private PopupController popupController;
    [SerializeField] private string rewardPopupFormat = "Vous avez obtenu : {0}";

    [Header("Affichage Monnaie (Optionnel)")]
    [SerializeField] private TMP_Text currencyText;
    [SerializeField] private string currencyFormat = "{0}";

    [Header("Fade")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float fadeDuration = 0.25f;

    private readonly List<GachaBannerUI> spawnedCards = new();
    private readonly List<GachaBannerData> orderedBanners = new();
    private Coroutine fadeCoroutine;
    private bool isCurrencySubscribed;

    private void Awake()
    {
        EnsureCanvasGroup();
    }

    private void OnEnable()
    {
        SubscribeCurrency();
    }

    private void Start()
    {
        SubscribeCurrency();
        RefreshBanners(resetScroll: true);
    }

    private void OnDisable()
    {
        UnsubscribeCurrency();
    }

    private void OnDestroy()
    {
        UnsubscribeCurrency();

        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null)
            {
                spawnedCards[i].OnPullClicked -= HandlePullClicked;
                spawnedCards[i].OnInfoClicked -= HandleInfoClicked;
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

    private void SubscribeCurrency()
    {
        if (isCurrencySubscribed || GlobalRuntimeDatas.Instance == null) return;

        GlobalRuntimeDatas.Instance.OnCurrencyChanged += HandleCurrencyChanged;
        isCurrencySubscribed = true;
    }

    private void UnsubscribeCurrency()
    {
        if (!isCurrencySubscribed) return;

        if (GlobalRuntimeDatas.Instance != null)
            GlobalRuntimeDatas.Instance.OnCurrencyChanged -= HandleCurrencyChanged;

        isCurrencySubscribed = false;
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

        SubscribeCurrency();
        RefreshBanners(resetScroll: true);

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

    public void RefreshBanners(bool resetScroll = false)
    {
        UpdateCurrencyDisplay();

        if (bannerPrefab == null || contentContainer == null)
        {
            Debug.LogError($"[{nameof(GachaBannerListUI)}] Prefab ou Content manquant.", this);
            return;
        }

        BuildOrderedBannerList();

        while (spawnedCards.Count < orderedBanners.Count)
        {
            GachaBannerUI card = Instantiate(bannerPrefab, contentContainer);
            card.OnPullClicked += HandlePullClicked;
            card.OnInfoClicked += HandleInfoClicked;
            spawnedCards.Add(card);
        }

        for (int i = 0; i < orderedBanners.Count; i++)
        {
            GachaBannerData banner = orderedBanners[i];
            bool isCompleted = !banner.HasAvailableRewards(inventory);
            bool canAfford = CanAffordBanner(banner);

            GachaBannerUI card = spawnedCards[i];
            card.gameObject.SetActive(true);
            card.transform.SetSiblingIndex(i);
            card.LoadBanner(banner, isCompleted, canAfford);
        }

        for (int i = orderedBanners.Count; i < spawnedCards.Count; i++)
        {
            spawnedCards[i].gameObject.SetActive(false);
        }

        if (resetScroll)
            ResetScrollToTop();
    }

    private void UpdateCurrencyDisplay()
    {
        if (currencyText == null) return;

        int currentCurrency = GlobalRuntimeDatas.Instance != null ? GlobalRuntimeDatas.Instance.Currency : 0;
        currencyText.text = string.Format(currencyFormat, currentCurrency);
    }

    private bool CanAffordBanner(GachaBannerData banner)
    {
        if (banner == null) return false;

        if (GlobalRuntimeDatas.Instance == null)
        {
            Debug.LogWarning($"[{nameof(GachaBannerListUI)}] GlobalRuntimeDatas.Instance est null : impossible de vérifier la monnaie.", this);
            return false;
        }

        return GlobalRuntimeDatas.Instance.CanAfford(banner.PullPrice);
    }

    private void BuildOrderedBannerList()
    {
        orderedBanners.Clear();

        if (!moveCompletedToBottom || inventory == null)
        {
            for (int i = 0; i < banners.Count; i++)
            {
                if (banners[i] != null)
                    orderedBanners.Add(banners[i]);
            }
            return;
        }

        for (int i = 0; i < banners.Count; i++)
        {
            GachaBannerData banner = banners[i];
            if (banner != null && banner.HasAvailableRewards(inventory))
                orderedBanners.Add(banner);
        }

        for (int i = 0; i < banners.Count; i++)
        {
            GachaBannerData banner = banners[i];
            if (banner != null && !banner.HasAvailableRewards(inventory))
                orderedBanners.Add(banner);
        }
    }

    public void ResetScrollToTop()
    {
        if (scrollRect == null) return;

        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 1f;
    }

    private void HandleCurrencyChanged(int _)
    {
        RefreshBanners(resetScroll: false);
    }

    private void HandlePullClicked(GachaBannerData banner)
    {
        if (banner == null || inventory == null)
        {
            Debug.LogWarning($"[{nameof(GachaBannerListUI)}] Bannière ou MechaInventory manquant.", this);
            return;
        }

        if (GlobalRuntimeDatas.Instance == null)
        {
            Debug.LogWarning($"[{nameof(GachaBannerListUI)}] GlobalRuntimeDatas.Instance est null : pull annulé.", this);
            return;
        }

        if (!banner.TryGetNextAvailableReward(inventory, out GachaRewardEntry nextReward))
        {
            RefreshBanners(resetScroll: false);
            return;
        }

        if (!GlobalRuntimeDatas.Instance.CanAfford(banner.PullPrice))
        {
            RefreshBanners(resetScroll: false);
            return;
        }

        // On ajoute d'abord à l'inventaire runtime avant de débiter pour éviter de perdre la monnaie en cas d'échec
        if (!nextReward.TryAddTo(inventory))
            return;

        GlobalRuntimeDatas.Instance.TrySpendCurrency(banner.PullPrice);

        Debug.Log($"[Gacha] Pull sur '{banner.Title}' (-{banner.PullPrice}) -> '{nextReward.GetDisplayName()}' ajouté à l'inventaire runtime.");

        // Si le prix est 0, OnCurrencyChanged n'est pas déclenché : on force quand même le refresh
        if (banner.PullPrice == 0)
            RefreshBanners(resetScroll: false);

        if (popupController != null)
        {
            string message = string.Format(rewardPopupFormat, nextReward.GetDisplayName());
            popupController.ShowPopup(message, GetRewardIcon(nextReward));
        }

        OnRewardPulled?.Invoke(banner, nextReward);
    }

    private void HandleInfoClicked(GachaBannerData banner)
    {
        if (banner == null) return;

        if (popupController == null)
        {
            Debug.LogWarning($"[{nameof(GachaBannerListUI)}] PopupController non assigné sur {gameObject.name}.", this);
            return;
        }

        popupController.ShowPopup(banner.InfoDescription, banner.InfoIcon);
    }

    private static Sprite GetRewardIcon(GachaRewardEntry entry)
    {
        return entry.Reward switch
        {
            SkillData skill => skill.Icon,
            ColorPaletteData palette => palette.sprite,
            _ => null
        };
    }
}