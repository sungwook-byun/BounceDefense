using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class ClickSkillButton : MonoBehaviour
{
    [SerializeField] private Button skillButton;
    [SerializeField] private Image gaugeFill;
    [SerializeField] private Image readyGlow;
    [SerializeField] private int requiredKillCount = 30;
    [SerializeField] private UnityEvent onUse;

    private const float ReadyScale = 1.05f;
    private const float ReadyPulseSpeed = 4f;

    private int killCount;
    private Vector3 baseScale;
    private Color baseGlowColor;
    private bool hasGlowColor;

    private void Awake()
    {
        baseScale = transform.localScale;

        if (readyGlow != null)
        {
            baseGlowColor = readyGlow.color;
            hasGlowColor = true;
            readyGlow.gameObject.SetActive(false);
        }

        if (skillButton != null)
        {
            skillButton.onClick.AddListener(Use);
        }

        ResetGauge();
    }

    private void Update()
    {
        if (IsReady() == false)
        {
            return;
        }

        float pulse = (Mathf.Sin(Time.unscaledTime * ReadyPulseSpeed) + 1f) * 0.5f;
        transform.localScale = Vector3.Lerp(baseScale, baseScale * ReadyScale, pulse);

        if (readyGlow != null)
        {
            Color color = hasGlowColor ? baseGlowColor : readyGlow.color;
            color.a = Mathf.Lerp(0.25f, 1f, pulse);
            readyGlow.color = color;
        }
    }

    private void OnDestroy()
    {
        if (skillButton != null)
        {
            skillButton.onClick.RemoveListener(Use);
        }
    }

    private void OnValidate()
    {
        requiredKillCount = Mathf.Max(1, requiredKillCount);
    }

    // 몬스터 처치 수를 누적하고 스킬 게이지를 갱신하는 함수
    public void AddKill()
    {
        if (IsReady())
        {
            return;
        }

        killCount = Mathf.Clamp(killCount + 1, 0, requiredKillCount);
        Refresh();
    }

    public void ResetGauge()
    {
        killCount = 0;
        Refresh();
    }

    // 게이지가 가득 찼을 때 클릭 스킬을 실행하는 함수
    public void Use()
    {
        if (IsReady() == false)
        {
            return;
        }

        onUse?.Invoke();
        ResetGauge();
    }

    private bool IsReady()
    {
        return killCount >= requiredKillCount;
    }

    // 현재 처치 수에 맞춰 게이지와 사용 가능 상태를 갱신하는 함수
    private void Refresh()
    {
        float ratio = Mathf.Clamp01((float)killCount / requiredKillCount);
        bool ready = IsReady();

        if (gaugeFill != null)
        {
            gaugeFill.fillAmount = ratio;
        }

        if (skillButton != null)
        {
            skillButton.interactable = ready;
        }

        if (readyGlow != null)
        {
            readyGlow.gameObject.SetActive(ready);
        }

        if (ready == false)
        {
            transform.localScale = baseScale;

            if (readyGlow != null && hasGlowColor)
            {
                readyGlow.color = baseGlowColor;
            }
        }
    }
}




