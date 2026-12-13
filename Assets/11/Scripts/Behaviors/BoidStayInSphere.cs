// 영역 유지 | 이웃과 무관하게 군집 중심으로 돌아오게 한다. t=거리/반경.
// t<0.9에서는 영향이 없고 경계에서는 중심 벡터에 t²을 곱한다. 최종 세기는 Controller가 제한한다.
using System.Collections.Generic;
using UnityEngine;

public class BoidStayInSphere : BoidBehavior
{
    [Min(0.01f)] public float radius = 20f;

    public override Vector3 CalculateMove(Boid agent, List<Transform> context, FlockMgr flock)
    {
        Vector3 toCenter = flock.transform.position - agent.transform.position;
        float distanceRatio = toCenter.magnitude / radius;
        return distanceRatio < 0.9f ? Vector3.zero : toCenter * distanceRatio * distanceRatio;
    }
}
