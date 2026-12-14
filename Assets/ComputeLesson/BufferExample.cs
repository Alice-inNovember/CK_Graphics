using UnityEngine;

namespace ComputeLesson
{
	public class BufferExample : MonoBehaviour
	{
		// Inspector에서.compute 파일 연결
		public ComputeShader computeShader;
		// Kernel 인덱스
		int kernelA;
		int kernelB;
		// GPU 버퍼
		GraphicsBuffer intBuffer;
		// 문자열 대신 ID로 접근하기 위해서 처리
		static readonly int IntBufferID = Shader.PropertyToID("intBuffer");
		static readonly int IntValueID = Shader.PropertyToID("intValue");
		
		void Start()
		{
			if (computeShader == null)
			{
				Debug.LogError("BufferExample.compute를 Inspector에 연결하세요.", this);
				return;
			}

			if (!SystemInfo.supportsComputeShaders)
			{
				Debug.LogError("Compute Shader를 지원하지 않는 환경입니다.", this);
				return;
			}

			kernelA = computeShader.FindKernel("KernelFunction_A"); // 0
			kernelB = computeShader.FindKernel("KernelFunction_B"); // 1
			intBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 4, sizeof(int));
			// 어떤 Kernel의, 어떤 셰이더 변수에, 어떤 버퍼를 연결할지
			computeShader.SetBuffer(kernelA, IntBufferID, intBuffer);
			
			computeShader.SetInt(IntValueID, 1); // int intValue;
			
			// 그룹 1개 × 그룹당 Thread 4개 = Thread 4개
			computeShader.Dispatch(kernelA, 1, 1, 1);
			int[] result = new int[4];
			intBuffer.GetData(result); // GPU → CPU 복사 (동기)
			Debug.Log("RESULT : KernelFunction_A " + string.Join(", ", result)); // 0, 1, 2, 3
			
			// Kernel B : 같은 버퍼를 B에도 연결
			computeShader.SetBuffer(kernelB, IntBufferID, intBuffer);
			computeShader.Dispatch(kernelB, 1, 1, 1);
			intBuffer.GetData(result);
			Debug.Log("RESULT : KernelFunction_B " + string.Join(", ", result)); // 1, 2, 3, 4
		}
		
		void OnDestroy()
		{
			intBuffer?.Release(); // GPU 메모리 해제
			intBuffer = null;
		}
	}
}
