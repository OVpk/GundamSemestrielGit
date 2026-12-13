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
    [SerializeField] private TMP_Text skillNameText;

    [Header("Slot de Compétence")]
    [Range(0, MechaTestProto.MaxSkillSlots - 1)]
    [SerializeField] private int skillSlotIndex = 0;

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

    private void HandleEntityDeath(FightEntity deadEntity)
    {
        KillTweens();
        SetButtonDisabled();
    }

    private void HandleFightManagerReady()
    {
        UnbindEntity();

        if (fightManager == null)
        {
            UpdateSkillNameUI(null);
            SetButtonDisabled();
            return;
        }

        boundEntity = fightManager.PlayerEntity;
        SkillData skill = boundEntity != null ? boundEntity.GetEquippedSkill(skillSlotIndex) : null;

        if (boundEntity == null || skill == null)
        {
            UpdateSkillNameUI(skill);
            SetButtonDisabled();
            return;
        }

        UpdateSkillNameUI(skill);
        SetCooldownDisplay(false);

        cooldownDuration = skill.Cooldown;
        boundEntity.OnDeath += HandleEntityDeath;

        if (cooldownImage != null)
        {
            cooldownImage.fillAmount = 0f;
            cooldownImage.gameObject.SetActive(false);
        }

        if (ultButton != null)
            ultButton.interactable = !boundEntity.IsDead;
    }

    public void StartCooldown()
    {
        if (fightManager == null || boundEntity == null) return;
        if (!fightManager.TryTriggerSkill(boundEntity, skillSlotIndex)) return;
        if (cooldownDuration <= 0f) return;

        KillTweens();

        if (ultButton != null)
            ultButton.interactable = false;

        SetCooldownDisplay(true);

        if (cooldownImage != null)
        {
            cooldownImage.fillAmount = 1f;
            cooldownImage.gameObject.SetActive(true);
        }

        if (cooldownText != null)
            cooldownText.text = $"{Mathf.CeilToInt(cooldownDuration)}s";

        cooldownTextTween = DOVirtual.Float(cooldownDuration, 0f, cooldownDuration, value =>
            {
                if (cooldownText != null)
                    cooldownText.text = $"{Mathf.CeilToInt(value)}s";
            })
            .SetEase(Ease.Linear);

        if (cooldownImage != null)
        {
            cooldownFillTween = cooldownImage.DOFillAmount(0f, cooldownDuration)
                .SetEase(Ease.Linear)
                .OnComplete(() =>
                {
                    cooldownImage.gameObject.SetActive(false);
                    SetCooldownDisplay(false);

                    if (boundEntity != null && !boundEntity.IsDead && ultButton != null)
                        ultButton.interactable = true;
                });
        }
    }

    private void SetButtonDisabled()
    {
        if (ultButton != null)
            ultButton.interactable = false;

        SetCooldownDisplay(false);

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

    private void UpdateSkillNameUI(SkillData skill)
    {
        if (skillNameText == null)
            return;

        if (skill != null)
        {
            skillNameText.text = string.IsNullOrWhiteSpace(skill.SkillName)
                ? skill.name
                : skill.SkillName;
        }
        else
        {
            skillNameText.text = string.Empty;
        }
    }

    private void SetCooldownDisplay(bool isOnCooldown)
    {
        if (cooldownText != null)
            cooldownText.gameObject.SetActive(isOnCooldown);

        if (skillNameText != null)
            skillNameText.gameObject.SetActive(!isOnCooldown);
    }
}