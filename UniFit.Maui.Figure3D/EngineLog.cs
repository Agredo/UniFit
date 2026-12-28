using Microsoft.Extensions.Logging;
using Stride.Core.Diagnostics;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace UniFit.Maui.Figure3D;

/// <summary>Passes what the engine reports to the log of the app. Otherwise nobody would see it.</summary>
internal static class EngineLog
{
    private static ILogger? target;

    /// <summary>Raised on any thread, with the message of the shader compiler.</summary>
    public static event Action<string>? ShaderFailed;

    public static void Attach(ILogger logger)
    {
        if (Interlocked.Exchange(ref target, logger) is null)
        {
            GlobalLogger.GlobalMessageLogged += OnMessage;
        }
    }

    private static void OnMessage(ILogMessage message)
    {
        var level = message.Type switch
        {
            LogMessageType.Fatal or LogMessageType.Error => LogLevel.Error,
            LogMessageType.Warning => LogLevel.Warning,
            LogMessageType.Info => LogLevel.Information,
            _ => LogLevel.Debug,
        };
        target?.Log(level, "Stride {Module}: {Text} {Exception}", message.Module, message.Text, message.ExceptionInfo);

        // EffectSystem, EffectCompiler, EffectCompilerCache
        if (level == LogLevel.Error && message.Module?.StartsWith("Effect", StringComparison.Ordinal) == true)
        {
            ShaderFailed?.Invoke(message.Text);
        }
    }
}
