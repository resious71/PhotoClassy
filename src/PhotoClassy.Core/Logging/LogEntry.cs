using System;

namespace PhotoClassy.Core.Logging
{
    public enum LogLevel
    {
        Info,
        Success,
        Warning,
        Error,
        Duplicate
    }

    public class LogEntry
    {
        public LogEntry(LogLevel level, string message, string path = null, bool isPermissionError = false)
        {
            Time = DateTime.Now;
            Level = level;
            Message = message;
            Path = path;
            IsPermissionError = isPermissionError;
        }

        public DateTime Time { get; }

        public LogLevel Level { get; }

        public string Message { get; }

        /// <summary>관련 파일 경로 (없으면 null).</summary>
        public string Path { get; }

        /// <summary>권한이 없어 생긴 오류인지 (관리자 권한 재실행 안내용).</summary>
        public bool IsPermissionError { get; }

        public string Icon
        {
            get
            {
                switch (Level)
                {
                    case LogLevel.Success: return "✅";
                    case LogLevel.Warning: return "⚠️";
                    case LogLevel.Error: return "❌";
                    case LogLevel.Duplicate: return "🔄";
                    default: return "ℹ️";
                }
            }
        }

        public override string ToString()
        {
            var text = $"[{Time:yyyy-MM-dd HH:mm:ss}] {Icon} {Message}";
            return string.IsNullOrEmpty(Path) ? text : $"{text} ({Path})";
        }
    }
}
