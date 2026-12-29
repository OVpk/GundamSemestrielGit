using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class SwipeHintUI : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private Image previousArrow;
    [SerializeField] private Image nextArrow;

    [Header("Paramètres de Fade")]
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private float arrowFadeDuration = 0.15f;

    private void Awake()
    {
        EnsureCanvasGroup();
    }

    private void OnDestroy()
    {
        canvasGroup?.DOKill();
        previousArrow?.DOKill();
        nextArrow?.DOKill();
    }

    private void EnsureCanvasGroup()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }

    public void Show(string message = null)
    {
        EnsureCanvasGroup();

        if (hintText != null && message != null)
            hintText.text = message;

        gameObject.SetActive(true);
        canvasGroup.DOKill();
        canvasGroup.DOFade(1f, fadeDuration).SetEase(Ease.OutQuad);
    }

    public void Hide()
    {
        if (!gameObject.activeSelf)
            return;

        EnsureCanvasGroup();
        canvasGroup.DOKill();
        canvasGroup.DOFade(0f, fadeDuration)
            .SetEase(Ease.InQuad)
            .OnComplete(() => gameObject.SetActive(false));
    }

    public void HideImmediate()
    {
        EnsureCanvasGroup();
        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
            canvasGroup.alpha = 0f;
        }
        gameObject.SetActive(false);
    }

    public void UpdateArrows(int currentIndex, int totalCount, bool isLooping = false, bool instant = false)
    {
        bool canGoPrev = totalCount > 1 && (isLooping || currentIndex > 0);
        bool canGoNext = totalCount > 1 && (isLooping || currentIndex < totalCount - 1);

        SetArrowAlpha(previousArrow, canGoPrev ? 1f : 0f, instant);
        SetArrowAlpha(nextArrow, canGoNext ? 1f : 0f, instant);
    }

    private void SetArrowAlpha(Image arrow, float targetAlpha, bool instant)
    {
        if (arrow == null) return;

        arrow.DOKill();
        if (instant)
        {
            Color c = arrow.color;
            c.a = targetAlpha;
            arrow.color = c;
        }
        else
        {
            arrow.DOFade(targetAlpha, arrowFadeDuration).SetEase(Ease.OutQuad);
        }
    }
}