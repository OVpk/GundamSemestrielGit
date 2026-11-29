using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UltBehaviour : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FightManager fightManager;
    [SerializeField] private Button ultButton;
    [SerializeField] private Image cooldownImage;
    [SerializeField] private TMP_Text cooldownText;
    [SerializeField] private MechaTestProto mecha;

    private FightEntity boundEntity;
    private float cooldownDuration;

    private Tween cooldownTextTween;
    private Tween cooldownFillTween;

    private void OnEnable()
    {
        FightManager.OnFMReady += HandleFightManagerReady;
    }

    private void OnDisable()
    {
        FightManager.OnFMReady -= HandleFightManagerReady;
        UnbindEntity();
    }

    private void OnDestroy()
    {
        KillTweens();
    }

    private void HandleFightManagerReady()
    {
        UnbindEntity();

        if (fightManager == null || mecha == null)
        {
            SetButtonDisabled();
            return;
        }

        boundEntity = fightManager.GetPlayerEntity(mecha);

        if (boundEntity == null || boundEntity.EquippedSkill == null)
        {
            SetButtonDisabled();
            return;
        }

        cooldownDuration = boundEntity.EquippedSkill.Cooldown;
        boundEntity.OnDeath += HandleEntityDeath;

        cooldownImage.fillAmount = 0f;
        cooldownImage.gameObject.SetActive(false);
        ultButton.interactable = !boundEntity.IsDead;
    }

    public void StartCooldown()
    {
        if (fightManager == null || boundEntity == null) return;
        if (!fightManager.TryTriggerSkill(boundEntity)) return;

        if (cooldownDuration <= 0f) return;

        KillTweens();

        ultButton.interactable = false;
        cooldownImage.fillAmount = 1f;
        cooldownText.text = $"{Mathf.CeilToInt(cooldownDuration)}s";
        cooldownImage.gameObject.SetActive(true);

        cooldownTextTween = DOVirtual.Float(cooldownDuration, 0f, cooldownDuration, value =>
            {
                cooldownText.text = $"{Mathf.CeilToInt(value)}s";
            })
            .SetEase(Ease.Linear);

        cooldownFillTween = cooldownImage.DOFillAmount(0f, cooldownDuration)
            .SetEase(Ease.Linear)
            .OnComplete(() =>
            {
                cooldownImage.gameObject.SetActive(false);
                if (boundEntity != null && !boundEntity.IsDead)
                    ultButton.interactable = true;
            });
    }

    private void HandleEntityDeath(FightEntity deadEntity)
    {
        KillTweens();
        SetButtonDisabled();
    }

    private void SetButtonDisabled()
    {
        ultButton.interactable = false;
        if (cooldownImage != null)
            cooldownImage.gameObject.SetActive(false);
    }

    private void UnbindEntity()
    {
        if (boundEntity != null)
        {
            boundEntity.OnDeath -= HandleEntityDeath;
            boundEntity = null;
        }
    }

    private void KillTweens()
    {
        cooldownTextTween?.Kill();
        cooldownFillTween?.Kill();
        cooldownTextTween = null;
        cooldownFillTween = null;
    }
}