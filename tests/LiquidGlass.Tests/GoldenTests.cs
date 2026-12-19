using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LiquidGlass;
using Xunit;

namespace LiquidGlass.Tests;

/// <summary>
/// 像素级基准：同一块确定性背景 + 同一套参数，渲染结果的 SHA-256 必须等于冻结值。
/// 冻结值与生成逻辑都在库里的 <see cref="GlassSelfTest"/>，任何语言只要命中同一个哈希，
/// 出图就是逐像素一致的（规范见 SPEC.md §6）。
/// </summary>
public class GoldenTests
{
    [Fact]
    public void Golden_MatchesFrozenHash()
    {
        var (hash, ok) = GlassSelfTest.Verify();
        Assert.True(ok, $"基准哈希不匹配：{hash}");
        Assert.Equal(GlassSelfTest.ExpectedHash, hash);
    }

    [Fact]
    public void Golden_ReferenceImage_IsReproducible()
    {
        // 设置 LIQUIDGLASS_WRITE_GOLDEN=<目录> 时把基准图写到该目录，用于人工比对与文档配图
        var dir = Environment.GetEnvironmentVariable("LIQUIDGLASS_WRITE_GOLDEN");
        if (string.IsNullOrEmpty(dir)) return;

        var pixels = GlassSelfTest.RenderGolden();
        Directory.CreateDirectory(dir);
        WritePng(Path.Combine(dir, "liquid-200x72.png"), pixels);
        File.WriteAllText(Path.Combine(dir, "liquid-200x72.sha256"), GlassSelfTest.Hash(pixels));
        Console.WriteLine("GOLDEN_HASH=" + GlassSelfTest.Hash(pixels));
    }

    private static void WritePng(string path, byte[] bgra)
    {
        var bmp = BitmapSource.Create(
            GlassSelfTest.Width, GlassSelfTest.Height, 96, 96,
            PixelFormats.Bgra32, null, bgra, GlassSelfTest.Width * 4);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(path);
        encoder.Save(fs);
    }
}