using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MissionUI : MonoBehaviour
{
    public event Action<MissionData> OnClicked;

    [Header("Data")]
    [SerializeField] private MissionData missionData;

    [Header("Références UI")]
    [SerializeField] private Button selectButton;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Image missionVisualImage;
    [SerializeField] private Image icon1Image;
    [SerializeField] private Image icon2Image;
    [SerializeField] private Image icon3Image;
    [SerializeField] private TMP_Text rewardText;

    [Header("Visuel Mission Terminée")]
    [SerializeField] private GameObject completedOverlay;
    [Range(0f, 1f)]
    [SerializeField] private float completedDesaturation = 0.65f;
    [Range(0f, 1f)]
    [SerializeField] private float completedBrightness = 0.72f;

    [Header("Formatage")]
    [SerializeField] private string rewardFormat = "{0}";

    private readonly List<Graphic> cachedGraphics = new();
    private readonly List<Color> cachedOriginalColors = new();
    private bool graphicsCached;

    private void Awake()
    {
        if (selectButton == null)
            selectButton = GetComponent<Button>();

        if (selectButton != null)
            selectButton.onClick.AddListener(HandleButtonClicked);

        EnsureGraphicsCached();
    }

    private void Start()
    {
        if (missionData != null)
        {
            LoadMission(missionData);
        }
    }

    private void OnDestroy()
    {
        if (selectButton != null)
            selectButton.onClick.RemoveListener(HandleButtonClicked);
    }

    public void LoadMission(MissionData data, bool isCompleted = false, bool allowReplay = true)
    {
        missionData = data;

        if (data == null)
        {
            Debug.LogWarning($"[{nameof(MissionUI)}] Aucune MissionData fournie sur {gameObject.name}.", this);
            return;
        }

        if (titleText != null)
            titleText.text = data.MissionName;

        if (missionVisualImage != null)
        {
            missionVisualImage.sprite = data.Visual;
            missionVisualImage.enabled = data.Visual != null;
        }

        SetIcon(icon1Image, data.Icon1);
        SetIcon(icon2Image, data.Icon2);
        SetIcon(icon3Image, data.Icon3);

        if (rewardText != null)
            rewardText.text = string.Format(rewardFormat, data.Reward);

        ApplyCompletedVisual(isCompleted, allowReplay);
    }

    private void EnsureGraphicsCached()
    {
        if (graphicsCached) return;

        cachedGraphics.Clear();
        cachedOriginalColors.Clear();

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

    private void ApplyCompletedVisual(bool isCompleted, bool allowReplay)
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

        if (completedOverlay != null)
            completedOverlay.SetActive(isCompleted);

        if (selectButton != null)
            selectButton.interactable = !isCompleted || allowReplay;
    }

    private void HandleButtonClicked()
    {
        if (missionData != null)
            OnClicked?.Invoke(missionData);
    }

    private void SetIcon(Image targetImage, Sprite sprite)
    {
        if (targetImage == null) return;

        bool hasSprite = sprite != null;
        targetImage.gameObject.SetActive(hasSprite);

        if (hasSprite)
            targetImage.sprite = sprite;
    }
}