using System;
using UnityEngine;

namespace LazyPainter;

public readonly struct QuietLogs : IDisposable
{
    private readonly LogType previous;

    public QuietLogs(LogType minimum)
    {
        previous = Debug.unityLogger.filterLogType;
        Debug.unityLogger.filterLogType = minimum;
    }

    public static QuietLogs Begin() => new(LogType.Warning);

    public void Dispose() =>
        Debug.unityLogger.filterLogType = previous;
}
