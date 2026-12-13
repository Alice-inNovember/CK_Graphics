// 12강 | 이동 담당. 루트에 SphereCollider와 Rigidbody, Boid 레이어를 둔다.
// 자식 Visual의 중복 Collider는 이웃 수를 부풀린다. Kinematic 상태로 위치를 직접 갱신한다.
// LookRotation은 속도 방향을 회전으로 바꾸고 Slerp는 현재 회전에서 그쪽으로 천천히 돌린다.
// 실제 이동은 속도×경과 시간이라서 회전이 느릴 때는 보는 방향과 움직이는 방향이 다를 수 있다.
using UnityEngine;

[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
public class Boid : MonoBehaviour
{
    public FlockMgr AgentFlock { get; private set; }
    public Collider AgentCollider { get; private set; }
    public Vector3 Velocity { get; private set; }

    [HideInInspector] public Vector3 smoothVelocity;
    [Min(0f)] public float turnSpeed = 8f;

    void Awake()
    {
        AgentCollider = GetComponent<SphereCollider>();
        Rigidbody body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    public void Initialize(FlockMgr flock) => AgentFlock = flock;

    public void Move(Vector3 velocity)
    {
        Velocity = velocity;
        if (velocity.sqrMagnitude < 1e-6f)
            return;

        float turn = AgentFlock != null ? AgentFlock.turnSpeed : turnSpeed;
        Quaternion look = Quaternion.LookRotation(velocity);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, turn * Time.deltaTime);
        transform.position += velocity * Time.deltaTime;
    }
}
