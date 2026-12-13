// 12강 실습 1 | Lab01FreeFlight 씬. 배회는 이웃 없이도 움직이는 기준 동작이다.
// 새마다 direction과 nextChange를 보관해 서로 다른 시각에 방향을 바꾼다.
// 중심과의 거리 제곱이 areaRadius²보다 커지면 무작위 방향 대신 중심을 향한다.
using System.Collections.Generic;
using UnityEngine;

public class Lab01FreeFlight : MonoBehaviour
{
    public List<Boid> boids = new();
    [Min(0f)] public float speed = 5f;
    public Vector2 wanderInterval = new(1.5f, 3.5f);
    [Min(0f)] public float areaRadius = 15f;

    readonly Dictionary<Boid, FlightState> states = new();
    readonly List<Boid> removed = new();

    struct FlightState
    {
        public Vector3 direction;
        public float nextChange;
    }

    void Update()
    {
        removed.Clear();
        foreach (Boid boid in states.Keys)
            if (boid == null || !boids.Contains(boid))
                removed.Add(boid);
        foreach (Boid boid in removed)
            states.Remove(boid);


        foreach (Boid boid in boids)
        {
            if (boid == null)
                continue;

            if (!states.TryGetValue(boid, out FlightState state))
            {
                state.direction = boid.transform.forward;
                state.nextChange = NextChange();
            }

            if (Time.time >= state.nextChange)
            {
                Vector3 direction = Random.onUnitSphere;
                direction.y *= 0.4f;
                state.direction = direction.normalized;
                state.nextChange = NextChange();
            }

            Vector3 toCenter = transform.position - boid.transform.position;
            if (toCenter.sqrMagnitude > areaRadius * areaRadius)
                state.direction = toCenter.normalized;

            states[boid] = state;
            boid.Move(state.direction * speed);
        }
    }

    float NextChange() => Time.time + Random.Range(wanderInterval.x, wanderInterval.y);
}
