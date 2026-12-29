using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MissionUI : MonoBehaviour
{
    public event Action<MissionData> OnClicked;
    public event Action<MissionIconData> OnIconClicked;

    [Header("Data")]
    [SerializeField] private MissionData missionData;

    [Header("Références UI")]
    [SerializeField] private Button selectButton;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Image missionVisualImage;
    [SerializeField] private Image icon1Image;
    [SerializeField] private Button icon1Button;
    [SerializeField] private Image icon2Image;
    [SerializeField] private Button icon2Button;
    [SerializeField] private Image icon3Image;
    [SerializeField] private Button icon3Button;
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
    private bool iconButtonsBound;

    private void Awake()
    {
        if (selectButton == null)
            selectButton = GetComponent<Button>();

        if (selectButton != null)
            selectButton.onClick.AddListener(HandleButtonClicked);

        EnsureIconButtonsBound();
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

        if (icon1Button != null)
            icon1Button.onClick.RemoveListener(HandleIcon1Clicked);

        if (icon2Button != null)
            icon2Button.onClick.RemoveListener(HandleIcon2Clicked);

        if (icon3Button != null)
            icon3Button.onClick.RemoveListener(HandleIcon3Clicked);
    }

    public void LoadMission(MissionData data, bool isCompleted = false, bool allowReplay = true)
    {
        EnsureIconButtonsBound();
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

        SetIcon(icon1Image, icon1Button, data.Icon1);
        SetIcon(icon2Image, icon2Button, data.Icon2);
        SetIcon(icon3Image, icon3Button, data.Icon3);

        if (rewardText != null)
            rewardText.text = string.Format(rewardFormat, data.Reward);

        ApplyCompletedVisual(isCompleted, allowReplay);
    }

    private void EnsureIconButtonsBound()
    {
        if (iconButtonsBound) return;

        BindIconButton(ref icon1Image, ref icon1Button, HandleIcon1Clicked);
        BindIconButton(ref icon2Image, ref icon2Button, HandleIcon2Clicked);
        BindIconButton(ref icon3Image, ref icon3Button, HandleIcon3Clicked);

        iconButtonsBound = true;
    }

    private static void BindIconButton(ref Image targetImage, ref Button targetButton, UnityAction callback)
    {
        if (targetButton == null && targetImage != null)
            targetButton = targetImage.GetComponent<Button>();

        if (targetImage == null && targetButton != null)
            targetImage = targetButton.image != null ? targetButton.image : targetButton.GetComponent<Image>();

        if (targetButton != null)
            targetButton.onClick.AddListener(callback);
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

    private void HandleIcon1Clicked()
    {
        if (missionData != null)
            EmitIconClick(missionData.Icon1);
    }

    private void HandleIcon2Clicked()
    {
        if (missionData != null)
            EmitIconClick(missionData.Icon2);
    }

    private void HandleIcon3Clicked()
    {
        if (missionData != null)
            EmitIconClick(missionData.Icon3);
    }

    private void EmitIconClick(MissionIconData iconData)
    {
        if (!iconData.HasSprite) return;
        OnIconClicked?.Invoke(iconData);
    }

    private static void SetIcon(Image targetImage, Button targetButton, MissionIconData iconData)
    {
        if (targetImage == null && targetButton == null) return;

        bool hasSprite = iconData.HasSprite;
        GameObject rootObject = targetButton != null ? targetButton.gameObject : targetImage.gameObject;
        rootObject.SetActive(hasSprite);

        if (targetImage != null)
        {
            targetImage.sprite = iconData.Sprite;
            targetImage.enabled = hasSprite;
        }
    }
}