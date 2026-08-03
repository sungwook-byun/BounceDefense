using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExpBar : MonoBehaviour
{
    [SerializeField] private Image expFill;
    [SerializeField] private TMP_Text levelText;

    private void Awake()
    {
        SetExp(0, 1);
    }

    public void SetLevel(int level)
    {
        if (levelText != null)
        {
            levelText.text = Mathf.Max(1, level).ToString();
        }
    }

    public void SetExp(int currentExp, int requiredExp)
    {
        float ratio = requiredExp > 0 ? Mathf.Clamp01((float)currentExp / requiredExp) : 0f;

        if (expFill != null)
        {
            expFill.fillAmount = ratio;
        }
    }

    public void SetFull()
    {
        if (expFill != null)
        {
            expFill.fillAmount = 1f;
        }
    }
}
