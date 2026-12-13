using UnityEngine;

// 14강. 빈 오브젝트에서 컴포넌트 메뉴 → Compare Texture Memory. 원본 파일 크기와 GPU 포맷은 다르다.
// PC의 BC1은 4×4당 8바이트, BC7은 16바이트. 모바일 ASTC는 블록 크기와 무관하게 16바이트.
// ETC2 RGB는 4bpp, RGBA8은 8bpp. 실제 선택 포맷은 플랫폼별 Texture Import Settings에서 확인한다.
public sealed class TextureBudget : MonoBehaviour
{
    [Range(1, 16384)] public int width = 2048;
    [Range(1, 16384)] public int height = 2048;
    public bool mipmaps = true;

    [ContextMenu("Compare Texture Memory")]
    public void Compare()
    {
        Report("RGBA32", 1, 4);
        Report("BC1 / ETC2 RGB", 4, 8);
        Report("BC7 / ETC2 RGBA8 / ASTC 4x4", 4, 16);
        Report("ASTC 6x6", 6, 16);
        Report("ASTC 8x8", 8, 16);
    }

    void Report(string format, int block, int bytesPerBlock)
    {
        // 근사식은 가로×세로×bpp÷8. 압축 텍스처는 가장자리의 불완전한 블록도 한 개로 센다.
        int w = width;
        int h = height;
        long bytes = 0;
        while (true)
        {
            int columns = (w + block - 1) / block;
            int rows = (h + block - 1) / block;
            bytes += (long)columns * rows * bytesPerBlock;
            if (!mipmaps || (w == 1 && h == 1)) break;
            // 정사각형은 매 단계가 약 1/4이므로 전체는 약 4/3. 긴 직사각형은 직접 합산한다.
            w = Mathf.Max(1, w / 2);
            h = Mathf.Max(1, h / 2);
        }
        // Read/Write는 CPU 사본을 유지할 수 있다. 여기서는 GPU 텍셀 데이터만 계산한다.
        Debug.Log($"{width}×{height}, {format}, mip={mipmaps} → {bytes:N0} B ({bytes / 1048576.0:F3} MiB)", this);
    }
}
