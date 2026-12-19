using System;
using System.Security.Cryptography;
using LiquidGlass;
using Xunit;

namespace LiquidGlass.Tests;

/// <summary>
/// 材质参数、连续圆角与一次完整合成的回归测试。全部跑在 CPU 上，不需要 GPU 或屏幕抓取。
/// </summary>
public class MaterialTests
{
    // ── 预设与参数映射 ──

    [Fact]
    public void LiquidPreset_MatchesDocumentedDefaults()
    {
        var liquid = GlassMaterial.Liquid();
        Assert.Equal(0.95, liquid.Transparency, 6);
        Assert.Equal(0.50, liquid.Blur, 6);
        Assert.Equal(30, liquid.Refraction, 6);
        Assert.Equal(24, liquid.Edge, 6);
        Assert.Equal(0.30, liquid.Dispersion, 6);
        Assert.Equal(0.80, liquid.Highlight, 6);
        Assert.Equal(0xFFFFFFu, liquid.Tint);
    }

    [Theory]
    [InlineData("Liquid")]
    [InlineData("liquid")]
    [InlineData("")]
    [InlineData("unknown")]
    public void ForPreset_FallsBackToLiquid(string preset)
        => Assert.Equal("Liquid", GlassMaterial.ForPreset(preset).Preset);

    [Fact]
    public void FrostedPreset_IsOPtInAndLessRefractive()
    {
        var frosted = GlassMaterial.ForPreset("Frosted");
        Assert.Equal("Frosted", frosted.Preset);
        Assert.True(frosted.Blur > GlassMaterial.Liquid().Blur);
        Assert.True(frosted.Refraction < GlassMaterial.Liquid().Refraction);
    }

    [Fact]
    public void Spec_MapsBlurToMipAndMix()
    {
        var material = new GlassMaterial { Blur = 0.5, Transparency = 0.95 };
        var spec = GlassSpec.For(material, pixelsPerDip: 1.0, cornerRadiusDip: 28, insetDip: 0);

        Assert.Equal(1.0 + 4.5 * 0.5, spec.BlurLod, 4); // + log2(1) = 0
        Assert.Equal(1.0, spec.BlurMix, 4);             // min(1, 4 * blur)
        Assert.Equal(0.05, spec.TintMix, 4);            // 1 - transparency
        Assert.Equal(28.0, spec.Radius, 4);
        Assert.Equal(0.0, spec.Inset, 4);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void Spec_ScalesWithDpiAndShiftsBlurLod(double scale)
    {
        var spec = GlassSpec.For(GlassMaterial.Liquid(), scale, cornerRadiusDip: 28, insetDip: 0);

        Assert.Equal(28 * scale, spec.Radius, 3);
        Assert.Equal(24 * scale, spec.Edge, 3);
        Assert.Equal(30 * scale, spec.Refract, 3);
        Assert.Equal(1.0 + 4.5 * 0.5 + Math.Log2(scale), spec.BlurLod, 3);
    }

    [Fact]
    public void Material_NormalizeClampsEveryField()
    {
        var bad = new GlassMaterial
        {
            Transparency = 5, Blur = -3, Refraction = 999, Edge = 0,
            Dispersion = 9, Highlight = -1, Shadow = 7, Tint = 0xFF123456,
        };
        bad.Normalize();

        Assert.Equal(1.0, bad.Transparency, 6);
        Assert.Equal(0.0, bad.Blur, 6);
        Assert.Equal(80.0, bad.Refraction, 6);
        Assert.Equal(1.0, bad.Edge, 6);
        Assert.Equal(1.0, bad.Dispersion, 6);
        Assert.Equal(0.0, bad.Highlight, 6);
        Assert.Equal(1.0, bad.Shadow, 6);
        Assert.Equal(0x123456u, bad.Tint); // 只保留 RGB
    }

    [Fact]
    public void Clone_IsDeepForScalars()
    {
        var a = GlassMaterial.Liquid();
        var b = a.Clone();
        b.Refraction = 5;
        Assert.NotEqual(a.Refraction, b.Refraction);
        Assert.Equal(a.Blur, b.Blur);
    }

    // ── 连续圆角 ──

    [Fact]
    public void CornerProfile_CircleHasConstantCurvature()
    {
        var circle = CornerProfile.For(80, 80, 40);
        Assert.Equal(0f, circle.A, 5);
        Assert.Equal(40f, circle.Reach, 5); // 半径 * 1.6 被半边长限制
    }

    [Fact]
    public void CornerProfile_CoverageIsInsideTheShape()
    {
        var profile = CornerProfile.For(360, 72, 28);
        Assert.True(profile.Coverage(180, 36, 360, 72) > 0.99f);    // 正中
        Assert.True(profile.Coverage(0.5f, 0.5f, 360, 72) < 0.01f); // 最容易漏的角
    }

    // ── 外观模式 ──

    [Fact]
    public void GlassMode_OffDisablesEverythingElseEnables()
    {
        Assert.False(GlassMode.IsEnabled(GlassMode.Off));
        Assert.False(GlassMode.IsEnabled("off"));
        Assert.True(GlassMode.IsEnabled(GlassMode.LiquidPreset));
        Assert.True(GlassMode.IsEnabled(GlassMode.Frosted));
        Assert.True(GlassMode.IsEnabled(GlassMode.Custom));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("bogus")]
    public void GlassMode_NormalizeFallsBackToLiquid(string? raw)
        => Assert.Equal(GlassMode.LiquidPreset, GlassMode.Normalize(raw));

    [Theory]
    [InlineData("Off", "Off")]
    [InlineData("off", "Off")]
    [InlineData(" FROSTED ", "Frosted")]
    [InlineData("custom", "Custom")]
    public void GlassMode_NormalizeKeepsKnownValues(string raw, string expected)
        => Assert.Equal(expected, GlassMode.Normalize(raw));

    [Fact]
    public void GlassMode_AllCoversEveryChoiceExactlyOnce()
    {
        Assert.Equal(4, GlassMode.All.Length);
        Assert.Equal(new[] { "Off", "Liquid", "Frosted", "Custom" }, GlassMode.All);
    }
}