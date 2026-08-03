using UnityEngine;

public class PlayerLevel : MonoBehaviour
{
    [SerializeField] private ExpBar expBar;
    [SerializeField] private SkillSelection skillSelection;
    private int currentLevel = 1;
    private int currentExp;
    [SerializeField] private int requiredExp = 100;

    private bool waitingSelection;
    private bool pendingLevelIncrease;
    private float previousTimeScale = 1f;

    private void Awake()
    {
        Refresh();
    }

    // 몬스터 처치 경험치를 더하고 요구치를 넘으면 레벨업을 실행하는 함수
    public void AddExp(int amount)
    {
        if (waitingSelection || amount <= 0)
        {
            return;
        }

        currentExp += amount;

        if (currentExp >= requiredExp)
        {
            LevelUp();
            return;
        }

        Refresh();
    }

    public void FinishPick()
    {
        if (waitingSelection == false)
        {
            return;
        }

        waitingSelection = false;

        if (pendingLevelIncrease)
        {
            currentLevel++;
            pendingLevelIncrease = false;
        }

        currentExp = 0;
        Refresh();

        Time.timeScale = previousTimeScale;
    }

    // 경험치바를 가득 채우고 스킬 선택이 가능하면 게임을 멈추는 함수
    private void LevelUp()
    {
        currentExp = requiredExp;

        if (expBar != null)
        {
            expBar.SetLevel(currentLevel);
            expBar.SetFull();
        }

        if (skillSelection == null || skillSelection.HasSkillCard() == false)
        {
            currentLevel++;
            currentExp = 0;
            Refresh();
            return;
        }

        waitingSelection = true;
        pendingLevelIncrease = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        skillSelection.Show(this);
    }

    private void Refresh()
    {
        currentLevel = Mathf.Max(1, currentLevel);
        currentExp = Mathf.Max(0, currentExp);
        requiredExp = Mathf.Max(1, requiredExp);

        if (expBar != null)
        {
            expBar.SetLevel(currentLevel);
            expBar.SetExp(currentExp, requiredExp);
        }
    }

    private void OnValidate()
    {
        currentLevel = Mathf.Max(1, currentLevel);
        currentExp = Mathf.Max(0, currentExp);
        requiredExp = Mathf.Max(1, requiredExp);
    }
}


