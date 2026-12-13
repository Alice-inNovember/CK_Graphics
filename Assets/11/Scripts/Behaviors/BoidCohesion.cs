// 결합 | 이웃 평균 위치에서 내 위치를 뺀다. 예를 들어 x=2에서 이웃 x=3,7을 보면 +3.
// 이웃이 없을 때 0을 반환해 0으로 나누는 일을 막는다. 가중치를 낮춰 무리가 퍼지는지 비교한다.
using System.Collections.Generic;
using UnityEngine;

public class BoidCohesion : BoidBehavior
{
    public override Vector3 CalculateMove(Boid agent, List<Transform> context, FlockMgr flock)
    {
        if (context.Count == 0)
            return Vector3.zero;

        Vector3 center = Vector3.zero;
        foreach (Transform neighbor in context)
            center += neighbor.position;
        return center / context.Count - agent.transform.position;
    }
}
