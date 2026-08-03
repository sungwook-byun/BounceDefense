using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class AimGuide : MonoBehaviour
{
    [SerializeField] private LayerMask wallLayerMask;
    [SerializeField] private LayerMask stopLayerMask;
    private float maxDistance = 16f;
    private int maxReflectionCount = 1;
    [SerializeField] private float trajectoryRadius = 0.12f;
    private float lineWidth = 0.05f;
    private float surfaceOffset = 0.02f;
    private Color startColor = new Color(1f, 1f, 1f, 0.38f);
    private Color endColor = new Color(1f, 1f, 1f, 0.22f);
    private string sortingLayerName = "Default";
    private int sortingOrder = 100;
    [SerializeField] private Transform previewBall;
    private bool useDashedLine = true;
    private int dashTextureWidth = 32;
    private float dashFillRatio = 0.45f;
    private float dashTiling = 1.5f;
    private float dashFlowSpeed = 0.8f;
    private bool useMovingDots = true;
    private int maxDotCount = 96;
    private float dotSpacing = 0.4f;
    private float dotLength = 0.3f;
    private float dotRadius = 0.025f;
    private Color dotColor = new Color(1f, 1f, 1f, 0.95f);
    private float dotOpacity = 0.38f;
    private bool keepPreviewBallVisible = true;

    private readonly List<Vector3> points = new();
    private readonly List<float> segmentLengths = new();
    private readonly List<Transform> dotTransforms = new();
    private readonly List<LineRenderer> dotRenderers = new();
    private readonly List<Vector3> dashPositions = new();
    private readonly RaycastHit2D[] castResults = new RaycastHit2D[1];
    private LineRenderer lineRenderer;
    private Material lineMaterial;
    private Material dotMaterial;
    private Texture2D dashTexture;
    private float dashOffset;
    private float dotFlowOffset;
    private float totalPathLength;
    private static readonly int MainTexProperty = Shader.PropertyToID("_MainTex");
    private static readonly int BaseMapProperty = Shader.PropertyToID("_BaseMap");
    private static readonly int MainTexStProperty = Shader.PropertyToID("_MainTex_ST");
    private static readonly int BaseMapStProperty = Shader.PropertyToID("_BaseMap_ST");
    private Transform origin;

    public Transform Origin => origin;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        SetupLine();
        MakeDots();
        Hide();
    }

    private void Update()
    {
        AnimateDash();
        MoveDots();
    }

    private void OnDestroy()
    {
        DestroyRuntimeObject(lineMaterial);
        DestroyRuntimeObject(dotMaterial);
        DestroyRuntimeObject(dashTexture);
    }

    private void DestroyRuntimeObject(UnityEngine.Object target)
    {
        if (target != null)
        {
            Destroy(target);
        }
    }
    public void SetOrigin(Transform newOrigin)
    {
        origin = newOrigin;
    }

    public void Show(Vector2 direction)
    {
        if (origin == null || direction.sqrMagnitude <= 0.0001f)
        {
            Hide();
            return;
        }

        BuildPath(direction.normalized);
        DrawLine();
        DrawDots();

        MovePreviewBall();
    }

    public void Hide()
    {
        if (lineRenderer == null)
        {
            return;
        }

        lineRenderer.enabled = false;
        lineRenderer.positionCount = 0;
        SetDotsVisible(false);

        if (previewBall != null && keepPreviewBallVisible == false)
        {
            previewBall.gameObject.SetActive(false);
        }
    }

    private void SetupLine()
    {
        if (lineRenderer.sharedMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");

            if (shader != null)
            {
                lineMaterial = new Material(shader);
                lineRenderer.material = lineMaterial;
            }
        }
        else
        {
            lineMaterial = new Material(lineRenderer.sharedMaterial);
            lineRenderer.material = lineMaterial;
        }

        if (useDashedLine && lineMaterial != null)
        {
            dashTexture = MakeDashTexture();
            lineMaterial.mainTexture = dashTexture;
            lineMaterial.SetTexture(MainTexProperty, dashTexture);

            if (lineMaterial.HasProperty(BaseMapProperty))
            {
                lineMaterial.SetTexture(BaseMapProperty, dashTexture);
            }

            SetDashTexture(Vector2.zero);
            lineRenderer.textureMode = LineTextureMode.Tile;
        }

        lineRenderer.useWorldSpace = true;
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.startColor = startColor;
        lineRenderer.endColor = endColor;
        lineRenderer.numCapVertices = 4;
        lineRenderer.numCornerVertices = 4;
        lineRenderer.sortingLayerName = sortingLayerName;
        lineRenderer.sortingOrder = sortingOrder;
    }

    private void DrawLine()
    {
        if (useMovingDots)
        {
            lineRenderer.enabled = false;
            lineRenderer.positionCount = 0;
            return;
        }

        lineRenderer.enabled = points.Count >= 2;
        lineRenderer.positionCount = points.Count;

        for (int i = 0; i < points.Count; i++)
        {
            lineRenderer.SetPosition(i, points[i]);
        }
    }

    private Texture2D MakeDashTexture()
    {
        int width = Mathf.Max(4, dashTextureWidth);
        int filledWidth = Mathf.Clamp(Mathf.RoundToInt(width * dashFillRatio), 1, width - 1);
        Texture2D texture = new Texture2D(width, 1, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Point
        };

        for (int x = 0; x < width; x++)
        {
            texture.SetPixel(x, 0, x < filledWidth ? Color.white : Color.clear);
        }

        texture.Apply();
        return texture;
    }

    private void AnimateDash()
    {
        if (useMovingDots || useDashedLine == false || lineMaterial == null || lineRenderer.enabled == false)
        {
            return;
        }

        dashOffset -= dashFlowSpeed * Time.deltaTime;
        SetDashTexture(new Vector2(dashOffset, 0f));
    }

    private void SetDashTexture(Vector2 offset)
    {
        Vector4 textureTransform = new Vector4(dashTiling, 1f, offset.x, offset.y);
        lineMaterial.mainTextureScale = new Vector2(dashTiling, 1f);
        lineMaterial.mainTextureOffset = offset;

        if (lineMaterial.HasProperty(MainTexStProperty))
        {
            lineMaterial.SetVector(MainTexStProperty, textureTransform);
        }

        if (lineMaterial.HasProperty(BaseMapStProperty))
        {
            lineMaterial.SetVector(BaseMapStProperty, textureTransform);
        }
    }

    // 공 반지름을 고려해 벽과 몬스터 반사 경로를 계산하는 함수
    private void BuildPath(Vector2 direction)
    {
        points.Clear();
        segmentLengths.Clear();
        totalPathLength = 0f;

        Vector2 currentOrigin = origin.position;

        points.Add(currentOrigin);

        for (int i = 0; i <= maxReflectionCount; i++)
        {
            LayerMask hitLayerMask = wallLayerMask | stopLayerMask;
            RaycastHit2D hit = CastPath(currentOrigin, direction, maxDistance, hitLayerMask);

            if (hit.collider == null)
            {
                points.Add(currentOrigin + direction * maxDistance);
                break;
            }

            Vector2 hitCenter = trajectoryRadius > 0f ? hit.centroid : hit.point;
            points.Add(hitCenter);

            if (IsInLayer(hit.collider.gameObject.layer, wallLayerMask) == false)
            {
                break;
            }

            direction = Vector2.Reflect(direction, hit.normal).normalized;
            currentOrigin = hitCenter + direction * surfaceOffset;
        }

        CacheLengths();
    }

    private void CacheLengths()
    {
        for (int i = 0; i < points.Count - 1; i++)
        {
            float length = Vector3.Distance(points[i], points[i + 1]);
            segmentLengths.Add(length);
            totalPathLength += length;
        }
    }

    private void MovePreviewBall()
    {
        if (previewBall == null)
        {
            return;
        }

        if (points.Count == 0)
        {
            previewBall.gameObject.SetActive(false);
            return;
        }

        previewBall.position = points[^1];
        previewBall.gameObject.SetActive(true);
    }

    // 원형 캐스트로 실제 공 크기에 맞는 충돌 지점을 찾는 함수
    private RaycastHit2D CastPath(Vector2 castOrigin, Vector2 direction, float distance, LayerMask layerMask)
    {
        ContactFilter2D filter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = layerMask,
            useTriggers = true
        };

        int hitCount = trajectoryRadius > 0f
            ? Physics2D.CircleCast(castOrigin, trajectoryRadius, direction, filter, castResults, distance)
            : Physics2D.Raycast(castOrigin, direction, filter, castResults, distance);
        return hitCount > 0 ? castResults[0] : default;
    }

    private bool IsInLayer(int layer, LayerMask layerMask)
    {
        return (layerMask.value & (1 << layer)) != 0;
    }

    private void MakeDots()
    {
        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        Color visibleDotColor = new Color(dotColor.r, dotColor.g, dotColor.b, Mathf.Clamp01(dotOpacity));
        dotMaterial = new Material(shader)
        {
            color = visibleDotColor
        };

        for (int i = 0; i < maxDotCount; i++)
        {
            GameObject dotObject = new GameObject($"AimDot_{i:00}");
            dotObject.transform.SetParent(transform, false);

            LineRenderer dotRenderer = dotObject.AddComponent<LineRenderer>();
            dotRenderer.sharedMaterial = dotMaterial;
            dotRenderer.useWorldSpace = true;
            dotRenderer.startWidth = dotRadius * 2f;
            dotRenderer.endWidth = dotRadius * 2f;
            dotRenderer.startColor = visibleDotColor;
            dotRenderer.endColor = visibleDotColor;
            dotRenderer.numCapVertices = 4;
            dotRenderer.numCornerVertices = 4;
            dotRenderer.textureMode = LineTextureMode.Stretch;
            dotRenderer.sortingLayerName = sortingLayerName;
            dotRenderer.sortingOrder = sortingOrder;

            dotObject.SetActive(false);
            dotTransforms.Add(dotObject.transform);
            dotRenderers.Add(dotRenderer);
        }
    }

    private void MoveDots()
    {
        if (useMovingDots == false || totalPathLength <= 0f)
        {
            return;
        }

        dotFlowOffset = Mathf.Repeat(dotFlowOffset + dashFlowSpeed * Time.deltaTime, dotSpacing);
        DrawDots();
    }

    // 계산된 경로 위에 흐르는 점선 조준선을 배치하는 함수
    private void DrawDots()
    {
        if (useMovingDots == false || totalPathLength <= 0f || points.Count < 2)
        {
            SetDotsVisible(false);
            return;
        }

        int activeDotCount = Mathf.Min(maxDotCount, Mathf.CeilToInt(totalPathLength / dotSpacing));

        for (int i = 0; i < dotTransforms.Count; i++)
        {
            bool active = i < activeDotCount;
            dotTransforms[i].gameObject.SetActive(active);

            if (active == false)
            {
                continue;
            }

            float distance = Mathf.Repeat(dotFlowOffset + i * dotSpacing, totalPathLength);
            if (TryMakeDash(distance, dashPositions) == false)
            {
                dotTransforms[i].gameObject.SetActive(false);
                continue;
            }

            dotRenderers[i].positionCount = dashPositions.Count;

            for (int j = 0; j < dashPositions.Count; j++)
            {
                dotRenderers[i].SetPosition(j, dashPositions[j]);
            }
        }
    }

    private Vector3 GetPointAt(float distance)
    {
        float remainDistance = distance;

        for (int i = 0; i < segmentLengths.Count; i++)
        {
            float segmentLength = segmentLengths[i];

            if (remainDistance <= segmentLength)
            {
                float t = segmentLength <= 0f ? 0f : remainDistance / segmentLength;
                return Vector3.Lerp(points[i], points[i + 1], t);
            }

            remainDistance -= segmentLength;
        }

        return points[^1];
    }

    // 꺾이는 지점을 포함해 하나의 점선 조각을 만드는 함수
    private bool TryMakeDash(float centerDistance, List<Vector3> results)
    {
        results.Clear();

        float halfLength = Mathf.Max(0.001f, dotLength) * 0.5f;
        float startDistance = centerDistance - halfLength;
        float endDistance = centerDistance + halfLength;

        if (endDistance <= 0f || startDistance >= totalPathLength)
        {
            return false;
        }

        startDistance = Mathf.Max(0f, startDistance);
        endDistance = Mathf.Min(totalPathLength, endDistance);

        if (endDistance - startDistance <= 0.001f)
        {
            return false;
        }

        results.Add(GetPointAt(startDistance));

        float cornerDistance = 0f;

        for (int i = 0; i < segmentLengths.Count - 1; i++)
        {
            cornerDistance += segmentLengths[i];

            if (cornerDistance > startDistance && cornerDistance < endDistance)
            {
                results.Add(points[i + 1]);
            }
        }

        results.Add(GetPointAt(endDistance));

        return results.Count >= 2;
    }

    private void SetDotsVisible(bool active)
    {
        for (int i = 0; i < dotTransforms.Count; i++)
        {
            dotTransforms[i].gameObject.SetActive(active);
        }
    }
}






