using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ButtonLocker : MonoBehaviour
{
    [Header("Ref")]
    [SerializeField] private Button targetButton;
    [SerializeField] private TMP_Text lockText;
    [SerializeField] private Image lockImage;
    [SerializeField] private Image notificationDot;

    [Header("parametres")]
    [SerializeField] private Color lockedTint = new Color(0.75f, 0.75f, 0.75f, 1f);

    private Color originalColor;
    private bool isInitialized;

    public bool IsLocked { get; private set; }
    
    public event Action OnNotificationDismissed;

    private void Awake()
    {
        Initialize();
    }

    private void OnDestroy()
    {
        if (targetButton != null)
        {
            targetButton.onClick.RemoveListener(OnButtonClicked);
        }
    }

    private void Initialize()
    {
        if (isInitialized) return;

        if (targetButton == null)
        {
            targetButton = GetComponent<Button>();
        }

        if (targetButton != null)
        {
            if (targetButton.targetGraphic != null)
            {
                originalColor = targetButton.targetGraphic.color;
            }

            targetButton.onClick.AddListener(OnButtonClicked);
        }

        isInitialized = true;
    }
    
    public void Lock()
    {
        Initialize();
        IsLocked = true;

        if (lockText != null)
        {
            lockText.gameObject.SetActive(true);
        }

        if (lockImage != null)
        {
            lockImage.gameObject.SetActive(true);
        }

        if (notificationDot != null)
        {
            notificationDot.gameObject.SetActive(false);
        }

        if (targetButton != null)
        {
            targetButton.interactable = false;

            if (targetButton.targetGraphic != null)
            {
                targetButton.targetGraphic.color = originalColor * lockedTint;
            }
        }
    }
    public void Unlock(bool showNotification = false)
    {
        Initialize();
        IsLocked = false;

        if (lockText != null)
        {
            lockText.gameObject.SetActive(false);
        }

        if (lockImage != null)
        {
            lockImage.gameObject.SetActive(false);
        }

        if (notificationDot != null)
        {
            notificationDot.gameObject.SetActive(showNotification);
        }

        if (targetButton != null)
        {
            targetButton.interactable = true;

            if (targetButton.targetGraphic != null)
            {
                targetButton.targetGraphic.color = originalColor;
            }
        }
    }

    private void OnButtonClicked()
    {
        if (notificationDot != null && notificationDot.gameObject.activeSelf)
        {
            notificationDot.gameObject.SetActive(false);
        }
        
        OnNotificationDismissed?.Invoke();
    }
}