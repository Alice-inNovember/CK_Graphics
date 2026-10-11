using UnityEngine;
using System.Collections.Generic;

public class SimplePlain : MonoBehaviour
{
	[SerializeField] private int widthSegments = 8;
	[SerializeField] private int heightSegments = 8;
	[SerializeField] private float width = 10.0f;
	[SerializeField] private float height = 10.0f;
	[SerializeField, Range(0.0f, 1.0f)] private float frequency = 1.0f;
	[SerializeField] private float heightScale = 1.0f;

	private Mesh generatedMesh;

	public static float[,] GenerateNoiseMap(int mapWidth, int mapHeight, float frequency)
	{
		float[,] noiseMap = new float[mapWidth, mapHeight];
		for (int y = 0; y < mapHeight; y++)
		{
			for (int x = 0; x < mapWidth; x++)
			{
				float sampleX = x * frequency;
				float sampleY = y * frequency;

				float perlinValue = Mathf.PerlinNoise(sampleX, sampleY);
				noiseMap[x, y] = perlinValue;
			}
		}
		return noiseMap;
	}

	private void Start()
	{
		GenerateMesh();
	}

	private void OnValidate()
	{
		UpdateVertexHeights();
	}

	private void UpdateVertexHeights()
	{
		if (!TryGetComponent(out MeshFilter meshFilter))
		{
			return;
		}

		var mesh = generatedMesh != null ? generatedMesh : meshFilter.sharedMesh;
		var expectedVertexCount = (widthSegments + 1) * (heightSegments + 1);
		if (mesh == null || mesh.vertexCount != expectedVertexCount)
		{
			GenerateMesh();
			return;
		}

		generatedMesh = mesh;
		var vertices = mesh.vertices;
		var noise = GenerateNoiseMap(widthSegments + 1, heightSegments + 1, frequency);

		for (int y = 0; y <= heightSegments; y++)
		{
			for (int x = 0; x <= widthSegments; x++)
			{
				var index = y * (widthSegments + 1) + x;
				vertices[index].y = noise[x, y] * heightScale;
			}
		}

		mesh.vertices = vertices;
		mesh.RecalculateBounds();
		mesh.RecalculateNormals();
	}

	private void GenerateMesh()
	{
		if (!TryGetComponent(out MeshFilter meshFilter))
		{
			return;
		}

		if (generatedMesh != null)
		{
			if (Application.isPlaying)
			{
				Destroy(generatedMesh);
			}
			else
			{
				DestroyImmediate(generatedMesh);
			}
		}

		var mesh = new Mesh();
		mesh.name = "Simple Plain";
		generatedMesh = mesh;
		var vertices = new List<Vector3>();
		var uv = new List<Vector2>();
		var normals = new List<Vector3>();
		var triangles = new List<int>();
		
		var winv = 1f / (widthSegments);
		var hinv = 1f / (heightSegments);
		var noise = GenerateNoiseMap(widthSegments + 1, heightSegments + 1, frequency);
		for (int y = 0; y <= heightSegments; y++)
		{
			// 세로 위치 비율: 0.0 ~ 1.0
			var ry = y * hinv;
			for (int x = 0; x <= widthSegments; x++)
			{
				// 가로 위치 비율: 0.0 ~ 1.0
				var rx = x * winv;
				// XZ 평면 위에 정점 배치

				vertices.Add(new Vector3((rx - 0.5f) * width, noise[x, y] * heightScale, (0.5f - ry) * height));
				uv.Add(new Vector2(rx, -ry));
				// Plane의 위쪽인 +Y 방향
				normals.Add(new Vector3(0f, 1f, 0f));
				Debug.Log("position x : " + ((rx - 0.5f) * width) + " position z : " + ((0.5f - ry) * height) + " u : " + rx + " v : " + (1.0f - ry));
			}
		}

		int rowVertexCount = widthSegments + 1;
		for (int y = 0; y < heightSegments; y++)
		{
			for (int x = 0; x < widthSegments; x++)
			{
				int index = y * rowVertexCount + x;
				var a = index;
				var b = index + 1;
				var c = index + 1 + rowVertexCount;
				var d = index + rowVertexCount;
				// 첫 번째 삼각형
				triangles.Add(a);
				triangles.Add(b);
				triangles.Add(c);
				// 두 번째 삼각형
				triangles.Add(c);
				triangles.Add(d);
				triangles.Add(a);
			}
		}

		mesh.vertices = vertices.ToArray();
		mesh.uv = uv.ToArray();
		mesh.normals = normals.ToArray();
		mesh.triangles = triangles.ToArray();

		mesh.RecalculateBounds();
		mesh.RecalculateNormals();
		meshFilter.sharedMesh = mesh;
	}
}
