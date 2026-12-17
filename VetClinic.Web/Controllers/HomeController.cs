using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Data;
using VetClinic.Web.Models;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Services;
using VetClinic.Web.ViewModels;

namespace VetClinic.Web.Controllers;

public class HomeController : Controller
{
    private readonly IClinicService _clinicService;
    private readonly IServiceItemService _serviceItemService;
    private readonly IVeterinarianService _vetService;
    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IAppointmentService _appointmentService;
    private readonly IReportService _reportService;

    public HomeController(
        IClinicService clinicService,
        IServiceItemService serviceItemService,
        IVeterinarianService vetService,
        IPetService petService,
        IVaccinationService vaccinationService,
        IAppointmentService appointmentService,
        IReportService reportService)
    {
        _clinicService = clinicService;
        _serviceItemService = serviceItemService;
        _vetService = vetService;
        _petService = petService;
        _vaccinationService = vaccinationService;
        _appointmentService = appointmentService;
        _reportService = reportService;
    }

    public async Task<IActionResult> Index()
    {
        var model = new HomeDashboardViewModel
        {
            IsAuthenticated = User.Identity?.IsAuthenticated == true,
            DisplayName = User.Identity?.Name ?? string.Empty
        };

        if (!model.IsAuthenticated)
        {
            model.RoleMode = "Guest";
            model.Clinics = await _clinicService.GetAllAsync(onlyActive: true);
            model.FeaturedServices = (await _serviceItemService.GetAllAsync(onlyActive: true)).Take(6).ToList();
            model.Veterinarians = await _vetService.GetAllAsync(onlyActive: true);
            return View(model);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(DateTime.Today);

        if (User.IsInRole(Roles.Admin))
        {
            model.RoleMode = Roles.Admin;
            model.AdminStats = await _reportService.GetDashboardStatsAsync();
            model.PendingAppointments = (await _appointmentService.GetAllAsync(AppointmentStatus.Pending))
                .OrderBy(a => a.StartTime)
                .Take(6)
                .ToList();
            model.UpcomingAppointments = (await _appointmentService.GetAllAsync())
                .Where(a => a.StartTime >= now && a.Status is AppointmentStatus.Pending or AppointmentStatus.Approved)
                .OrderBy(a => a.StartTime)
                .Take(6)
                .ToList();
            model.UpcomingVaccinations = (await _vaccinationService.GetUpcomingDueAsync(ownerId: null, withinDays: 30))
                .Take(6)
                .ToList();
        }
        else if (User.IsInRole(Roles.Veteriner))
        {
            model.RoleMode = Roles.Veteriner;
            model.VetProfile = await _vetService.GetByUserIdAsync(currentUserId);

            if (model.VetProfile is not null)
            {
                var allVetAppointments = await _appointmentService.GetForVeterinarianAsync(model.VetProfile.Id);
                model.VetPendingCount = allVetAppointments.Count(a => a.Status == AppointmentStatus.Pending);
                model.VetApprovedCount = allVetAppointments.Count(a => a.Status == AppointmentStatus.Approved);
                model.VetCompletedCount = allVetAppointments.Count(a => a.Status == AppointmentStatus.Completed);

                model.TodayAppointments = allVetAppointments
                    .Where(a => DateOnly.FromDateTime(a.StartTime) == today &&
                                a.Status is AppointmentStatus.Pending or AppointmentStatus.Approved)
                    .OrderBy(a => a.StartTime)
                    .ToList();

                model.UpcomingAppointments = allVetAppointments
                    .Where(a => a.StartTime >= now &&
                                a.Status is AppointmentStatus.Pending or AppointmentStatus.Approved)
                    .OrderBy(a => a.StartTime)
                    .Take(8)
                    .ToList();
            }

            model.UpcomingVaccinations = (await _vaccinationService.GetUpcomingDueAsync(ownerId: null, withinDays: 30))
                .Take(6)
                .ToList();
        }
        else
        {
            model.RoleMode = Roles.Uye;
            model.MyPets = await _petService.GetAllAsync(currentUserId);

            var myAppointments = await _appointmentService.GetForOwnerAsync(currentUserId);
            model.UpcomingAppointments = myAppointments
                .Where(a => a.Status is AppointmentStatus.Pending or AppointmentStatus.Approved)
                .OrderBy(a => a.StartTime)
                .Take(6)
                .ToList();

            model.UpcomingVaccinations = await _vaccinationService.GetUpcomingDueAsync(ownerId: currentUserId, withinDays: 30);
        }

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult HttpStatus(int code)
    {
        ViewData["StatusCode"] = code;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}