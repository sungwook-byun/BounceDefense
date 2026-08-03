using System.Collections.Generic;
using UnityEngine;

public class CloneShooter : MonoBehaviour
{
    [SerializeField] private BallLauncher sourceLauncher;
    [SerializeField] private BallController cloneBallPrefab;
    [SerializeField] private Transform shootPoint;
    private const int InitialPoolSize = 5;
    private const int MaxPoolSize = 20;

    private readonly List<BallController> balls = new();
    private ShooterFireFeedback fireFeedback;
    private bool active;

    private void Awake()
    {
        fireFeedback = GetComponent<ShooterFireFeedback>();
        EnsurePoolSize(InitialPoolSize);
        StopAllBalls();
    }


    public void SetActive(bool value)
    {
        active = value;
    }

    public void Launch(Vector2 direction, float speed)
    {
        if (active == false)
        {
            return;
        }

        BallController ball = GetIdleBall();

        if (ball == null)
        {
            ball = CreateBall();
        }

        if (ball == null)
        {
            return;
        }

        if (sourceLauncher != null)
        {
            sourceLauncher.SetupCloneBall(ball);
        }

        ball.Launch(GetShootPosition(), direction, speed);
        PlayShootMotion(direction);

        if (sourceLauncher != null)
        {
            sourceLauncher.PlayShootSfx();
        }
    }

    public bool TryReturnBall(BallController ball)
    {
        if (ContainsBall(ball) == false)
        {
            return false;
        }

        ball.StopAndHide(GetShootPosition());
        return true;
    }

    public void StopAllBalls()
    {
        for (int i = 0; i < balls.Count; i++)
        {
            if (balls[i] != null)
            {
                balls[i].StopAndHide(GetShootPosition());
            }
        }
    }

    private void EnsurePoolSize(int targetCount)
    {
        if (cloneBallPrefab == null)
        {
            return;
        }

        while (balls.Count < targetCount && balls.Count < MaxPoolSize)
        {
            CreateBall();
        }
    }

    private BallController CreateBall()
    {
        if (cloneBallPrefab == null || balls.Count >= MaxPoolSize)
        {
            return null;
        }

        BallController ball = Instantiate(cloneBallPrefab, GetShootPosition(), Quaternion.identity, GetPoolRoot());
        ball.name = $"{name}_Ball_{balls.Count + 1:00}";

        if (sourceLauncher != null)
        {
            sourceLauncher.SetupCloneBall(ball);
        }

        ball.StopAndHide(GetShootPosition());
        balls.Add(ball);
        return ball;
    }

    private BallController GetIdleBall()
    {
        for (int i = 0; i < balls.Count; i++)
        {
            if (balls[i] != null && balls[i].IsFlying == false)
            {
                return balls[i];
            }
        }

        return null;
    }

    private bool ContainsBall(BallController ball)
    {
        for (int i = 0; i < balls.Count; i++)
        {
            if (balls[i] == ball)
            {
                return true;
            }
        }

        return false;
    }

    private Vector2 GetShootPosition()
    {
        return shootPoint != null ? shootPoint.position : transform.position;
    }

    private Transform GetPoolRoot()
    {
        return transform;
    }

    private void PlayShootMotion(Vector2 direction)
    {
        if (fireFeedback != null)
        {
            fireFeedback.RefreshStartPosition();
            fireFeedback.Play(direction);
        }
    }
}


