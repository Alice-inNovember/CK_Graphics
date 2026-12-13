using System.Collections.Generic;
using UnityEngine;

// 12강 응용. 전용 Obstacle 레이어에 Collider가 있는 기둥을 둔다. Boid 레이어는 마스크에서 뺀다.
// 씬의 Controller에 이 컴포넌트를 붙이고 Behaviors에 등록한다. 같은 인덱스의 Weight는 4부터 비교.
// 분리는 주변 새와의 거리, 장애물 회피는 진행 방향의 예상 충돌을 사용한다.
public sealed class BoidAvoidObstacles : BoidBehavior
{
    public LayerMask obstacles;
    [Min(0.01f)] public float radius = 0.4f;
    [Min(0.01f)] public float lookAhead = 4f;

    public override Vector3 CalculateMove(Boid agent, List<Transform> context, FlockMgr flock)
    {
        Transform bird = agent.transform;
        // Ray보다 폭이 있는 SphereCast로 몸통 근처의 장애물까지 미리 검사한다.
        // 시작 구가 장애물 안에 있으면 놓칠 수 있으므로 생성 영역 바깥에 기둥을 배치한다.
        if (!Physics.SphereCast(bird.position, radius, bird.forward, out RaycastHit hit,
                lookAhead, obstacles, QueryTriggerInteraction.Ignore))
            return Vector3.zero;

        // 평면으로 투영하면 벽을 따라 움직인다. 정면충돌에서는 접선이 사라져 옆 방향을 쓴다.
        Vector3 tangent = Vector3.ProjectOnPlane(bird.forward, hit.normal);
        if (tangent.sqrMagnitude < 0.0001f) tangent = bird.right;
        float urgency = 1f - hit.distance / lookAhead;
        return (tangent.normalized + hit.normal * urgency).normalized;
    }
}
