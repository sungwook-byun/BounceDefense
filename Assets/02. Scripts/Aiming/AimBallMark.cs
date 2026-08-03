using UnityEngine;

public class AimBallMark : MonoBehaviour
{
    [SerializeField] private Sprite referenceSprite;
    [SerializeField] private float baseRadius = 0.28f;
    private float sizeMultiplier = 1f;
    private float arcWidth = 0.035f;
    private float arcLengthDegrees = 55f;
    private int arcSegments = 12;
    private float centerDotRadius = 0.055f;
    private int centerDotSegments = 24;
    private Color arcColor = new Color(1f, 1f, 1f, 0.95f);
    private Color centerDotColor = new Color(1f, 0.08f, 0.06f, 1f);
    private string sortingLayerName = "Default";
    private int sortingOrder = 110;
    private float rotationSpeed = 180f;

    private Material arcMaterial;
    private Material dotMaterial;
    private Mesh centerDotMesh;
    private Transform visualRoot;
    private float currentRadius;
    private float currentCenterDotRadius;

    private void Awake()
    {
        Build();
    }

    private void OnValidate()
    {
        baseRadius = Mathf.Max(0.001f, baseRadius);
        sizeMultiplier = Mathf.Max(0.001f, sizeMultiplier);
        arcWidth = Mathf.Max(0.001f, arcWidth);
        arcLengthDegrees = Mathf.Clamp(arcLengthDegrees, 1f, 89f);
        arcSegments = Mathf.Max(2, arcSegments);
        centerDotRadius = Mathf.Max(0.001f, centerDotRadius);
        centerDotSegments = Mathf.Max(8, centerDotSegments);
    }

    private void Update()
    {
        if (visualRoot != null)
        {
            visualRoot.Rotate(0f, 0f, -rotationSpeed * Time.deltaTime);
        }
    }

    private void OnDestroy()
    {
        ClearGeneratedAssets();
    }

    private void Build()
    {
        ClearChildren();
        CreateMaterials();
        CalculateSize();

        GameObject rootObject = new GameObject("VisualRoot");
        rootObject.transform.SetParent(transform, false);
        visualRoot = rootObject.transform;

        CreateArc("Arc_0", 45f);
        CreateArc("Arc_1", 135f);
        CreateArc("Arc_2", 225f);
        CreateArc("Arc_3", 315f);
        CreateCenterDot();
    }

    private void ClearChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;

            if (Application.isPlaying)
            {
                Destroy(child);
            }
            else
            {
                DestroyImmediate(child);
            }
        }
    }

    private void CreateMaterials()
    {
        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        arcMaterial = new Material(shader);
        arcMaterial.color = arcColor;

        dotMaterial = new Material(shader);
        dotMaterial.color = centerDotColor;
    }

    private void CreateArc(string objectName, float centerAngle)
    {
        GameObject arcObject = new GameObject(objectName);
        arcObject.transform.SetParent(visualRoot, false);

        LineRenderer arc = arcObject.AddComponent<LineRenderer>();
        arc.useWorldSpace = false;
        arc.sharedMaterial = arcMaterial;
        arc.startColor = arcColor;
        arc.endColor = arcColor;
        arc.startWidth = arcWidth;
        arc.endWidth = arcWidth;
        arc.numCapVertices = 6;
        arc.numCornerVertices = 6;
        arc.positionCount = arcSegments + 1;
        arc.sortingLayerName = sortingLayerName;
        arc.sortingOrder = sortingOrder;

        float startAngle = centerAngle - arcLengthDegrees * 0.5f;
        float angleStep = arcLengthDegrees / arcSegments;

        for (int i = 0; i <= arcSegments; i++)
        {
            float angle = (startAngle + angleStep * i) * Mathf.Deg2Rad;
            Vector3 position = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * currentRadius;
            arc.SetPosition(i, position);
        }
    }

    private void CreateCenterDot()
    {
        GameObject dotObject = new GameObject("CenterDot");
        dotObject.transform.SetParent(visualRoot, false);

        MeshFilter meshFilter = dotObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = dotObject.AddComponent<MeshRenderer>();

        centerDotMesh = CreateCircleMesh();
        meshFilter.sharedMesh = centerDotMesh;
        meshRenderer.sharedMaterial = dotMaterial;
        meshRenderer.sortingLayerName = sortingLayerName;
        meshRenderer.sortingOrder = sortingOrder + 1;
    }

    private Mesh CreateCircleMesh()
    {
        Vector3[] vertices = new Vector3[centerDotSegments + 1];
        int[] triangles = new int[centerDotSegments * 3];

        vertices[0] = Vector3.zero;

        for (int i = 0; i < centerDotSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / centerDotSegments;
            vertices[i + 1] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * currentCenterDotRadius;
        }

        for (int i = 0; i < centerDotSegments; i++)
        {
            int triangleIndex = i * 3;
            triangles[triangleIndex] = 0;
            triangles[triangleIndex + 1] = i + 1;
            triangles[triangleIndex + 2] = i == centerDotSegments - 1 ? 1 : i + 2;
        }

        Mesh mesh = new Mesh
        {
            name = "AimPreviewCenterDot"
        };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    private void CalculateSize()
    {
        float radiusSource = baseRadius;

        if (referenceSprite == null)
        {
            currentRadius = radiusSource * sizeMultiplier;
            currentCenterDotRadius = centerDotRadius * sizeMultiplier;
            return;
        }

        Vector2 spriteSize = referenceSprite.bounds.size;
        radiusSource = Mathf.Max(spriteSize.x, spriteSize.y) * 0.5f;
        currentRadius = radiusSource * sizeMultiplier;
        currentCenterDotRadius = currentRadius * 0.2f;
    }

    private void ClearGeneratedAssets()
    {
        DestroyGenerated(arcMaterial);
        DestroyGenerated(dotMaterial);
        DestroyGenerated(centerDotMesh);

        arcMaterial = null;
        dotMaterial = null;
        centerDotMesh = null;
    }

    private void DestroyGenerated(UnityEngine.Object target)
    {
        if (target == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }
}


