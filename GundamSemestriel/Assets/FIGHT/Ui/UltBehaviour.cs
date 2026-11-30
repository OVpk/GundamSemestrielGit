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
    
    [SerializeField] private TMP_Text skillNameText;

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

        if (fightManager == null || mecha == null)
        {
            UpdateSkillNameUI();
            SetButtonDisabled();
            return;
        }

        boundEntity = fightManager.GetPlayerEntity(mecha);

        if (boundEntity == null || boundEntity.EquippedSkill == null)
        {
            UpdateSkillNameUI();
            SetButtonDisabled();
            return;
        }

        UpdateSkillNameUI();
        SetCooldownDisplay(false);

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
        SetCooldownDisplay(true);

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
                SetCooldownDisplay(false);

                if (boundEntity != null && !boundEntity.IsDead)
                    ultButton.interactable = true;
            });
    }

    private void SetButtonDisabled()
    {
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
    
    private void UpdateSkillNameUI()
    {
        if (skillNameText == null)
            return;

        SkillData skill = null;

        if (fightManager != null && mecha != null)
        {
            FightEntity entity = fightManager.GetPlayerEntity(mecha);
            skill = entity != null ? entity.EquippedSkill : mecha.EquippedSkill;
        }
        else if (mecha != null)
        {
            skill = mecha.EquippedSkill;
        }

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