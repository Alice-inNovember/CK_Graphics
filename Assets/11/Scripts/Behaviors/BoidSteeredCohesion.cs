// 부드러운 결합 | BoidCohesion의 중심 방향으로 SmoothDamp를 적용한다.
// 하나의 행동을 여러 새가 공유하므로 감쇠 상태 smoothVelocity는 개체별로 보관한다.
// agentSmoothTime을 늘리면 방향 전환이 느려진다. 기본 결합과 교체해 궤적을 비교한다.
using System.Collections.Generic;
using UnityEngine;

public class BoidSteeredCohesion : BoidCohesion
{
    [Min(0.0001f)] public float agentSmoothTime = 0.5f;

    public override Vector3 CalculateMove(Boid agent, List<Transform> context, FlockMgr flock)
    {
        if (context.Count == 0)
            return Vector3.zero;

        Vector3 desired = base.CalculateMove(agent, context, flock);
        return Vector3.SmoothDamp(agent.transform.forward, desired, ref agent.smoothVelocity, agentSmoothTime);
    }
}
