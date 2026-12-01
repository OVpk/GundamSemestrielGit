using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MissionUI : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private MissionData missionData;

    [Header("Références UI")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Image missionVisualImage;
    [SerializeField] private Image icon1Image;
    [SerializeField] private Image icon2Image;
    [SerializeField] private Image icon3Image;
    [SerializeField] private TMP_Text rewardText;

    [Header("Formatage")]
    [SerializeField] private string rewardFormat = "{0}";

    private void Start()
    {
        if (missionData != null)
        {
            LoadMission(missionData);
        }
    }

    public void LoadMission(MissionData data)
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