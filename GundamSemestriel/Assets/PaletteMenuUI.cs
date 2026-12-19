using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PaletteMenuUI : MonoBehaviour
{
    private enum MenuState
    {
        Hidden,
        Collapsed,
        Expanded
    }

    public event Action<ColorPaletteData> OnPaletteSelected;

    [Header("Structure du tiroir")]
    [Tooltip("Le parent qui glisse (contient le scroller + le bouton sur sa tranche gauche).")]
    [SerializeField] private RectTransform drawerContainer;
    [Tooltip("Le RectTransform du scroller (sert à calculer la distance pour le cacher seul).")]
    [SerializeField] private RectTransform scrollerRect;
    [Tooltip("Le bouton collé à la tranche gauche du scroller.")]
    [SerializeField] private Button toggleButton;

    [Header("Contenu du Scroller")]
    [SerializeField] private Transform contentContainer;
    [Tooltip("L'Image modèle placée dans le Content (ou un Prefab).")]
    [SerializeField] private GameObject paletteItemTemplate;

    [Header("Animation")]
    [SerializeField] private float slideDuration = 0.3f;
    [Tooltip("Décalage supplémentaire si le scroller ouvert n'est pas collé au bord droit de l'écran.")]
    [SerializeField] private float collapsedExtraOffset = 0f;
    [Tooltip("Marge de sécurité pour sortir complètement le bouton hors de l'écran.")]
    [SerializeField] private float hiddenExtraMargin = 80f;

    private readonly List<GameObject> spawnedItems = new List<GameObject>();

    private Vector2 openPosition;
    private bool isInitialized;
    private MenuState currentState = MenuState.Expanded;
    private Coroutine slideCoroutine;

    private void Awake()
    {
        EnsureInitialized();
    }

    private void OnDestroy()
    {
        if (toggleButton != null)
            toggleButton.onClick.RemoveListener(Toggle);
    }

    private void EnsureInitialized()
    {
        if (isInitialized) return;
        isInitialized = true;

        if (drawerContainer != null)
        {
            Canvas.ForceUpdateCanvases();
            openPosition = drawerContainer.anchoredPosition;
        }

        if (toggleButton != null)
            toggleButton.onClick.AddListener(Toggle);
    }

    public void Populate(List<ColorPaletteData> palettes)
    {
        EnsureInitialized();
        ClearItems();

        if (palettes == null || contentContainer == null || paletteItemTemplate == null) return;

        // Si le template est déjà dans la scène (dans le Content), on le masque pour s'en servir de modèle
        if (paletteItemTemplate.scene.IsValid())
        {
            paletteItemTemplate.SetActive(false);
        }

        foreach (ColorPaletteData palette in palettes)
        {
            if (palette == null) continue;

            GameObject itemObj = Instantiate(paletteItemTemplate, contentContainer);
            itemObj.name = $"PaletteItem_{palette.name}";
            itemObj.SetActive(true);

            Image img = itemObj.GetComponent<Image>();
            if (img == null) img = itemObj.GetComponentInChildren<Image>();
            if (img != null && palette.sprite != null)
            {
                img.sprite = palette.sprite;
            }

            Button btn = itemObj.GetComponent<Button>();
            if (btn == null) btn = itemObj.GetComponentInChildren<Button>();
            if (btn == null) btn = itemObj.AddComponent<Button>();

            ColorPaletteData capturedPalette = palette;
            btn.onClick.AddListener(() => OnPaletteSelected?.Invoke(capturedPalette));

            spawnedItems.Add(itemObj);
        }
    }

    public void HideImmediate()
    {
        EnsureInitialized();

        if (slideCoroutine != null)
        {
            StopCoroutine(slideCoroutine);
            slideCoroutine = null;
        }

        currentState = MenuState.Hidden;

        if (drawerContainer != null)
        {
            drawerContainer.anchoredPosition = GetTargetPosition(MenuState.Hidden);
            drawerContainer.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Affiche le bouton sur la droite (scroller rangé) ou cache tout hors écran à droite.
    /// </summary>
    public void SetMenuVisible(bool visible)
    {
        EnsureInitialized();

        if (visible)
        {
            if (currentState == MenuState.Hidden)
                TransitionTo(MenuState.Collapsed);
        }
        else
        {
            if (currentState != MenuState.Hidden)
                TransitionTo(MenuState.Hidden);
        }
    }

    public void Toggle()
    {
        EnsureInitialized();

        if (currentState == MenuState.Hidden) return;

        TransitionTo(currentState == MenuState.Expanded ? MenuState.Collapsed : MenuState.Expanded);
    }

    /// <summary>
    /// Range le scroller tout en laissant le bouton visible (utile quand un autre bouton est cliqué).
    /// </summary>
    public void Collapse()
    {
        EnsureInitialized();

        if (currentState == MenuState.Expanded)
        {
            TransitionTo(MenuState.Collapsed);
        }
    }

    private void TransitionTo(MenuState targetState)
    {
        if (drawerContainer == null) return;

        currentState = targetState;

        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (targetState != MenuState.Hidden && !drawerContainer.gameObject.activeSelf)
        {
            drawerContainer.gameObject.SetActive(true);
            drawerContainer.anchoredPosition = GetTargetPosition(MenuState.Hidden);
        }

        if (slideCoroutine != null) StopCoroutine(slideCoroutine);
        slideCoroutine = StartCoroutine(SlideRoutine(targetState));
    }

    private IEnumerator SlideRoutine(MenuState targetState)
    {
        Vector2 startPos = drawerContainer.anchoredPosition;
        Vector2 targetPos = GetTargetPosition(targetState);

        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.deltaTime;
            float t = slideDuration > 0f ? Mathf.Clamp01(elapsed / slideDuration) : 1f;
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            drawerContainer.anchoredPosition = Vector2.Lerp(startPos, targetPos, easedT);
            yield return null;
        }

        drawerContainer.anchoredPosition = targetPos;

        if (targetState == MenuState.Hidden)
        {
            drawerContainer.gameObject.SetActive(false);
        }

        slideCoroutine = null;
    }

    private Vector2 GetTargetPosition(MenuState state)
    {
        if (state == MenuState.Expanded)
            return openPosition;

        float scrollerWidth = scrollerRect != null ? scrollerRect.rect.width : drawerContainer.rect.width;

        if (state == MenuState.Collapsed)
            return openPosition + Vector2.right * (scrollerWidth + collapsedExtraOffset);

        float buttonWidth = toggleButton != null
            ? ((RectTransform)toggleButton.transform).rect.width
            : 0f;

        return openPosition + Vector2.right * (scrollerWidth + buttonWidth + hiddenExtraMargin);
    }

    private void ClearItems()
    {
        foreach (GameObject item in spawnedItems)
        {
            if (item != null) Destroy(item);
        }
        spawnedItems.Clear();
    }
}