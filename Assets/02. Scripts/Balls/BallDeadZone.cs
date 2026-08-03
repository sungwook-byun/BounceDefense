using System.Collections.Generic;
using UnityEngine;

public class BallDeadZone : MonoBehaviour
{
    [SerializeField] private BallLauncher ballLauncher;
    [SerializeField] private CloneSkill cloneSkill;

    private readonly Dictionary<Collider2D, BallController> ballCache = new();

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (ballLauncher == null && cloneSkill == null)
        {
            return;
        }

        if (TryGetBall(other, out BallController ball))
        {
            if (ballLauncher != null)
            {
                ballLauncher.ReturnBall(ball);
            }

            if (cloneSkill != null)
            {
                cloneSkill.ReturnBall(ball);
            }
        }
    }

    private bool TryGetBall(Collider2D other, out BallController ball)
    {
        ball = null;

        if (other == null)
        {
            return false;
        }

        if (ballCache.TryGetValue(other, out ball) && ball != null)
        {
            return true;
        }

        ball = other.attachedRigidbody != null
            ? other.attachedRigidbody.GetComponent<BallController>()
            : other.GetComponentInParent<BallController>();

        if (ball == null)
        {
            ballCache.Remove(other);
            return false;
        }

        ballCache[other] = ball;
        return true;
    }
}
