// 12강 실습 3 | 행동 하나가 원하는 월드 공간 이동 벡터 하나를 반환하는 공통 규약.
// agent는 나, context는 이번 계산에만 유효한 이웃 목록, flock은 반경 등 공통 설정이다.
// 새 규칙은 이 클래스를 상속한다. Transform 변경은 모든 계산을 마친 뒤 Boid.Move에서 한다.
using System.Collections.Generic;
using UnityEngine;

public abstract class BoidBehavior : MonoBehaviour
{
    public abstract Vector3 CalculateMove(Boid agent, List<Transform> context, FlockMgr flock);
}
