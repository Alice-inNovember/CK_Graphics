using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
[DisallowMultipleComponent]
[AddComponentMenu("Rendering/Manual Phong Light")]
public sealed class ManualPhongLight : MonoBehaviour
{
	public enum LightType
	{
		Directional,
		Point,
		Spot,
		
	}

	// 셰이더의 MAX_MANUAL_LIGHTS와 동일한 크기. 씬 전체에서 최대 16개를 합산한다.
	private const int MaxLights = 16;
	private static readonly List<ManualPhongLight> ActiveLights = new();
	private static readonly Vector4[] Positions = new Vector4[MaxLights];
	private static readonly Vector4[] Directions = new Vector4[MaxLights];
	private static readonly Vector4[] Colors = new Vector4[MaxLights];
	private static readonly Vector4[] Parameters = new Vector4[MaxLights];
	
	private static readonly int CountId = Shader.PropertyToID("_ManualLightCount");
	private static readonly int PositionsId = Shader.PropertyToID("_ManualLightPositions");
	private static readonly int DirectionsId = Shader.PropertyToID("_ManualLightDirections");
	private static readonly int ColorsId = Shader.PropertyToID("_ManualLightColors");
	private static readonly int ParametersId = Shader.PropertyToID("_ManualLightParameters");

	public LightType type;
	[ColorUsage(false, true)] public Color color = Color.white;
	[Min(0f)] public float intensity = 1f;

	[Tooltip("Point / Spot의 도달 범위. 월드 단위이며 이 거리에서 빛이 0이 됩니다.")] [Min(0.01f)]
	public float range = 5f;
	public float a0 = 5f;
	public float a1 = 5f;
	public float a2 = 5f;

	[Range(0f, 178f)] public float innerAngle = 25f;
	[Range(1f, 179f)] public float outerAngle = 45f;

	private void OnEnable()
	{
		if (ActiveLights.Count == 0)
			RenderPipelineManager.beginCameraRendering += UploadLights;
		if (!ActiveLights.Contains(this))
			ActiveLights.Add(this);
	}

	private void OnDisable()
	{
		ActiveLights.Remove(this);
		if (ActiveLights.Count == 0)
		{
			RenderPipelineManager.beginCameraRendering -= UploadLights;
			Shader.SetGlobalInt(CountId, 0);
		}
	}

	private void OnDrawGizmos()
	{
		var previousColor = Gizmos.color;
		var previousMatrix = Gizmos.matrix;
		Gizmos.color = isActiveAndEnabled ? color : Color.gray;
		// 스케일은 조명 범위에 영향을 주지 않으므로 기즈모에도 적용하지 않는다.
		Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
		Gizmos.DrawWireSphere(Vector3.zero, 0.12f);
		if (type == LightType.Point)
		{
			Gizmos.DrawWireSphere(Vector3.zero, Mathf.Max(0.01f, range));
		}
		else
		{
			var length = type == LightType.Directional ? 1.5f : Mathf.Max(0.01f, range);
			Gizmos.DrawLine(Vector3.zero, Vector3.forward * length);
			Gizmos.DrawLine(Vector3.forward * length, new Vector3(0.15f, 0f, length - 0.25f));
			Gizmos.DrawLine(Vector3.forward * length, new Vector3(-0.15f, 0f, length - 0.25f));
			if (type == LightType.Spot)
			{
				DrawCone(innerAngle, length);
				DrawCone(outerAngle, length);
			}
		}
		Gizmos.matrix = previousMatrix;
		Gizmos.color = previousColor;
	}

	private void OnValidate()
	{
		range = Mathf.Max(0.01f, range);
		intensity = Mathf.Max(0f, intensity);
		outerAngle = Mathf.Clamp(outerAngle, 1f, 179f);
		innerAngle = Mathf.Clamp(innerAngle, 0f, outerAngle - 0.01f);
	}

	private static void UploadLights(ScriptableRenderContext context, Camera camera)
	{
		var count = 0;
		foreach (var light in ActiveLights)
		{
			if (light == null || !light.isActiveAndEnabled)
				continue;
			if (count == MaxLights)
				break;

			// xyz: 월드 위치 / 빛의 진행 방향. w: 광원 유형 / 도달 거리.
			Positions[count] = new Vector4(light.transform.position.x, light.transform.position.y,
				light.transform.position.z, (float)light.type);
			// Directional / Spot은 Transform의 로컬 +Z가 월드에서 향하는 방향으로 비춘다.
			var forward = light.transform.forward;
			Directions[count] = new Vector4(forward.x, forward.y, forward.z, Mathf.Max(0.01f, light.range));
			var radiance = QualitySettings.activeColorSpace == ColorSpace.Linear ? light.color.linear : light.color;
			Colors[count] = radiance * Mathf.Max(0f, light.intensity);
			var outer = Mathf.Clamp(light.outerAngle, 1f, 179f);
			var inner = Mathf.Clamp(light.innerAngle, 0f, outer - 0.01f);
			Parameters[count] = new Vector4(Mathf.Cos(inner * Mathf.Deg2Rad * 0.5f),
				Mathf.Cos(outer * Mathf.Deg2Rad * 0.5f), 0f, 0f);
			count++;
		}

		Shader.SetGlobalVectorArray(PositionsId, Positions);
		Shader.SetGlobalVectorArray(DirectionsId, Directions);
		Shader.SetGlobalVectorArray(ColorsId, Colors);
		Shader.SetGlobalVectorArray(ParametersId, Parameters);
		Shader.SetGlobalInt(CountId, count);
	}

	private static void DrawCone(float angle, float range)
	{
		// range는 광원에서 표면까지의 거리이므로 구면 범위와 원뿔의 교선을 그린다.
		var halfAngle = Mathf.Clamp(angle, 0f, 179f) * Mathf.Deg2Rad * 0.5f;
		var radius = Mathf.Sin(halfAngle) * range;
		var depth = Mathf.Cos(halfAngle) * range;
		var previous = new Vector3(radius, 0f, depth);
		for (var i = 1; i <= 48; i++)
		{
			var theta = i * Mathf.PI * 2f / 48f;
			var current = new Vector3(Mathf.Cos(theta) * radius, Mathf.Sin(theta) * radius, depth);
			Gizmos.DrawLine(previous, current);
			if (i % 12 == 0)
				Gizmos.DrawLine(Vector3.zero, current);
			previous = current;
		}
	}
}