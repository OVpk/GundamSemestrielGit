using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MusicVisualizer : MonoBehaviour
{
    [Header("Parameters")]
    [SerializeField] private float movementSpeed = 0.5f;
    [SerializeField] private Vector2 minMaxPosX = new Vector2(-400f, 40f);
    [SerializeField] private Ease easeType = Ease.OutCubic;
    [SerializeField] private float timeOnScreen = 3f;

    [Header("References")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Image coverImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text artistText;

    private Coroutine _hideCoroutine;
    private Tween _activeTween;

    private void Awake()
    {
        if (rectTransform == null)
        {
            rectTransform = GetComponent<RectTransform>();
        }
    }

    public void Show(string title, string artist, Sprite cover)
    {
        if (rectTransform == null) return;

        titleText.text = title;
        artistText.text = artist;
        if (coverImage != null) coverImage.sprite = cover;

        if (_hideCoroutine != null)
        {
            StopCoroutine(_hideCoroutine);
            _hideCoroutine = null;
        }

        _activeTween?.Kill();

        _activeTween = rectTransform
            .DOAnchorPosX(minMaxPosX.y, movementSpeed)
            .SetEase(easeType)
            .OnComplete(() =>
            {
                _hideCoroutine = StartCoroutine(WaitBeforeHide());
            });
    }

    private IEnumerator WaitBeforeHide()
    {
        yield return new WaitForSeconds(timeOnScreen);
        _hideCoroutine = null;
        Hide();
    }

    private void Hide()
    {
        if (rectTransform == null) return;

        _activeTween?.Kill();
        _activeTween = rectTransform
            .DOAnchorPosX(minMaxPosX.x, movementSpeed)
            .SetEase(easeType);
    }

    private void OnDestroy()
    {
        _activeTween?.Kill();
    }
}