namespace AudioPlayer.Services
{
    public interface IAutoRunManager
    {
        bool IsAutoRunEnabled();
        void EnableAutoRun();
        void DisableAutoRun();
    }
}