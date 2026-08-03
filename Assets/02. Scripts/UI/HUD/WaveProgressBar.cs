using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WaveProgressBar : MonoBehaviour
{
    [SerializeField] private Image progressFill;
    [SerializeField] private TMP_Text percentText;
    private int totalWaveCount = 20;

    private void Awake()
    {
        SetProgress(0, totalWaveCount);
    }

    private void OnValidate()
    {
        totalWaveCount = Mathf.Max(1, totalWaveCount);
    }

    public void SetProgress(int clearedWaveCount, int totalCount)
    {
        int total = Mathf.Max(1, totalCount);
        int current = Mathf.Clamp(clearedWaveCount, 0, total);
        float ratio = (float)current / total;
        int percent = Mathf.RoundToInt(ratio * 100f);

        if (progressFill != null)
        {
            progressFill.fillAmount = ratio;
        }

        if (percentText != null)
        {
            percentText.text = $"{percent}%";
        }
    }
}

