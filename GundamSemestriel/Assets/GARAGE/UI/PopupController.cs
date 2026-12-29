using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
[RequireComponent(typeof(Image))]
public class PopupController : MonoBehaviour, IPointerClickHandler
{
    [Header("Références UI")]
    [SerializeField] private RectTransform popupBackground;
    [SerializeField] private TMP_Text popupText;
    [SerializeField] private Image popupIcon;

    [Header("Paramètres d'animation")]
    [SerializeField] private float openDuration = 0.35f;
    [SerializeField] private float closeDuration = 0.2f;
    [SerializeField, Tooltip("Intensité du rebond (boing). 1.7 = doux, 2.5 = marqué")]
    private float bounceStrength = 2.5f;

    private CanvasGroup canvasGroup;
    private Coroutine currentAnimation;
    private bool isVisible;
    private bool canClose;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        SetHiddenImmediate();
    }

    public void ShowPopup(string message, Sprite icon)
    {
        gameObject.SetActive(true);

        if (popupText != null)
            popupText.text = message;

        if (popupIcon != null)
        {
            popupIcon.sprite = icon;
            popupIcon.enabled = icon != null;
        }

        if (currentAnimation != null)
            StopCoroutine(currentAnimation);

        currentAnimation = StartCoroutine(AnimateOpen());
    }

    public void HidePopup()
    {
        if (!isVisible) return;

        isVisible = false;
        canClose = false;

        if (currentAnimation != null)
            StopCoroutine(currentAnimation);

        currentAnimation = StartCoroutine(AnimateClose());
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isVisible && canClose)
        {
            HidePopup();
        }
    }

    private IEnumerator AnimateOpen()
    {
        isVisible = true;
        canClose = false;

        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;

        float elapsed = 0f;
        popupBackground.localScale = Vector3.zero;
        canvasGroup.alpha = 0f;

        while (elapsed < openDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / openDuration);

            canvasGroup.alpha = t;

            float scale = EaseOutBack(t, bounceStrength);
            popupBackground.localScale = Vector3.one * scale;

            yield return null;
        }

        canvasGroup.alpha = 1f;
        popupBackground.localScale = Vector3.one;

        canClose = true;
        currentAnimation = null;
    }

    private IEnumerator AnimateClose()
    {
        float startAlpha = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < closeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / closeDuration);

            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            yield return null;
        }

        SetHiddenImmediate();
        currentAnimation = null;
    }

    private void SetHiddenImmediate()
    {
        isVisible = false;
        canClose = false;
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        if (popupBackground != null)
            popupBackground.localScale = Vector3.zero;
    }

    private static float EaseOutBack(float t, float overshoot)
    {
        float c1 = overshoot;
        float c3 = c1 + 1f;
        float x = t - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }
}