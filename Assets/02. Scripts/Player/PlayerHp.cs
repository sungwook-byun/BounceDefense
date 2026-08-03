using System.Collections;
using UnityEngine;

public class PlayerHp : MonoBehaviour
{
    [SerializeField] private PlayerHpBar hpBarView;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Transform playerRoot;
    [SerializeField] private Transform screenShakeRoot;
    private float deathRotationDuration = 1f;
    private float deathZRotation = -60f;
    private float gameOverDelay = 1f;
    private bool pauseOnGameOver = true;
    private const float HitShakeDuration = 0.22f;
    private const float HitShakeMagnitude = 0.18f;
    private const float HitShakeFrequency = 35f;
    [SerializeField] private int maxHealth = 300;
    private int currentHealth;

    private Coroutine gameOverRoutine;
    private Coroutine screenShakeRoutine;
    private Vector3 screenShakeBaseLocalPosition;
    private WaitForSeconds gameOverDelayWait;
    private float cachedGameOverDelay = -1f;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => currentHealth <= 0;
    public event System.Action Died;

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        currentHealth = maxHealth;
        ResetRotation();

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        UpdateView();
    }

    // 플레이어 피해를 적용하고 체력과 피격 피드백을 갱신하는 함수
    public void TakeDamage(int damage)
    {
        if (IsDead)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(1, damage));
        PlayScreenShake();
        UpdateView();

        if (currentHealth <= 0)
        {
            StartGameOver();
        }
    }


    private void UpdateView()
    {
        if (hpBarView != null)
        {
            hpBarView.SetHealth(currentHealth, maxHealth);
        }
    }

    // 플레이어 피격 시 화면 흔들림을 시작하는 함수
    private void PlayScreenShake()
    {
        if (screenShakeRoot == null)
        {
            return;
        }

        if (screenShakeRoutine != null)
        {
            StopCoroutine(screenShakeRoutine);
            screenShakeRoot.localPosition = screenShakeBaseLocalPosition;
        }

        screenShakeBaseLocalPosition = screenShakeRoot.localPosition;
        screenShakeRoutine = StartCoroutine(ScreenShakeRoutine());
    }

    private IEnumerator ScreenShakeRoutine()
    {
        float time = 0f;
        float duration = Mathf.Max(0.01f, HitShakeDuration);

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float ratio = 1f - Mathf.Clamp01(time / duration);
            float offsetX = Mathf.Sin(time * HitShakeFrequency) * HitShakeMagnitude * ratio;
            float offsetY = Mathf.Cos(time * HitShakeFrequency * 0.8f) * HitShakeMagnitude * 0.45f * ratio;
            screenShakeRoot.localPosition = screenShakeBaseLocalPosition + new Vector3(offsetX, offsetY, 0f);
            yield return null;
        }

        screenShakeRoot.localPosition = screenShakeBaseLocalPosition;
        screenShakeRoutine = null;
    }
    // 체력이 모두 소진되면 사망 이벤트와 게임오버 흐름을 시작하는 함수
    private void StartGameOver()
    {
        if (gameOverRoutine != null)
        {
            return;
        }

        Died?.Invoke();
        gameOverRoutine = StartCoroutine(ShowGameOverLate());
    }

    private IEnumerator ShowGameOverLate()
    {
        yield return RotateOnDeath();
        yield return GetGameOverWait();

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        if (pauseOnGameOver)
        {
            Time.timeScale = 0f;
        }

        gameOverRoutine = null;
    }

    private IEnumerator RotateOnDeath()
    {
        if (playerRoot == null)
        {
            yield break;
        }

        float time = 0f;
        float safeDuration = Mathf.Max(0.01f, deathRotationDuration);
        Vector3 startEuler = playerRoot.localEulerAngles;
        float startZ = ClampAngle(startEuler.z);

        while (time < safeDuration)
        {
            time += Time.deltaTime;
            float ratio = Mathf.Clamp01(time / safeDuration);
            float z = Mathf.LerpAngle(startZ, deathZRotation, ratio);
            playerRoot.localEulerAngles = new Vector3(startEuler.x, startEuler.y, z);
            yield return null;
        }

        playerRoot.localEulerAngles = new Vector3(startEuler.x, startEuler.y, deathZRotation);
    }

    private void ResetRotation()
    {
        if (playerRoot == null)
        {
            return;
        }

        Vector3 euler = playerRoot.localEulerAngles;
        playerRoot.localEulerAngles = new Vector3(euler.x, euler.y, 0f);
    }

    private float ClampAngle(float angle)
    {
        return angle > 180f ? angle - 360f : angle;
    }

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        currentHealth = maxHealth;
        deathRotationDuration = Mathf.Max(0.01f, deathRotationDuration);
        gameOverDelay = Mathf.Max(0f, gameOverDelay);
    }

    private WaitForSeconds GetGameOverWait()
    {
        if (gameOverDelayWait == null || Mathf.Approximately(cachedGameOverDelay, gameOverDelay) == false)
        {
            cachedGameOverDelay = gameOverDelay;
            gameOverDelayWait = new WaitForSeconds(gameOverDelay);
        }

        return gameOverDelayWait;
    }
}






