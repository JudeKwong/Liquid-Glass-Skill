using System;
using LiquidGlass;
using Xunit;

namespace LiquidGlass.Tests;

/// <summary>一次完整合成后的形状与折射特征（不依赖基准哈希，失败时更容易定位问题）。</summary>
public class CompositorTests
{
    private const int Width = 200;
    private const int Height = 72;

    private static GlassBackdrop Backdrop() => GlassSelfTest.CreateGoldenBackdrop();

    private static byte[] Render(GlassMaterial material)
    {
        var spec = GlassSpec.For(material, 1.0, Height / 2.0, insetDip: 0);
        var pixels = new byte[Width * Height * 4];
        GlassCompositor.DrawOverlay(Backdrop(), pixels, 0, 0, Width, Height, spec);
        return pixels;
    }

    /// <summary>与 GoldenTests 同一套图案，但 R=G=B：vibrancy 不会放大中心差异，只留折射可测。</summary>
    public static GlassBackdrop GrayBackdrop()
    {
        var bg = GlassSelfTest.CreateGoldenBackdrop();
        for (int i = 0; i < bg.Base.Length; i += 4)
        {
            bg.Base[i] = bg.Base[i + 1];
            bg.Base[i + 2] = bg.Base[i + 1]; // B = R = G
        }
        bg.Base[3] = 255;
        bg.BuildMips();
        return bg;
    }
    private static int AlphaAt(byte[] pixels, int x, int y) => pixels[((y * Width) + x) * 4 + 3];

    [Fact]
    public void Render_IsTransparentAtCornersAndOpaqueInTheMiddle()
    {
        var pixels = Render(GlassMaterial.Liquid());

        Assert.Equal(0, AlphaAt(pixels, 1, 1));
        Assert.Equal(0, AlphaAt(pixels, Width - 2, 1));
        Assert.Equal(0, AlphaAt(pixels, 1, Height - 2));
        Assert.Equal(255, AlphaAt(pixels, Width / 2, Height / 2));
    }

    [Fact]
    public void Render_ShapeIsLeftRightSymmetric()
    {
        var pixels = Render(GlassMaterial.Liquid());

        // 形状（覆盖率）必须严格对称；颜色不在此列：mip 链在奇数尺寸上做 2x2 盒式滤波，
        // 最后一级会把最右侧的一列折回去，这是从 Atrium 原样带来的性质。
        int maxDiff = 0;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width / 2; x++)
                maxDiff = Math.Max(maxDiff, Math.Abs(AlphaAt(pixels, x, y) - AlphaAt(pixels, Width - 1 - x, y)));

        Assert.True(maxDiff <= 2, $"左右不对称：{maxDiff}");
    }

    [Fact]
    public void Render_RefractsNearTheRimButNotAtTheCentre()
    {
        // 关掉模糊，只留折射：这样中心几乎与背景一致，差异全部来自边沿的位移
        var material = GlassMaterial.Liquid();
        material.Blur = 0;

        // 用灰阶背景测：vibrancy 对灰阶是恒等变换，中心差异只剩一点提亮，边沿才是位移
        var bg = GrayBackdrop();
        var spec = GlassSpec.For(material, 1.0, Height / 2.0, insetDip: 0);
        var pixels = new byte[Width * Height * 4];
        GlassCompositor.DrawOverlay(bg, pixels, 0, 0, Width, Height, spec);

        double Delta(int x, int y)
        {
            int o = (y * Width + x) * 4;
            double sum = 0;
            for (int c = 0; c < 3; c++) sum += Math.Abs(pixels[o + c] - bg.Base[o + c]);
            return sum / 3;
        }

        double rim = Delta(3, Height / 2);
        double centre = Delta(Width / 2, Height / 2);

        Assert.True(rim > 40, $"边沿几乎没有折射：{rim:F1}");
        Assert.True(rim > centre * 2, $"边沿 {rim:F1} 与中心 {centre:F1} 区别不明显");
    }

    [Fact]
    public void Render_KeepsWholeShapeOpaqueForEveryPreset()
    {
        foreach (var material in new[] { GlassMaterial.Liquid(), GlassMaterial.Frosted() })
        {
            var pixels = Render(material);

            int transparentInside = 0;
            for (int y = Height / 2 - 4; y <= Height / 2 + 4; y++)
                for (int x = 6; x < Width - 6; x++)
                    if (AlphaAt(pixels, x, y) < 250) transparentInside++;

            Assert.True(transparentInside == 0, $"{material.Preset} 内部出现透明像素：{transparentInside}");
        }
    }

    [Fact]
    public void Render_IsDeterministicAcrossRuns()
    {
        var a = GlassSelfTest.Hash(Render(GlassMaterial.Liquid()));
        var b = GlassSelfTest.Hash(Render(GlassMaterial.Liquid()));
        Assert.Equal(a, b);
    }
}