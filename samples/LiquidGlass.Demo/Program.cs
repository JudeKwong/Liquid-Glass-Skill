using System;
using System.Windows;
using LiquidGlass;

namespace LiquidGlass.Demo;

/// <summary>示例程序入口：不依赖 App.xaml，保持工程轻量。</summary>
internal static class Program
{
    /// <summary>
    /// 用法：
    ///   LiquidGlass.Demo              打开演示窗口
    ///   LiquidGlass.Demo --selftest   只跑一次基准渲染，打印哈希并退出（无界面，可在 CI 里跑）
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        if (Array.Exists(args, a => a.Equals("--selftest", StringComparison.OrdinalIgnoreCase)))
        {
            var (hash, ok) = GlassSelfTest.Verify();
            Console.WriteLine($"golden hash : {hash}");
            Console.WriteLine($"expected    : {GlassSelfTest.ExpectedHash}");
            Console.WriteLine(ok ? "SELFTEST OK" : "SELFTEST FAILED");
            return ok ? 0 : 1;
        }

        GlassDiagnostics.Log = message => Console.WriteLine("[glass] " + message);

        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        app.Run(new MainWindow());
        return 0;
    }
}