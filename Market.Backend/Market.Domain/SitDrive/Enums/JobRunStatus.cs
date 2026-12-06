namespace Market.Domain.SitDrive.Enums;

public enum JobRunStatus
{
    Running = 0,
    Succeeded = 1,
    Failed = 2,

    /// <summary>The API stopped during the run (or was killed), so the run never finished.</summary>
    Interrupted = 3
}
