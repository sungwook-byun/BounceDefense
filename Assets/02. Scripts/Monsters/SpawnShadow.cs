using UnityEngine;

public class SpawnShadow : MonoBehaviour
{


    public void Show(Vector3 position)
    {
        transform.SetParent(null, true);
        transform.position = position;
        gameObject.SetActive(true);
    }

    public void AttachTo(Transform parent, Vector2 localOffset)
    {
        transform.SetParent(parent, false);
        transform.localPosition = localOffset;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}

