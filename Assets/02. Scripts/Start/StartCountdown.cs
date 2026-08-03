using System.Collections;
using TMPro;
using UnityEngine;

public class StartCountdown : MonoBehaviour
{
    [SerializeField] private GameObject countdownPanel;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private MonsterSpawner monsterSpawner;
    [SerializeField] private AudioController audioController;
    [SerializeField] private AimInputController aimInput;
    private const int CountdownStartNumber = 3;
    private const float CountInterval = 1f;

    private Coroutine routine;
    private WaitForSecondsRealtime countIntervalWait;
    private float cachedCountInterval = -1f;

    private void Start()
    {
        StartCount();
    }

    public void StartCount()
    {
        if (routine != null)
        {
            return;
        }

        routine = StartCoroutine(CountdownRoutine());
    }

    // 시작 카운트다운 동안 입력을 막고 끝나면 스테이지를 시작하는 함수
    private IEnumerator CountdownRoutine()
    {
        if (aimInput != null)
        {
            aimInput.SetInputLocked(true);
        }

        if (countdownPanel != null)
        {
            countdownPanel.SetActive(true);
        }

        for (int count = CountdownStartNumber; count > 0; count--)
        {
            if (countdownText != null)
            {
                countdownText.text = count.ToString();
            }

            yield return GetIntervalWait();
        }

        if (countdownPanel != null)
        {
            countdownPanel.SetActive(false);
        }

        if (audioController != null)
        {
            audioController.PlayBgm();
        }

        if (monsterSpawner != null)
        {
            monsterSpawner.StartStage();
        }

        if (aimInput != null)
        {
            aimInput.SetInputLocked(false);
        }

        routine = null;
    }


    // 카운트다운 대기 객체를 재사용해 반복 할당을 줄이는 함수
    private WaitForSecondsRealtime GetIntervalWait()
    {
        if (countIntervalWait == null || Mathf.Approximately(cachedCountInterval, CountInterval) == false)
        {
            cachedCountInterval = CountInterval;
            countIntervalWait = new WaitForSecondsRealtime(CountInterval);
        }

        return countIntervalWait;
    }
}





