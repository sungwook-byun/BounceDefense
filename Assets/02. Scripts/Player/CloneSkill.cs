using System.Collections;
using UnityEngine;

public class CloneSkill : MonoBehaviour
{
    [SerializeField] private BallLauncher sourceLauncher;
    [SerializeField] private Transform playerRoot;
    [SerializeField] private PlayerClone leftClone;
    [SerializeField] private PlayerClone rightClone;
    [SerializeField] private CloneShooter leftShooter;
    [SerializeField] private CloneShooter rightShooter;
    private Vector2 leftOffset = new Vector2(-1.2f, 0f);
    private Vector2 rightOffset = new Vector2(1.2f, 0f);
    private float duration = 10f;
    private float spawnMoveDuration = 0.3f;
    private float hideDuration = 0.2f;

    private Coroutine activeRoutine;
    private WaitForSecondsRealtime durationWait;
    private float cachedDuration = -1f;
    private bool active;

    public bool IsActive => active;

    private void Awake()
    {
        if (leftClone != null)
        {
            leftClone.HideImmediate();
        }

        if (rightClone != null)
        {
            rightClone.HideImmediate();
        }

        SetCloneShooters(false);
    }

    private void OnDisable()
    {
        StopSkill(true);
    }

    // 분신을 양옆으로 등장시키고 일정 시간 동안 본체 발사를 따라 하게 하는 함수
    public void Activate()
    {
        StopSkill(true);
        activeRoutine = StartCoroutine(ActivateRoutine());
    }

    public void ReturnBall(BallController ball)
    {
        if (leftShooter != null && leftShooter.TryReturnBall(ball))
        {
            return;
        }

        if (rightShooter != null)
        {
            rightShooter.TryReturnBall(ball);
        }
    }

    private IEnumerator ActivateRoutine()
    {
        active = true;
        SetCloneShooters(true);

        if (sourceLauncher != null)
        {
            sourceLauncher.NormalBallLaunched += ShootWithClones;
            sourceLauncher.AimDirectionChanged += TurnClones;

            if (sourceLauncher.HasAimDirection)
            {
                FlipClones(sourceLauncher.AimDirection);
            }
        }

        Vector3 center = GetPlayerPosition();

        if (leftClone != null)
        {
            leftClone.Show(center, center + (Vector3)leftOffset, spawnMoveDuration);
        }

        if (rightClone != null)
        {
            rightClone.Show(center, center + (Vector3)rightOffset, spawnMoveDuration);
        }

        yield return GetDurationWait();
        StopSkill(false);
    }

    // 본체 노멀 볼 발사 신호를 받아 양쪽 분신도 같은 방향으로 발사하는 함수
    private void ShootWithClones(Vector2 direction, float speed)
    {
        if (active == false)
        {
            return;
        }

        if (leftShooter != null)
        {
            leftShooter.Launch(direction, speed);
        }

        if (rightShooter != null)
        {
            rightShooter.Launch(direction, speed);
        }
    }

    // 분신과 분신이 발사한 공을 정리하고 본체 발사 구독을 해제하는 함수
    private void StopSkill(bool immediate)
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        if (sourceLauncher != null)
        {
            sourceLauncher.NormalBallLaunched -= ShootWithClones;
            sourceLauncher.AimDirectionChanged -= TurnClones;
        }

        active = false;
        SetCloneShooters(false);

        if (leftShooter != null)
        {
            leftShooter.StopAllBalls();
        }

        if (rightShooter != null)
        {
            rightShooter.StopAllBalls();
        }

        if (leftClone != null)
        {
            if (immediate)
            {
                leftClone.HideImmediate();
            }
            else
            {
                leftClone.Hide(hideDuration);
            }
        }

        if (rightClone != null)
        {
            if (immediate)
            {
                rightClone.HideImmediate();
            }
            else
            {
                rightClone.Hide(hideDuration);
            }
        }
    }

    private void SetCloneShooters(bool value)
    {
        if (leftShooter != null)
        {
            leftShooter.SetActive(value);
        }

        if (rightShooter != null)
        {
            rightShooter.SetActive(value);
        }
    }

    private void TurnClones(Vector2 direction)
    {
        if (active)
        {
            FlipClones(direction);
        }
    }

    private void FlipClones(Vector2 direction)
    {
        bool flipX = direction.x > 0f;

        if (leftClone != null)
        {
            leftClone.SetFlip(flipX);
        }

        if (rightClone != null)
        {
            rightClone.SetFlip(flipX);
        }
    }

    private Vector3 GetPlayerPosition()
    {
        return playerRoot != null ? playerRoot.position : transform.position;
    }

    private WaitForSecondsRealtime GetDurationWait()
    {
        if (durationWait == null || Mathf.Approximately(cachedDuration, duration) == false)
        {
            cachedDuration = duration;
            durationWait = new WaitForSecondsRealtime(duration);
        }

        return durationWait;
    }
}




