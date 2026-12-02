using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillInfoPopupUI : MonoBehaviour
{
    [Header("Références UI")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;

    [Header("Animation")]
    [SerializeField] private float fadeDuration = 0.2f;

    public bool IsVisible => isVisible;

    private bool isVisible;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        HideImmediate();
    }

    public void Show(SkillData skill)
    {
        if (skill == null)
        {
            Hide();
            return;
        }

        ApplyData(skill);

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        if (isVisible)
        {
            // Déjà ouverte : si un fade-out était en cours, on revient proprement à 1
            if (canvasGroup != null && canvasGroup.alpha < 1f)
                StartFade(1f, true);
            return;
        }

        isVisible = true;
        StartFade(1f, true);
    }

    public void Hide()
    {
        if (!isVisible) return;

        isVisible = false;
        StartFade(0f, false);
    }

    public void HideImmediate()
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        isVisible = false;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
    }

    private void ApplyData(SkillData skill)
    {
        if (iconImage != null)
        {
            iconImage.sprite = skill.Icon;
            iconImage.enabled = skill.Icon != null;
        }

        if (nameText != null)
            nameText.text = skill.SkillName;

        if (descriptionText != null)
            descriptionText.text = skill.Description;
    }

    private void StartFade(float targetAlpha, bool enableInteraction)
    {
        if (canvasGroup == null) return;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        canvasGroup.blocksRaycasts = enableInteraction;
        canvasGroup.interactable = enableInteraction;

        fadeRoutine = StartCoroutine(FadeRoutine(targetAlpha));
    }

    private IEnumerator FadeRoutine(float targetAlpha)
    {
        float startAlpha = canvasGroup.alpha;

        if (fadeDuration <= 0f)
        {
            canvasGroup.alpha = targetAlpha;
            fadeRoutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
        fadeRoutine = null;
    }
}