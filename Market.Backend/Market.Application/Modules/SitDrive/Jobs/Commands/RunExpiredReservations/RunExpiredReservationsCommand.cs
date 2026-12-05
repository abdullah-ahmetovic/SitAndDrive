using Market.Application.Modules.SitDrive.Jobs.Queries.GetJobRuns;

namespace Market.Application.Modules.SitDrive.Jobs.Commands.RunExpiredReservations;

public sealed record RunExpiredReservationsCommand(JobTrigger Trigger) : IRequest<JobRunDto>;
