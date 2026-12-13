// 행동 합성 | behaviors[i]와 weights[i]를 같은 순서로 연결한다. 길이가 다르면 결과는 0이다.
// 각 결과에 가중치를 곱한 뒤 그 크기를 가중치 이하로 제한해 먼 목표 하나가 합계를 지배하지 않게 한다.
// 한 번에 하나의 Weight만 0으로 바꾸면 분리·정렬·결합이 각각 어떤 역할을 하는지 관찰할 수 있다.
using System.Collections.Generic;
using UnityEngine;

public class BoidBehaviorController : BoidBehavior
{
    public BoidBehavior[] behaviors = System.Array.Empty<BoidBehavior>();
    public float[] weights = System.Array.Empty<float>();

    public override Vector3 CalculateMove(Boid agent, List<Transform> context, FlockMgr flock)
    {
        if (weights.Length != behaviors.Length)
            return Vector3.zero;

        Vector3 move = Vector3.zero;
        for (int i = 0; i < behaviors.Length; i++)
        {
            float weight = weights[i];
            if (behaviors[i] == null || weight <= 0f)
                continue;

            Vector3 partial = behaviors[i].CalculateMove(agent, context, flock) * weight;
            move += Vector3.ClampMagnitude(partial, weight);
        }
        return move;
    }

    void OnValidate()
    {
        if (weights.Length != behaviors.Length)
            Debug.LogWarning("Behaviors and Weights must have the same length.", this);
    }
}
