using UnityEngine;
using UnityEngine.Experimental.Rendering; // GraphicsFormat

public class TextureExample : MonoBehaviour
{
	public Renderer quadA; // Kernel A 결과 표시
	public Renderer quadB; // Kernel B 결과 표시
	public Renderer quadC; // Kernel C 결과 표시
	public ComputeShader computeShader;
	const int Size = 512;
	RenderTexture renderTextureA, renderTextureB;
	RenderTexture renderTextureC;
	int kernelA, kernelB;
	Vector3Int threadSizeA, threadSizeB;
	static readonly int TextureBufferID = Shader.PropertyToID("textureBuffer");
	static readonly int BaseMapID = Shader.PropertyToID("_BaseMap");

	RenderTexture CreateRT()
	{
		// 깊이 버퍼 없음(0), 8bit RGBA 선형 포맷
		var rt = new RenderTexture(Size, Size, 0, GraphicsFormat.R8G8B8A8_UNorm);
		rt.enableRandomWrite = true; // Compute Shader 쓰기 허용 (필수)
		rt.Create(); // GPU 메모리 할당
		return rt;
	}

	void Start()
	{
		renderTextureA = CreateRT();
		renderTextureB = CreateRT();
		kernelA = computeShader.FindKernel("KernelFunction_A");
		kernelB = computeShader.FindKernel("KernelFunction_B");
		threadSizeA = GetThreadSize(kernelA); // (8, 8, 1)
		threadSizeB = GetThreadSize(kernelB); // (8, 8, 1)
		computeShader.SetTexture(kernelA, TextureBufferID, renderTextureA);
		computeShader.SetTexture(kernelB, TextureBufferID, renderTextureB);

		// URP Lit / Unlit의 메인 텍스처 프로퍼티 : _BaseMap
		quadA.material.SetTexture(BaseMapID, renderTextureA);
		quadB.material.SetTexture(BaseMapID, renderTextureB);

		// 해상도가 그룹 크기의 배수가 아니어도 모두 덮도록 올림
		Run(kernelA, threadSizeA, renderTextureA);
		Run(kernelB, threadSizeB, renderTextureB);

		if (quadC != null)
		{
			renderTextureC = CreateRT();
			renderTextureC.filterMode = FilterMode.Point;
			int kernelC = computeShader.FindKernel("KernelFunction_C");
			computeShader.SetTexture(kernelC, TextureBufferID, renderTextureC);
			quadC.material.SetTexture(BaseMapID, renderTextureC);
			Run(kernelC, GetThreadSize(kernelC), renderTextureC);
		}
	}

	Vector3Int GetThreadSize(int kernel)
	{
		computeShader.GetKernelThreadGroupSizes(
			kernel, out uint x, out uint y, out uint z);
		return new Vector3Int((int)x, (int)y, (int)z);
	}

	void Run(int kernel, Vector3Int t, RenderTexture rt)
	{
		int gx = Mathf.CeilToInt(rt.width / (float)t.x);
		int gy = Mathf.CeilToInt(rt.height / (float)t.y);
		computeShader.Dispatch(kernel, gx, gy, 1); // z 그룹 수 = 1
	}

	void OnDestroy()
	{
		if (renderTextureA != null) renderTextureA.Release();
		if (renderTextureB != null) renderTextureB.Release();
		if (renderTextureC != null)
		{
			renderTextureC.Release();
			Destroy(renderTextureC);
		}
	}
}
