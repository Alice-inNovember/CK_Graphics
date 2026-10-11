using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SimpleCube : MonoBehaviour
{
	[SerializeField] private float xSize = 1f;
	[SerializeField] private float ySize = 1f;
	[SerializeField] private float zSize = 1f;

	private Mesh mesh;

	private void Start()
	{
		Generate();
	}

	private void OnValidate()
	{
		Generate();
	}

	public float XSize
	{
		get => xSize;
		set
		{
			if (!Mathf.Approximately(xSize, value))
			{
				xSize = value;
				Generate();
			}
		}
	}

	public float YSize
	{
		get => ySize;
		set
		{
			if (!Mathf.Approximately(ySize, value))
			{
				ySize = value;
				Generate();
			}
		}
	}

	public float ZSize
	{
		get => zSize;
		set
		{
			if (!Mathf.Approximately(zSize, value))
			{
				zSize = value;
				Generate();
			}
		}
	}

	private void Generate()
	{
		mesh = new Mesh();

		var xHalf = xSize / 2f;
		var zHalf = zSize / 2f;

		// 8개의 정점 (Position)
		Vector3[] vertices = new Vector3[]
		{
			new Vector3(-xHalf, 0f, -zHalf),    // 0: 좌-하-후
			new Vector3(+xHalf, 0f, -zHalf),    // 1: 우-하-후
			new Vector3(+xHalf, 0f, +zHalf),    // 2: 우-하-전
			new Vector3(-xHalf, 0f, +zHalf),    // 3: 좌-하-전
			new Vector3(-xHalf, ySize, -zHalf), // 4: 좌-상-후
			new Vector3(+xHalf, ySize, -zHalf), // 5: 우-상-후
			new Vector3(+xHalf, ySize, +zHalf), // 6: 우-상-전
			new Vector3(-xHalf, ySize, +zHalf)  // 7: 좌-상-전
		};

		// 8개 정점에 대한 기본 UV (0~1 매핑)
		Vector2[] uv = new Vector2[]
		{
			new Vector2(0f, 0f),
			new Vector2(1f, 0f),
			new Vector2(1f, 1f),
			new Vector2(0f, 1f),
			new Vector2(0f, 1f),
			new Vector2(1f, 1f),
			new Vector2(1f, 0f),
			new Vector2(0f, 0f)
		};

		// 6개 면 (각 면당 삼각형 2개 = 총 12개 삼각형 / 36개 인덱스)
		int[] triangles = new int[]
		{
			// 앞면 (+Z)
			3, 2, 6,
			3, 6, 7,

			// 뒷면 (-Z)
			1, 0, 4,
			1, 4, 5,

			// 윗면 (+Y)
			7, 6, 5,
			7, 5, 4,

			// 바닥면 (-Y)
			0, 1, 2,
			0, 2, 3,

			// 우측면 (+X)
			2, 1, 5,
			2, 5, 6,

			// 좌측면 (-X)
			0, 3, 7,
			0, 7, 4
		};

		mesh.vertices = vertices;
		mesh.uv = uv;
		mesh.triangles = triangles;

		// 8개 정점을 공유하므로 수동 Normal 대신 자동으로 Smooth Normal을 계산
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();

		GetComponent<MeshFilter>().mesh = mesh;
	}
}
