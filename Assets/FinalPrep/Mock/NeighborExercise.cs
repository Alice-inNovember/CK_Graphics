using System.Collections.Generic;
using UnityEngine;

// 6번. 같은 레이어에 있는 후보 세 개를 대상으로 이웃 판정과 가중치 적용 전의 수치를 계산한다.
// Scene에서 A,B,C의 위치나 회전을 바꾸거나 FOV=360으로 바꿔 결과를 비교한다.
public sealed class NeighborExercise : MonoBehaviour
{
    public Transform[] candidates;
    [Range(0, 360)] public float fieldOfView = 120;
    [Min(0)] public float neighborRadius = 3;
    [Min(0)] public float avoidRadius = 1.5f;
    readonly List<string> names = new();
    string report;

    void Start() => Calculate();

    [ContextMenu("Calculate Vectors")]
    public void Calculate()
    {
        names.Clear();
        int close = 0;
        Vector3 away = Vector3.zero;
        Vector3 forward = Vector3.zero;
        Vector3 center = Vector3.zero;
        foreach (Transform other in candidates)
        {
            if (!other || other == transform || other.gameObject.layer != gameObject.layer) continue;
            Vector3 offset = other.position - transform.position;
            if (offset.sqrMagnitude > neighborRadius * neighborRadius ||
                Vector3.Angle(transform.forward, offset) > fieldOfView * 0.5f) continue;

            names.Add(other.name);
            forward += other.forward;
            center += other.position;
            // 분리의 분모는 회피 반경 안의 개체 수다. 정렬과 결합은 시야 안의 이웃 전체를 센다.
            if (offset.sqrMagnitude < avoidRadius * avoidRadius)
            {
                away -= offset;
                close++;
            }
        }
        Vector3 separation = close > 0 ? away / close : Vector3.zero;
        Vector3 alignment = names.Count > 0 ? forward / names.Count : transform.forward;
        Vector3 cohesion = names.Count > 0 ? center / names.Count - transform.position : Vector3.zero;
        report = $"Neighbors    {string.Join(", ", names)}\n\nSeparation   {separation:F2}\n" +
                 $"Alignment    {alignment:F2}\nCohesion     {cohesion:F2}";
        Debug.Log(report, this);
    }

    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Clamp(Screen.width / 50, 10, 26) };
        GUI.Label(new Rect(Screen.width * 0.51f, Screen.height * 0.3f, Screen.width * 0.49f, Screen.height * 0.7f), report, style);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, avoidRadius);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, neighborRadius);
        foreach (int sign in new[] { -1, 1 })
        {
            var turn = Quaternion.AngleAxis(sign * fieldOfView * 0.5f, transform.up);
            Gizmos.DrawRay(transform.position, turn * transform.forward * neighborRadius);
        }
    }
}
