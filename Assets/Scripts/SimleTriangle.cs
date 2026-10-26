using UnityEngine;

public class SimleTriangle : MonoBehaviour
{
	private void Start()
	{
		var mesh = new Mesh();

		var vertices = new[]
		{
			new Vector3(3f, 3f, 0f),
			new Vector3(-3f, 3f, 0f),
			new Vector3(3f, -3f, 0f)
		};

		var uv = new[]
		{
			new Vector2(1f, 1f),
			new Vector2(0f, 1f),
			new Vector2(0f, 0f)
		};

		var normals = new[]
		{
			new Vector3(-1f, 1f, -1f),
			new Vector3(0f, 2f, -1f),
			new Vector3(3f, 0f, -1f)
		};

		var triangles = new[]
		{
			0, 2, 1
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