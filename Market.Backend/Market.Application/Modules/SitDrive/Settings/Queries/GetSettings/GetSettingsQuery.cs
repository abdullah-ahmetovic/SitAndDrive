using MediatR;

namespace Market.Application.Modules.SitDrive.Settings.Queries.GetSettings;

public sealed record GetSettingsQuery : IRequest<SettingsDto>;
