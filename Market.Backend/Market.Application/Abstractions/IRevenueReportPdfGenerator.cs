using Market.Application.Modules.SitDrive.Dashboard.Queries.GetRevenueReport;

namespace Market.Application.Abstractions;

public interface IRevenueReportPdfGenerator
{
    byte[] Generate(RevenueReportDto report);
}
