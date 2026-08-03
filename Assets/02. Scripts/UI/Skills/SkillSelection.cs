using UnityEngine;
using TMPro;

public class SkillSelection : MonoBehaviour
{
    [SerializeField] private GameObject selectionPanel;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private SkillEffects effectApplier;
    [SerializeField] private BallLauncher ballLauncher;
    [SerializeField] private SkillCardButton[] cardButtons = new SkillCardButton[3];
    [SerializeField] private SkillSlot[] activeSlots = new SkillSlot[4];
    [SerializeField] private SkillSlot[] passiveSlots = new SkillSlot[2];
    [SerializeField] private SkillSlot[] stopActiveSlots = new SkillSlot[4];
    [SerializeField] private SkillSlot[] stopPassiveSlots = new SkillSlot[2];
    [SerializeField] private SkillData[] skills;
    [SerializeField] private int maxActiveCount = 4;
    [SerializeField] private int maxPassiveCount = 2;
    [SerializeField] private Sprite masteredOptionIcon;
    [SerializeField] private string masteredOptionName;
    [SerializeField] private string masteredOptionDescription;

    private PlayerLevel owner;
    private readonly System.Collections.Generic.List<OwnedSkill> ownedSkills = new();
    private readonly System.Collections.Generic.List<SkillOption> candidates = new();
    private readonly System.Collections.Generic.List<SkillOption> options = new();
    private bool showingMasteredOption;
    private static readonly Color ActiveColor = new Color32(255, 177, 177, 255);
    private static readonly Color PassiveColor = new Color32(0, 242, 255, 255);
    private const string ActiveDescription = "경험치가 가득 차 레벨이 올랐습니다.\n특수 볼을 선택하고 전투를 계속하세요!";
    private const string PassiveDescription = "패시브 스킬의 효과는 상시 적용됩니다.\n최대 2개까지 보유할 수 있습니다.";

    private void Awake()
    {
        for (int i = 0; i < cardButtons.Length; i++)
        {
            if (cardButtons[i] != null)
            {
                cardButtons[i].Init(this, i);
            }
        }

        ShowSkillSlots();
    }

    // 레벨업 시 선택 가능한 스킬 후보를 만들고 카드 UI를 여는 함수
    public void Show(PlayerLevel playerLevel)
    {
        owner = playerLevel;
        BuildCards();

        if (selectionPanel != null)
        {
            selectionPanel.SetActive(true);
        }
        else
        {
            gameObject.SetActive(true);
        }

        ShowDescription();
        ShowCards();
    }

    public bool HasSkillCard()
    {
        BuildCards();
        return options.Count > 0 || showingMasteredOption;
    }

    // 선택한 카드가 일반 스킬인지 마스터 보상인지 구분해 적용하는 함수
    public void Select(int index)
    {
        if (showingMasteredOption)
        {
            if (index == 1)
            {
                Hide();
                AddMasterBall();

                if (owner != null)
                {
                    owner.FinishPick();
                }
            }

            return;
        }

        if (index < 0 || index >= options.Count)
        {
            return;
        }

        SkillOption option = options[index];
        Hide();

        if (owner != null)
        {
            owner.FinishPick();
        }

        UseCard(option);
    }

