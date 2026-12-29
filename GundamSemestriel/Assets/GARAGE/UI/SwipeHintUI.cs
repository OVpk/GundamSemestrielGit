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

    private bool isCanvasFullyVisible;

    private void Awake()
    {
        EnsureCanvasGroup();
        isCanvasFullyVisible = gameObject.activeInHierarchy && canvasGroup != null && canvasGroup.alpha >= 0.999f;
        RefreshInteractivity();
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
    }

    private void SetCanvasInteractable(bool interactable)
    {
        if (canvasGroup == null) return;

        canvasGroup.interactable = interactable;
        canvasGroup.blocksRaycasts = interactable;
    }

    private void SetArrowInteractable(Image arrow, bool interactable)
    {
        if (arrow == null) return;

        arrow.raycastTarget = interactable;

        if (arrow.TryGetComponent(out Button button))
            button.interactable = interactable;
    }

    private bool IsArrowReady(Image arrow)
    {
        return arrow != null
            && arrow.gameObject.activeInHierarchy
            && arrow.raycastTarget
            && arrow.color.a >= 0.999f;
    }

    private void RefreshInteractivity()
    {
        bool anyArrowReady = IsArrowReady(previousArrow) || IsArrowReady(nextArrow);
        SetCanvasInteractable(isCanvasFullyVisible && anyArrowReady);
    }

    public void Show(string message = null)
    {
        EnsureCanvasGroup();

        if (hintText != null && message != null)
            hintText.text = message;

        gameObject.SetActive(true);
        canvasGroup.DOKill();

        if (canvasGroup.alpha >= 0.999f)
        {
            isCanvasFullyVisible = true;
            RefreshInteractivity();
            return;
        }

        isCanvasFullyVisible = false;
        SetCanvasInteractable(false);

        canvasGroup.DOFade(1f, fadeDuration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                isCanvasFullyVisible = true;
                RefreshInteractivity();
            });
    }

    public void Hide()
    {
        if (!gameObject.activeSelf)
            return;

        EnsureCanvasGroup();
        isCanvasFullyVisible = false;
        SetCanvasInteractable(false);

        canvasGroup.DOKill();
        canvasGroup.DOFade(0f, fadeDuration)
            .SetEase(Ease.InQuad)
            .OnComplete(() => gameObject.SetActive(false));
    }

    public void HideImmediate()
    {
        EnsureCanvasGroup();
        isCanvasFullyVisible = false;
        SetCanvasInteractable(false);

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
        bool shouldBeVisible = targetAlpha >= 0.999f;

        if (instant || Mathf.Approximately(arrow.color.a, targetAlpha))
        {
            Color c = arrow.color;
            c.a = targetAlpha;
            arrow.color = c;
            SetArrowInteractable(arrow, shouldBeVisible);
            RefreshInteractivity();
            return;
        }

        SetArrowInteractable(arrow, false);
        RefreshInteractivity();

        arrow.DOFade(targetAlpha, arrowFadeDuration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                SetArrowInteractable(arrow, shouldBeVisible);
                RefreshInteractivity();
            });
    }
}