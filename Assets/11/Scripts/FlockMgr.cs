// 12강 실습 2 | Lab04Flock 씬. Start에서 같은 seed와 개수로 재현 가능한 초기 무리를 만든다.
// Update 순서 = 물리 위치 동기화 → 이웃 탐색 → 행동 합산 → 속력 제한 → 전원 이동.
// 두 번의 루프로 나눠 뒤쪽 새도 같은 시점의 이웃을 본다. driveFactor를 곱한 뒤 속력을 제한한다.
// OverlapSphereNonAlloc은 hits 배열을 재사용한다. 64개가 차면 일부 후보가 누락될 수 있다.
// 자기 Collider와 Trigger를 빼고 반경 및 시야각의 절반을 검사한다. FOV 270°면 좌우 각 135°.
// 모든 쌍을 직접 검사하면 O(N²). 이웃이 너무 적으면 먼저 레이어, 반경, FOV 순으로 확인한다.
using System.Collections.Generic;
using UnityEngine;

public class FlockMgr : MonoBehaviour
{
    public Boid boidPrefab;
    [Range(10, 1000)] public int startingCount = 200;
    [Min(0f)] public float spawnRadius = 12f;
    public int spawnSeed = 1204;

    public BoidBehavior behaviorController;
    [Min(0f)] public float driveFactor = 10f;
    [Min(0f)] public float minSpeed = 3f;
    [Min(0f)] public float maxSpeed = 6f;
    [Min(0f)] public float turnSpeed = 8f;

    [Min(0f)] public float neighborRadius = 2.5f;
    [Range(0f, 1f)] public float avoidanceRadiusMultiplier = 0.5f;
    [Range(0f, 360f)] public float fieldOfView = 270f;
    public LayerMask boidLayer;

    readonly List<Boid> boids = new();
    readonly Collider[] hits = new Collider[64];
    readonly List<Transform> neighbors = new(64);
    Vector3[] moves;

    public IReadOnlyList<Boid> Boids => boids;
    public float SquareAvoidanceRadius { get; private set; }

    void Start()
    {
        if (boidPrefab == null)
        {
            enabled = false;
            return;
        }

        if (boidLayer.value == 0)
            boidLayer = 1 << boidPrefab.gameObject.layer;

        Random.State previousState = Random.state;
        Random.InitState(spawnSeed);
        for (int i = 0; i < startingCount; i++)
        {
            Boid boid = Instantiate(boidPrefab, transform.position + Random.insideUnitSphere * spawnRadius,
                Random.rotationUniform, transform);
            boid.name = $"Agent {i + 1}";
            boid.Initialize(this);
            boids.Add(boid);
        }
        Random.state = previousState;
        moves = new Vector3[boids.Count];
    }

    void Update()
    {
        float avoidanceRadius = neighborRadius * avoidanceRadiusMultiplier;
        SquareAvoidanceRadius = avoidanceRadius * avoidanceRadius;
        float minimum = Mathf.Min(minSpeed, maxSpeed);
        Physics.SyncTransforms();

        for (int i = 0; i < boids.Count; i++)
        {
            Boid boid = boids[i];
            FindNeighbors(boid);
            Vector3 move = behaviorController == null
                ? Vector3.zero
                : behaviorController.CalculateMove(boid, neighbors, this) * driveFactor;
            float speed = move.magnitude;
            Vector3 direction = speed > 0.001f ? move / speed : boid.transform.forward;
            moves[i] = direction * Mathf.Clamp(speed, minimum, maxSpeed);
        }

        for (int i = 0; i < boids.Count; i++)
            boids[i].Move(moves[i]);
    }

    void FindNeighbors(Boid boid)
    {
        neighbors.Clear();
        Vector3 position = boid.transform.position;
        Vector3 forward = boid.transform.forward;
        float halfFov = fieldOfView * 0.5f;
        float squareRadius = neighborRadius * neighborRadius;
        int count = Physics.OverlapSphereNonAlloc(position, neighborRadius, hits, boidLayer,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Collider hit = hits[i];
            if (hit == boid.AgentCollider)
                continue;
            Vector3 offset = hit.transform.position - position;
            if (offset.sqrMagnitude <= squareRadius && Vector3.Angle(forward, offset) <= halfFov)
                neighbors.Add(hit.transform);
        }
    }
}
