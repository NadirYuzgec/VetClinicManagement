using VetClinic.Web.Models.Dtos;

namespace VetClinic.Web.Services;

public interface IReportService
{
    Task<ClinicStatsDto> GetDashboardStatsAsync();
}