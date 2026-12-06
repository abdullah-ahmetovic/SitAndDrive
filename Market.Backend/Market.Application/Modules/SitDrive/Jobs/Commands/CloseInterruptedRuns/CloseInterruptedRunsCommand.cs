namespace Market.Application.Modules.SitDrive.Jobs.Commands.CloseInterruptedRuns;

/// <summary>
/// Sent once when the API starts: a run that is still "Running" was cut off when the API stopped,
/// because no run can be in progress before the API has started.
/// </summary>
public sealed record CloseInterruptedRunsCommand : IRequest<int>;
