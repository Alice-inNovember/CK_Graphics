using UnityEngine;

public class SimpleQuad : MonoBehaviour
{
	private void Start()
	{
		var mesh = new Mesh();

		float size = 10.0f;
		var hsize = size * 0.5f;
		var vertices = new Vector3[] {
			new Vector3( hsize, hsize, 0f), // 0번 정점, quad 오른쪽 위의 위치
			new Vector3(-hsize, hsize, 0f), // 1번 정점, quad 왼쪽 위의 위치
			new Vector3(-hsize, -hsize, 0f), // 2번 정점, quad 왼쪽 아래의 위치
			new Vector3( hsize, -hsize, 0f) // 3번 정점, quad 오른쪽 아래의 위치
		};

		var uv = new Vector2[] {
		new Vector2(1f, 1f), // 0번 정점의 uv 좌표
		new Vector2(0f, 1f), // 1번 정점의 uv 좌표
		new Vector2(0f, 0f), // 2번 정점의 uv 좌표
		new Vector2(1f, 0f) // 3번 정점의 uv 좌표
		};

		var normals = new Vector3[] {
		new Vector3(0f, 0f, -1f), // 0번 정점의 법선
		new Vector3(0f, 0f, -1f), // 1번 정점의 법선
		new Vector3(0f, 0f, -1f), // 2번 정점의 법선
		new Vector3(0f, 0f, -1f) // 3번 정점의 법선
		};

		var triangles = new int[] {
		0, 3, 1, // 첫번째 삼각형
		1, 3, 2 // 두번째 삼각형
		};

		mesh.vertices = vertices;
		mesh.uv = uv;
		mesh.normals = normals;
		mesh.triangles = triangles;

		// mesh bounding box 다시 계산
		mesh.RecalculateBounds();
		// mesh filter에 설정
		GetComponent<MeshFilter>().mesh = mesh;
		Debug.Log("Done");
	}
}
