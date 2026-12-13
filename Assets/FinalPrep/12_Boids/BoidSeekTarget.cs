using System.Collections.Generic;
using UnityEngine;

// 12강 응용. Assets/11/Lab04Flock 씬의 Controller 인스턴스에 추가하고 씬의 Target을 연결한다.
// Behaviors와 Weights를 함께 한 칸 늘린 뒤 마지막에 이 컴포넌트와 가중치 2를 넣는다.
// 개체별로 방향을 계산하되 목표는 공유한다. 이웃이 없는 새도 목표를 찾을 수 있다.
public sealed class BoidSeekTarget : BoidBehavior
{
    public Transform target;
    [Min(0.01f)] public float slowRadius = 3f;

    public override Vector3 CalculateMove(Boid agent, List<Transform> context, FlockMgr flock)
    {
        if (!target) return Vector3.zero;
        Vector3 delta = target.position - agent.transform.position;
        // 멀면 단위 방향, 가까우면 거리에 비례해 영향이 작아진다.
        // FlockMgr.minSpeed가 양수면 목표를 지나칠 수 있다. 정지 실험은 0으로 둔다.
        return Vector3.ClampMagnitude(delta / slowRadius, 1f);
    }
}
