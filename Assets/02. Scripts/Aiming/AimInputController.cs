using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class AimInputController : MonoBehaviour
{
    [SerializeField] private Camera aimCamera;
    [SerializeField] private Transform shootPoint;
    [SerializeField] private AimGuide aimGuide;
    [SerializeField] private Transform playerVisualRoot;
    private bool useDragDirection;
    private float minAimDistance = 0.25f;
    private float minAimUpRatio = 0.25f;

    private bool isAiming;
    private bool inputLocked;
    private Vector2 currentDirection;
    private SpriteRenderer[] playerRenderers;

    public event Action<Vector2> AimChanged;
    public event Action<Vector2> AimReleased;

    private void Awake()
    {
        CachePlayerRenderers();
        SetPlayerFlip(false);

        if (aimGuide != null)
        {
            aimGuide.SetOrigin(shootPoint);
        }
    }

    private void Start()
    {
        if (aimCamera == null)
        {
            Debug.LogWarning($"{nameof(AimInputController)} needs a target camera.", this);
        }

        if (shootPoint == null)
        {
            Debug.LogWarning($"{nameof(AimInputController)} needs a ball spawn point.", this);
        }

        if (aimGuide == null)
        {
            Debug.LogWarning($"{nameof(AimInputController)} needs a trajectory renderer.", this);
        }
    }

    // 터치와 마우스 입력을 읽어 조준 상태를 갱신하는 함수
    private void Update()
    {
        if (inputLocked)
        {
            return;
        }

        if (shootPoint == null || aimGuide == null || aimCamera == null)
        {
            return;
        }

        if (TryGetPointer(out Vector2 screenPosition, out bool pressed, out bool released) == false)
        {
            if (isAiming)
            {
                EndAim(false);
            }

            return;
        }

        if (pressed)
        {
            UpdateAim(screenPosition);
            return;
        }

        if (released)
        {
            EndAim(true);
        }
    }

    public void SetInputLocked(bool locked)
    {
        inputLocked = locked;

        if (inputLocked && aimGuide != null)
        {
            aimGuide.Hide();
            isAiming = false;
        }
    }

    // 현재 입력 장치에서 조준에 사용할 화면 좌표를 가져오는 함수
    private bool TryGetPointer(out Vector2 screenPosition, out bool pressed, out bool released)
    {
        if (Touchscreen.current != null)
        {
            TouchControl touch = Touchscreen.current.primaryTouch;
            screenPosition = touch.position.ReadValue();
            pressed = touch.press.isPressed;
            released = touch.press.wasReleasedThisFrame;

            if (pressed || released)
            {
                if (IsPointerOverUi(touch.touchId.ReadValue()))
                {
                    return false;
                }

                return true;
            }
        }

        if (Mouse.current != null)
        {
            screenPosition = Mouse.current.position.ReadValue();
            pressed = Mouse.current.leftButton.isPressed;
            released = Mouse.current.leftButton.wasReleasedThisFrame;

            if ((pressed || released) && IsPointerOverUi(-1))
            {
                return false;
            }

            return pressed || released;
        }

        screenPosition = Vector2.zero;
        pressed = false;
        released = false;
        return false;
    }

    private bool IsPointerOverUi(int pointerId)
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        if (pointerId >= 0)
        {
            return EventSystem.current.IsPointerOverGameObject(pointerId);
        }

        return EventSystem.current.IsPointerOverGameObject();
    }

    // 화면 좌표를 월드 방향으로 바꾸고 조준선과 캐릭터 방향을 갱신하는 함수
    private void UpdateAim(Vector2 screenPosition)
    {
        Vector2 worldPosition = aimCamera.ScreenToWorldPoint(screenPosition);
        Vector2 spawnPosition = shootPoint.position;
        Vector2 rawDirection = useDragDirection ? spawnPosition - worldPosition : worldPosition - spawnPosition;

        if (rawDirection.magnitude < minAimDistance)
        {
            aimGuide.Hide();
            isAiming = false;
            return;
        }

        currentDirection = ClampToUpperAim(rawDirection.normalized);
        isAiming = true;
        SetPlayerFlip(currentDirection.x > 0f);
        aimGuide.Show(currentDirection);
        AimChanged?.Invoke(currentDirection);
    }

    // 플레이어보다 낮은 방향으로 조준되지 않도록 방향을 보정하는 함수
    private Vector2 ClampToUpperAim(Vector2 direction)
    {
        if (direction.y >= minAimUpRatio)
        {
            return direction;
        }

        float xSign = Mathf.Approximately(direction.x, 0f) ? 0f : Mathf.Sign(direction.x);
        float clampedX = Mathf.Sqrt(1f - minAimUpRatio * minAimUpRatio) * xSign;
        return new Vector2(clampedX, minAimUpRatio).normalized;
    }

    private void CachePlayerRenderers()
    {
        if ((playerRenderers == null || playerRenderers.Length == 0) && playerVisualRoot != null)
        {
            playerRenderers = playerVisualRoot.GetComponentsInChildren<SpriteRenderer>(true);
        }
    }

    private void SetPlayerFlip(bool flipX)
    {
        if (playerRenderers == null)
        {
            return;
        }

        for (int i = 0; i < playerRenderers.Length; i++)
        {
            if (playerRenderers[i] != null)
            {
                playerRenderers[i].flipX = flipX;
            }
        }
    }

    // 조준을 끝내고 발사 이벤트를 전달하는 함수
    private void EndAim(bool release)
    {
        aimGuide.Hide();

        if (release && isAiming)
        {
            AimReleased?.Invoke(currentDirection);
        }

        isAiming = false;
    }
}





