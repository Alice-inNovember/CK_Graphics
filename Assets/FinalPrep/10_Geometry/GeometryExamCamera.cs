using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class GeometryExamCamera : MonoBehaviour
{
    [ContextMenu("1. Overview")]
    public void Overview() => Look(new Vector3(-7f, 6.5f, -9f), new Vector3(0f, 0.3f, 0f), 5.1f);

    [ContextMenu("2. Reverse Side")]
    public void ReverseSide() => Look(new Vector3(7f, 5.8f, 9f), new Vector3(0f, 0.3f, 0f), 5.1f);

    [ContextMenu("3. Grass Close-Up")]
    public void GrassCloseUp() => Look(new Vector3(5.7f, 1.8f, -4.6f), new Vector3(2.15f, 0.4f, 0f), 2.7f);

    void Look(Vector3 position, Vector3 target, float orthographicSize)
    {
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
        GetComponent<Camera>().orthographicSize = orthographicSize;
    }
}
