// 정렬 | 이웃이 바라보는 단위 방향의 평균. 이웃이 없으면 내 진행 방향을 유지한다.
// 서로 반대인 방향은 상쇄된다. 가중치를 높이면 같은 방향으로 날려는 경향이 강해진다.
using System.Collections.Generic;
using UnityEngine;

public class BoidAlignment : BoidBehavior
{
    public override Vector3 CalculateMove(Boid agent, List<Transform> context, FlockMgr flock)
    {
        if (context.Count == 0)
            return agent.transform.forward;

        Vector3 direction = Vector3.zero;
        foreach (Transform neighbor in context)
            direction += neighbor.forward;
        return direction / context.Count;
    }
}