    private void Hide()
    {
        if (selectionPanel != null)
        {
            selectionPanel.SetActive(false);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    // 보유 상태와 최대 보유 수를 기준으로 세 개의 랜덤 선택지를 만드는 함수
    private void BuildCards()
    {
        candidates.Clear();
        options.Clear();
        showingMasteredOption = false;

        int activeCount = CountOwned(SkillType.Active);
        int passiveCount = CountOwned(SkillType.Passive);

        for (int i = 0; i < skills.Length; i++)
        {
            SkillData skill = skills[i];

            if (skill == null)
            {
                continue;
            }

            int currentLevel = GetLevel(skill);
            bool isFull = currentLevel >= skill.MaxLevel;

            if (isFull)
            {
                continue;
            }

            if (currentLevel > 0)
            {
                candidates.Add(new SkillOption(skill, currentLevel + 1, true));
                continue;
            }

            bool canAddActive = skill.SkillType == SkillType.Active && activeCount < maxActiveCount;
            bool canAddPassive = skill.SkillType == SkillType.Passive && passiveCount < maxPassiveCount;

            if (canAddActive || canAddPassive)
            {
                candidates.Add(new SkillOption(skill, 1, false));
            }
        }

        int optionCount = Mathf.Min(3, candidates.Count);

        for (int i = 0; i < optionCount; i++)
        {
            int randomIndex = Random.Range(0, candidates.Count);
            options.Add(candidates[randomIndex]);
            candidates.RemoveAt(randomIndex);
        }

        showingMasteredOption = options.Count <= 0 && HasMaxSkills();
    }

    // 만들어진 선택지를 카드 버튼에 색상과 정보로 반영하는 함수
    private void ShowCards()
    {
        for (int i = 0; i < cardButtons.Length; i++)
        {
            if (cardButtons[i] == null)
            {
                continue;
            }

            if (i >= options.Count)
            {
                if (showingMasteredOption && i == 1)
                {
                    cardButtons[i].SetMasteredOption(masteredOptionIcon, masteredOptionName, masteredOptionDescription, ActiveColor);
                }
                else
                {
                    cardButtons[i].Hide();
                }

                continue;
            }

            SkillOption option = options[i];
            Color color = option.Skill.SkillType == SkillType.Active ? ActiveColor : PassiveColor;
            cardButtons[i].SetOption(option.Skill, option.Level, option.IsUpgrade, color);
        }
    }

    private void ShowDescription()
    {
        if (descriptionText == null)
        {
            return;
        }

        if (showingMasteredOption)
        {
            descriptionText.text = string.Empty;
            return;
        }

        for (int i = 0; i < options.Count; i++)
        {
            if (options[i].Skill != null && options[i].Skill.SkillType == SkillType.Active)
            {
                descriptionText.text = ActiveDescription;
                return;
            }
        }

        descriptionText.text = PassiveDescription;
    }

    // 선택한 스킬을 새로 보유하거나 기존 스킬 레벨을 올리는 함수
    private void UseCard(SkillOption option)
    {
        for (int i = 0; i < ownedSkills.Count; i++)
        {
            if (ownedSkills[i].Skill == option.Skill)
            {
                int previousLevel = ownedSkills[i].Level;
                ownedSkills[i] = new OwnedSkill(option.Skill, option.Level);
                ApplySkill(option.Skill, previousLevel, option.Level);
                ShowSkillSlots();
                return;
            }
        }

        ownedSkills.Add(new OwnedSkill(option.Skill, option.Level));
        ApplySkill(option.Skill, 0, option.Level);
        ShowSkillSlots();
    }

    private void ApplySkill(SkillData skill, int previousLevel, int nextLevel)
    {
        if (effectApplier != null)
        {
            effectApplier.Apply(skill, previousLevel, nextLevel);
        }
    }

    // 모든 스킬을 마스터한 뒤 선택하는 보상으로 노멀 볼을 하나 늘리는 함수
    private void AddMasterBall()
    {
        if (ballLauncher != null)
        {
            ballLauncher.AddBallAndShoot(1);
        }
    }

    private void ShowSkillSlots()
    {
        ShowSlotGroup(activeSlots, passiveSlots);
        ShowSlotGroup(stopActiveSlots, stopPassiveSlots);
    }

    private void ShowSlotGroup(SkillSlot[] targetActiveSlots, SkillSlot[] targetPassiveSlots)
    {
        ClearSlots(targetActiveSlots);
        ClearSlots(targetPassiveSlots);

        int activeIndex = 0;
        int passiveIndex = 0;

        for (int i = 0; i < ownedSkills.Count; i++)
        {
            OwnedSkill ownedSkill = ownedSkills[i];

            if (ownedSkill.Skill == null)
            {
                continue;
            }

            if (ownedSkill.Skill.SkillType == SkillType.Active)
            {
                SetSlot(targetActiveSlots, activeIndex, ownedSkill);
                activeIndex++;
                continue;
            }

            SetSlot(targetPassiveSlots, passiveIndex, ownedSkill);
            passiveIndex++;
        }
    }

    private void ClearSlots(SkillSlot[] slots)
    {
        if (slots == null)
        {
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null)
            {
                slots[i].Clear();
            }
        }
    }

    private void SetSlot(SkillSlot[] slots, int index, OwnedSkill ownedSkill)
    {
        if (slots == null || index < 0 || index >= slots.Length || slots[index] == null)
        {
            return;
        }

        slots[index].SetSkill(ownedSkill.Skill, ownedSkill.Level);
    }

    private int GetLevel(SkillData skill)
    {
        for (int i = 0; i < ownedSkills.Count; i++)
        {
            if (ownedSkills[i].Skill == skill)
            {
                return ownedSkills[i].Level;
            }
        }

        return 0;
    }

    private int CountOwned(SkillType skillType)
    {
        int count = 0;

        for (int i = 0; i < ownedSkills.Count; i++)
        {
            if (ownedSkills[i].Skill != null && ownedSkills[i].Skill.SkillType == skillType)
            {
                count++;
            }
        }

        return count;
    }

    // 보유한 액티브와 패시브가 모두 최대 레벨인지 확인하는 함수
    private bool HasMaxSkills()
    {
        int activeCount = 0;
        int passiveCount = 0;

        for (int i = 0; i < ownedSkills.Count; i++)
        {
            OwnedSkill ownedSkill = ownedSkills[i];

            if (ownedSkill.Skill == null || ownedSkill.Level < ownedSkill.Skill.MaxLevel)
            {
                return false;
            }

            if (ownedSkill.Skill.SkillType == SkillType.Active)
            {
                activeCount++;
                continue;
            }

            if (ownedSkill.Skill.SkillType == SkillType.Passive)
            {
                passiveCount++;
            }
        }

        return activeCount >= maxActiveCount && passiveCount >= maxPassiveCount;
    }

    private void OnValidate()
    {
        maxActiveCount = Mathf.Max(1, maxActiveCount);
        maxPassiveCount = Mathf.Max(1, maxPassiveCount);
    }

    private readonly struct SkillOption
    {
        public readonly SkillData Skill;
        public readonly int Level;
        public readonly bool IsUpgrade;

        public SkillOption(SkillData skill, int level, bool isUpgrade)
        {
            Skill = skill;
            Level = level;
            IsUpgrade = isUpgrade;
        }
    }

    private readonly struct OwnedSkill
    {
        public readonly SkillData Skill;
        public readonly int Level;

        public OwnedSkill(SkillData skill, int level)
        {
            Skill = skill;
            Level = level;
        }
    }
}
