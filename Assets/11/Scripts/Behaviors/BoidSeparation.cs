// 분리 | 자기 위치 - 이웃 위치를 회피 반경 안에서만 평균 낸다. 순서를 바꾸면 끌려간다.
// 나=(0,0,0), 가까운 이웃=(1,0,0)이면 결과=(-1,0,0). 근접 이웃이 없으면 0.
// 제곱 거리끼리 비교하면 루트를 생략할 수 있다. Weight를 0으로 내리면 개체가 뭉치기 쉽다.
using System.Collections.Generic;
using UnityEngine;

public class BoidSeparation : BoidBehavior
{
    public override Vector3 CalculateMove(Boid agent, List<Transform> context, FlockMgr flock)
    {
        Vector3 move = Vector3.zero;
        int count = 0;
        foreach (Transform neighbor in context)
        {
            Vector3 offset = agent.transform.position - neighbor.position;
            if (offset.sqrMagnitude >= flock.SquareAvoidanceRadius)
                continue;
            move += offset;
            count++;
        }
        return count > 0 ? move / count : Vector3.zero;
    }
}
