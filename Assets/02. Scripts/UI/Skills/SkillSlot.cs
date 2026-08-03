using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillSlot : MonoBehaviour
{
    [SerializeField] private Image skillIcon;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private Color normalTextColor = Color.white;
    [SerializeField] private Color maxTextColor = Color.yellow;

    public void Clear()
    {
        if (skillIcon != null)
        {
            skillIcon.gameObject.SetActive(false);
            skillIcon.sprite = null;
        }

        if (levelText != null)
        {
            levelText.gameObject.SetActive(false);
            levelText.text = string.Empty;
            levelText.color = normalTextColor;
        }
    }

    public void SetSkill(SkillData skill, int level)
    {
        if (skill == null)
        {
            Clear();
            return;
        }

        if (skillIcon != null)
        {
            skillIcon.sprite = skill.Icon;
            skillIcon.gameObject.SetActive(skill.Icon != null);
        }

        if (levelText != null)
        {
            levelText.gameObject.SetActive(true);

            if (level >= skill.MaxLevel)
            {
                levelText.text = "MAX";
                levelText.color = maxTextColor;
                return;
            }

            levelText.text = $"X {level}";
            levelText.color = normalTextColor;
        }
    }
}
