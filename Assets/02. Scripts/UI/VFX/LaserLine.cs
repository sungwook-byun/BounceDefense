using UnityEngine;

public class LaserLine : MonoBehaviour
{
    [SerializeField] private LineRenderer lineRenderer;
    private float length = 7.2f;
    private float width = 0.04f;
    private int segmentCount = 14;
    private float noiseAmplitude = 0.08f;
    private float flickerSpeed = 34f;
    private Color coreColor = new Color(0.35f, 0.95f, 1f, 1f);
    private int sortingOrder = 30;

    private static Material sharedMaterial;
    private float seed;

    private void Awake()
    {
        EnsureLine();
    }

    private void OnEnable()
    {
        seed = Random.value * 100f;
        EnsureLine();
        DrawLine(1f);
    }

    private void Update()
    {
        float alpha = Mathf.Lerp(0.45f, 1f, Mathf.Abs(Mathf.Sin((Time.time + seed) * flickerSpeed)));
        DrawLine(alpha);
    }

    private void EnsureLine()
    {
        if (lineRenderer == null)
        {
            return;
        }

        lineRenderer.useWorldSpace = false;
        lineRenderer.loop = false;
        lineRenderer.positionCount = Mathf.Max(2, segmentCount);
        lineRenderer.widthMultiplier = width;
        lineRenderer.numCapVertices = 4;
        lineRenderer.numCornerVertices = 4;
        lineRenderer.sortingOrder = sortingOrder;

        if (sharedMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            sharedMaterial = shader != null ? new Material(shader) : new Material(Shader.Find("Default-Line"));
        }

        lineRenderer.sharedMaterial = sharedMaterial;
    }

    private void DrawLine(float alpha)
    {
        if (lineRenderer == null)
        {
            return;
        }

        int count = Mathf.Max(2, segmentCount);
        float startX = length * -0.5f;
        float step = length / (count - 1);

        for (int i = 0; i < count; i++)
        {
            float x = startX + step * i;
            float edgeRatio = i == 0 || i == count - 1 ? 0f : 1f;
            float y = Mathf.Sin((Time.time * flickerSpeed) + seed + i * 1.91f) * noiseAmplitude * edgeRatio;
            lineRenderer.SetPosition(i, new Vector3(x, y, 0f));
        }

        Color color = coreColor;
        color.a = alpha;
        lineRenderer.startColor = color;
        lineRenderer.endColor = color;
        lineRenderer.widthMultiplier = width * Mathf.Lerp(0.75f, 1.25f, alpha);
    }
}


