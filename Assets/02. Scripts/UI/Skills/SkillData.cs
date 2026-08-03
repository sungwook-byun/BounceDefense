using UnityEngine;

[CreateAssetMenu(menuName = "Bounce Defense/Skill Data")]
public class SkillData : ScriptableObject
{
    [SerializeField] private string skillName;
    [SerializeField] private SkillType skillType;
    [SerializeField] private BallType activeBallType;
    [SerializeField] private PassiveEffectType passiveEffectType;
    [SerializeField] private Sprite icon;
    [SerializeField] private string description;
    [SerializeField] private string[] levelDescriptions = new string[3];
    [SerializeField] private int maxLevel = 3;

    public string SkillName => skillName;
    public SkillType SkillType => skillType;
    public BallType ActiveBallType => activeBallType;
    public PassiveEffectType PassiveEffectType => passiveEffectType;
    public Sprite Icon => icon;
    public string Description => description;
    public int MaxLevel => maxLevel;

    public string GetDescription(int level)
    {
        int index = Mathf.Clamp(level, 1, maxLevel) - 1;

        if (levelDescriptions != null && index < levelDescriptions.Length && string.IsNullOrWhiteSpace(levelDescriptions[index]) == false)
        {
            return levelDescriptions[index];
        }

        return description;
    }

    private void OnValidate()
    {
        maxLevel = Mathf.Max(1, maxLevel);

        if (levelDescriptions == null || levelDescriptions.Length != maxLevel)
        {
            System.Array.Resize(ref levelDescriptions, maxLevel);
        }
    }
}
