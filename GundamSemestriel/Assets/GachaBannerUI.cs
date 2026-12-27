using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GachaBannerUI : MonoBehaviour
{
    public event Action<GachaBannerData> OnPullClicked;
    public event Action<GachaBannerData> OnInfoClicked;

    [Header("Data")]
    [SerializeField] private GachaBannerData bannerData;

    [Header("Références UI")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image bannerVisualImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Button pullButton;
    [SerializeField] private Button infoButton;

    [Header("Visuel Prix Insuffisant")]
    [SerializeField] private bool tintPriceWhenUnaffordable = true;
    [SerializeField] private Color unaffordablePriceColor = Color.red;

    [Header("Visuel Bannière Complétée")]
    [SerializeField] private GameObject completedOverlay;
    [Range(0f, 1f)]
    [SerializeField] private float completedDesaturation = 0.65f;
    [Range(0f, 1f)]
    [SerializeField] private float completedBrightness = 0.72f;

    [Header("Formatage")]
    [SerializeField] private string priceFormat = "{0}";

    private readonly List<Graphic> cachedGraphics = new();
    private readonly List<Color> cachedOriginalColors = new();
    private Color originalPriceColor = Color.white;
    private bool graphicsCached;

    private void Awake()
    {
        if (pullButton != null)
            pullButton.onClick.AddListener(HandlePullClicked);

        if (infoButton != null)
            infoButton.onClick.AddListener(HandleInfoClicked);

        EnsureGraphicsCached();
    }

    private void OnDestroy()
    {
        if (pullButton != null)
            pullButton.onClick.RemoveListener(HandlePullClicked);

        if (infoButton != null)
            infoButton.onClick.RemoveListener(HandleInfoClicked);
    }

    public void LoadBanner(GachaBannerData data, bool isCompleted, bool canAfford)
    {
        bannerData = data;

        if (data == null)
        {
            Debug.LogWarning($"[{nameof(GachaBannerUI)}] Aucune GachaBannerData fournie sur {gameObject.name}.", this);
            return;
        }

        if (backgroundImage != null)
        {
            backgroundImage.sprite = data.BackgroundSprite;
            backgroundImage.enabled = data.BackgroundSprite != null;
        }

        if (bannerVisualImage != null)
        {
            bannerVisualImage.sprite = data.BannerImage;
            bannerVisualImage.enabled = data.BannerImage != null;
        }

        if (titleText != null)
            titleText.text = data.Title;

        if (priceText != null)
            priceText.text = string.Format(priceFormat, data.PullPrice);

        ApplyStateVisual(isCompleted, canAfford);
    }

    private void EnsureGraphicsCached()
    {
        if (graphicsCached) return;

        cachedGraphics.Clear();
        cachedOriginalColors.Clear();

        if (priceText != null)
            originalPriceColor = priceText.color;

        Graphic[] graphics = GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic g = graphics[i];
            if (g == null) continue;

            if (completedOverlay != null && g.transform.IsChildOf(completedOverlay.transform))
                continue;

            cachedGraphics.Add(g);
            cachedOriginalColors.Add(g.color);
        }

        graphicsCached = true;
    }

    private void ApplyStateVisual(bool isCompleted, bool canAfford)
    {
        EnsureGraphicsCached();

        for (int i = 0; i < cachedGraphics.Count; i++)
        {
            Graphic g = cachedGraphics[i];
            if (g == null) continue;

            Color baseColor = cachedOriginalColors[i];
            if (isCompleted)
            {
                float gray = baseColor.grayscale * completedBrightness;
                Color grayColor = new Color(gray, gray, gray, baseColor.a);
                g.color = Color.Lerp(baseColor, grayColor, completedDesaturation);
            }
            else
            {
                g.color = baseColor;
            }
        }

        if (!isCompleted && priceText != null && tintPriceWhenUnaffordable)
        {
            priceText.color = canAfford ? originalPriceColor : unaffordablePriceColor;
        }

        if (completedOverlay != null)
            completedOverlay.SetActive(isCompleted);

        if (pullButton != null)
            pullButton.interactable = !isCompleted && canAfford;
    }

    private void HandlePullClicked()
    {
        if (bannerData != null)
            OnPullClicked?.Invoke(bannerData);
    }

    private void HandleInfoClicked()
    {
        if (bannerData != null)
            OnInfoClicked?.Invoke(bannerData);
    }
}