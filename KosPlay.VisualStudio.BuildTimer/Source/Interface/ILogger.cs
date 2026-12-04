namespace KosPlay.VisualStudio.BuildTimer
{
    public enum LogLevel
    {
        DebugInfo = 0,
        UserInfo,
        Warning,
        Error
    }

    public interface ILogger
    {
        void LogMessage(string msg, LogLevel level);
    }

}
