using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace _13
{
	public class GPUBatch : MonoBehaviour
	{
		[SerializeField] private GameObject knightPrefab;
		[SerializeField] private int count = 100;
		[SerializeField] private float spacing = 2.0f;
		[SerializeField] private AnimatorCullingMode cullingMode = AnimatorCullingMode.AlwaysAnimate;
		private readonly List<GameObject> _knights = new List<GameObject>();
		private static readonly string[] States = { "Knight_Idle", "Knight_Walk", "Knight_Attack" };

		private void Start()
		{
			Spawn();
		}

		private void Spawn()
		{
			foreach (GameObject k in _knights) Destroy(k);
			_knights.Clear();
			if (knightPrefab == null) return;

			int columns = Columns(count);
			for (int i = 0; i < count; i++)
			{
				Vector3 pos = GridPosition(i, count, columns, spacing);
				GameObject k = Instantiate(knightPrefab, pos, Quaternion.identity, transform);

				var animator = k.GetComponent<Animator>();
				animator.cullingMode = cullingMode;
				animator.Play(States[Random.Range(0, States.Length)], 0, Random.value);

				var smr = k.GetComponentInChildren<SkinnedMeshRenderer>();
				var mpb = new MaterialPropertyBlock();
				mpb.SetColor("_BaseColor", TeamColor(i, columns));
				smr.SetPropertyBlock(mpb);
				_knights.Add(k);
			}
		}

		private static Vector3 GridPosition(int i, int count, int columns, float spacing)
		{
			int rows = Mathf.CeilToInt(count / (float)columns);
			int x = i % columns;
			int z = i / columns;
			return new Vector3((x - (columns - 1) * 0.5f) * spacing, 0f, -(z - (rows - 1) * 0.5f) * spacing);
		}

		static readonly Color[] TeamColors =
		{
			new Color(0.96f, 0.37f, 0.38f), // 코랄
			new Color(0.30f, 0.55f, 0.85f), // 파랑
			new Color(0.95f, 0.80f, 0.30f), // 금색
			new Color(0.40f, 0.70f, 0.45f), // 초록
		};

		private static Color TeamColor(int i, int columns)
		{
			int band = (i % columns) * TeamColors.Length / Mathf.Max(columns, 1);
			Color c = TeamColors[band];
			float v = Random.Range(0.85f, 1.1f); // 같은 부대 안에서도 약간씩 다르게
			return new Color(c.r * v, c.g * v, c.b * v, 1f);
		}

		private static int Columns(int count) => Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(count)));
	}
}