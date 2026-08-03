using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillCardButton : MonoBehaviour
{
    [SerializeField] private Button cardButton;
    [SerializeField] private Image cardBackground;
    [SerializeField] private Image skillIcon;
    [SerializeField] private TMP_Text skillNameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private GameObject damageValueRoot;
    [SerializeField] private Image damageValueIcon;
    [SerializeField] private TMP_Text damageValueText;
    [SerializeField] private float newValueTextX = 20f;
    [SerializeField] private Image[] levelMarks = new Image[3];
    [SerializeField] private float levelBlinkSpeed = 4f;

    private const string UpgradeDamageColor = "#9CFF6E";
    private const string ArrowText = "\u25B6";
    private const float UpgradeValueTextX = 30f;

    private SkillSelection owner;
    private int optionIndex;
    private int fixedLevelMarkCount;
    private int blinkingLevelMarkIndex = -1;

    public void Init(SkillSelection selection, int index)
    {
        owner = selection;
        optionIndex = index;

        if (cardButton != null)
        {
            cardButton.onClick.RemoveListener(Select);
            cardButton.onClick.AddListener(Select);
        }
    }

    public void SetOption(SkillData skill, int level, bool isUpgrade, Color color)
    {
        gameObject.SetActive(skill != null);

        if (skill == null)
        {
            return;
        }

        Image targetImage = cardBackground;

        if (targetImage == null && cardButton != null)
        {
            targetImage = cardButton.targetGraphic as Image;
        }

        if (targetImage != null)
        {
            targetImage.color = color;
        }

        if (skillIcon != null)
        {
            skillIcon.preserveAspect = true;
            skillIcon.sprite = skill.Icon;
            skillIcon.enabled = skill.Icon != null;
        }

        if (skillNameText != null)
        {
            skillNameText.text = skill.SkillName;
        }

        if (descriptionText != null)
        {
            descriptionText.text = skill.GetDescription(level);
        }

        SetValue(skill, level, isUpgrade);
        ShowMarks(true);
        SetMarks(level);
    }

    public void SetMasteredOption(Sprite optionIcon, string optionName, string optionDescription, Color color)
    {
        gameObject.SetActive(true);

        Image targetImage = cardBackground;

        if (targetImage == null && cardButton != null)
        {
            targetImage = cardButton.targetGraphic as Image;
        }

        if (targetImage != null)
        {
            targetImage.color = color;
        }

        if (skillIcon != null)
        {
            skillIcon.preserveAspect = true;
            skillIcon.sprite = optionIcon;
            skillIcon.enabled = optionIcon != null;
        }

        if (skillNameText != null)
        {
            skillNameText.text = optionName;
        }

        if (descriptionText != null)
        {
            descriptionText.text = optionDescription;
        }

        if (damageValueRoot != null)
        {
            damageValueRoot.SetActive(true);
        }

        if (damageValueText != null)
        {
            damageValueText.text = string.Empty;
        }

        CenterValue();
        SetMasterMarks();
    }

    public void Hide()
    {
        if (damageValueRoot != null)
        {
            damageValueRoot.SetActive(false);
        }

        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (blinkingLevelMarkIndex < 0 || blinkingLevelMarkIndex >= levelMarks.Length)
        {
            return;
        }

        Image mark = levelMarks[blinkingLevelMarkIndex];

        if (mark == null)
        {
            return;
        }

        float ratio = (Mathf.Sin(Time.unscaledTime * levelBlinkSpeed) + 1f) * 0.5f;
        mark.color = Color.Lerp(Color.black, Color.white, ratio);
    }

    private void Select()
    {
        if (owner != null)
        {
            owner.Select(optionIndex);
        }
    }

    private void SetMarks(int targetLevel)
    {
        fixedLevelMarkCount = Mathf.Clamp(targetLevel - 1, 0, levelMarks.Length);
        blinkingLevelMarkIndex = Mathf.Clamp(targetLevel - 1, 0, levelMarks.Length - 1);

        for (int i = 0; i < levelMarks.Length; i++)
        {
            if (levelMarks[i] == null)
            {
                continue;
            }

            if (i < fixedLevelMarkCount)
            {
                levelMarks[i].color = Color.white;
            }
            else if (i == blinkingLevelMarkIndex)
            {
                levelMarks[i].color = Color.white;
            }
            else
            {
                levelMarks[i].color = Color.black;
            }
        }
    }

    private void ShowMarks(bool visible)
    {
        for (int i = 0; i < levelMarks.Length; i++)
        {
            if (levelMarks[i] != null)
            {
                levelMarks[i].gameObject.SetActive(visible);
            }
        }
    }

    private void SetMasterMarks()
    {
        fixedLevelMarkCount = 0;
        blinkingLevelMarkIndex = levelMarks.Length > 0 ? 0 : -1;
        ShowMarks(true);

        for (int i = 0; i < levelMarks.Length; i++)
        {
            if (levelMarks[i] == null)
            {
                continue;
            }

            levelMarks[i].color = i == blinkingLevelMarkIndex ? Color.white : Color.black;
        }
    }

    private void SetValue(SkillData skill, int level, bool isUpgrade)
    {
        bool showValue = skill != null && skill.SkillType == SkillType.Active;

        if (damageValueRoot != null)
        {
            damageValueRoot.SetActive(showValue);
        }

        if (damageValueText == null)
        {
            return;
        }

        if (showValue == false)
        {
            damageValueText.text = string.Empty;
            return;
        }

        damageValueText.richText = true;
        damageValueText.textWrappingMode = TextWrappingModes.NoWrap;

        int nextDamage = BallSkillStats.GetActiveBallStats(skill.ActiveBallType, level).Damage;

        if (isUpgrade && level > 1)
        {
            int currentDamage = BallSkillStats.GetActiveBallStats(skill.ActiveBallType, level - 1).Damage;
            SetValueTextX(UpgradeValueTextX);
            damageValueText.text = $"{currentDamage} {ArrowText} <color={UpgradeDamageColor}>{nextDamage}</color>";
            return;
        }

        SetValueTextX(newValueTextX);
        damageValueText.text = nextDamage.ToString();
    }

    private void CenterValue()
    {
        if (damageValueIcon == null)
        {
            return;
        }

        damageValueIcon.gameObject.SetActive(true);
        damageValueIcon.enabled = true;
        damageValueIcon.preserveAspect = true;

        RectTransform rect = damageValueIcon.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
    }

    private void SetValueTextX(float anchoredX)
    {
        RectTransform rect = damageValueText.rectTransform;
        Vector2 position = rect.anchoredPosition;
        position.x = anchoredX;
        rect.anchoredPosition = position;
    }
}





