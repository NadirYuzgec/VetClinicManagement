using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using VetClinic.Web.Data;
using VetClinic.Web.Services;

namespace VetClinic.Web.Mcp;

public interface IMcpServerService
{
    IReadOnlyList<McpToolDefinition> GetToolDefinitions();
    Task<JsonRpcResponse> HandleAsync(JsonRpcRequest request, ClaimsPrincipal user);
}

public class McpServerService : IMcpServerService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IClinicService _clinicService;
    private readonly IServiceItemService _serviceItemService;
    private readonly IVeterinarianService _vetService;
    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IAppointmentService _appointmentService;
    private readonly IReportService _reportService;

    public McpServerService(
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

    public IReadOnlyList<McpToolDefinition> GetToolDefinitions() =>
    [
        new McpToolDefinition(
            "klinikleri_listele",
            "Sistemdeki aktif veteriner kliniklerini, adreslerini ve çalışma saatlerini listeler.",
            new
            {
                type = "object",
                properties = new { },
                additionalProperties = false
            }),

        new McpToolDefinition(
            "hizmetleri_listele",
            "Klinik hizmetlerini, sürelerini (dakika) ve ücretlerini (TL) listeler. İsteğe bağlı olarak clinicId veya maxPrice ile filtrelenebilir.",
            new
            {
                type = "object",
                properties = new
                {
                    clinicId = new { type = "integer", description = "Klinik ID filtresi (isteğe bağlı)" },
                    maxPrice = new { type = "number", description = "Maksimum ücret filtresi TL (isteğe bağlı)" }
                },
                additionalProperties = false
            }),

        new McpToolDefinition(
            "uygun_veteriner_bul",
            "Uzmanlık, hizmet veya tarihe göre aktif veteriner hekimleri bulur. serviceItemId ve date (yyyy-MM-dd) birlikte verilirse o günkü boş randevu slotlarını da hesaplar.",
            new
            {
                type = "object",
                properties = new
                {
                    specialty = new { type = "string", description = "Uzmanlık alanı araması (örn: Cerrahi, Dahiliye)" },
                    serviceItemId = new { type = "integer", description = "Hizmet ID (slot hesabı için önerilir)" },
                    date = new { type = "string", description = "Tarih (yyyy-MM-dd formatında)" }
                },
                additionalProperties = false
            }),

        new McpToolDefinition(
            "asi_takvimi",
            "Kullanıcının yetkisine göre belirli bir evcil hayvanın tüm aşı geçmişini (petId verilirse) veya yaklaşan/gecikmiş aşıları (withinDays) listeler. IDOR korumalıdır.",
            new
            {
                type = "object",
                properties = new
                {
                    petId = new { type = "integer", description = "Belirli bir evcil hayvanın aşı karnesi için ID (isteğe bağlı)" },
                    withinDays = new { type = "integer", description = "Önümüzdeki kaç gün içindeki yaklaşan aşılar getirilsin (varsayılan: 30)" }
                },
                additionalProperties = false
            }),

        new McpToolDefinition(
            "randevu_olustur",
            "Çakışma ve müsaitlik kurallarını işleten ortak servis üzerinden yeni bir veteriner randevusu oluşturur.",
            new
            {
                type = "object",
                properties = new
                {
                    petId = new { type = "integer", description = "Evcil hayvan ID" },
                    veterinarianId = new { type = "integer", description = "Veteriner hekim ID" },
                    serviceItemId = new { type = "integer", description = "Hizmet ID" },
                    startTime = new { type = "string", description = "Başlangıç zamanı (yyyy-MM-ddTHH:mm)" },
                    ownerNotes = new { type = "string", description = "Şikayet veya ön bilgi (isteğe bağlı)" }
                },
                required = new[] { "petId", "veterinarianId", "serviceItemId", "startTime" },
                additionalProperties = false
            }),

        new McpToolDefinition(
            "randevu_durum_guncelle",
            "Randevunun durumunu yetkiye göre günceller: approve (onayla), reject (reddet), complete (muayene notuyla tamamla), cancel (iptal et).",
            new
            {
                type = "object",
                properties = new
                {
                    appointmentId = new { type = "integer", description = "Randevu ID" },
                    action = new { type = "string", @enum = new[] { "approve", "reject", "complete", "cancel" }, description = "Yapılacak işlem" },
                    note = new { type = "string", description = "Muayene notu veya red/iptal nedeni (isteğe bağlı)" }
                },
                required = new[] { "appointmentId", "action" },
                additionalProperties = false
            }),

        new McpToolDefinition(
            "klinik_istatistikleri",
            "Yalnızca Admin rolü için klinik genelindeki randevu dağılımı, tamamlanan ciro, yaklaşan aşı sayısı ve hekim iş yükü özetini döndürür.",
            new
            {
                type = "object",
                properties = new { },
                additionalProperties = false
            })
    ];

    public async Task<JsonRpcResponse> HandleAsync(JsonRpcRequest request, ClaimsPrincipal user)
    {
        if (request.JsonRpc != "2.0" || string.IsNullOrWhiteSpace(request.Method))
            return ErrorResponse(request.Id, -32600, "Geçersiz JSON-RPC 2.0 isteği.");

        return request.Method switch
        {
            "initialize" => new JsonRpcResponse
            {
                Id = request.Id,
                Result = new
                {
                    protocolVersion = "2025-03-26",
                    capabilities = new
                    {
                        tools = new { listChanged = false }
                    },
                    serverInfo = new
                    {
                        name = "vetclinic-mcp-server",
                        version = "1.0.0"
                    }
                }
            },

            "ping" => new JsonRpcResponse
            {
                Id = request.Id,
                Result = new { status = "pong", utc = DateTime.UtcNow }
            },

            "tools/list" => new JsonRpcResponse
            {
                Id = request.Id,
                Result = new { tools = GetToolDefinitions() }
            },

            "tools/call" => await ExecuteToolCallAsync(request, user),

            _ => ErrorResponse(request.Id, -32601, $"Desteklenmeyen MCP metodu: {request.Method}")
        };
    }

    private async Task<JsonRpcResponse> ExecuteToolCallAsync(JsonRpcRequest request, ClaimsPrincipal user)
    {
        if (request.Params is null || request.Params.Value.ValueKind != JsonValueKind.Object)
            return ErrorResponse(request.Id, -32602, "tools/call için geçerli bir 'params' nesnesi gereklidir.");

        if (!request.Params.Value.TryGetProperty("name", out var nameProp) || string.IsNullOrWhiteSpace(nameProp.GetString()))
            return ErrorResponse(request.Id, -32602, "Çağrılacak araç adı ('name') belirtilmelidir.");

        var toolName = nameProp.GetString()!;
        JsonElement? args = request.Params.Value.TryGetProperty("arguments", out var argsProp) && argsProp.ValueKind == JsonValueKind.Object
            ? argsProp
            : null;

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var isAdmin = user.IsInRole(Roles.Admin);
        var isVet = user.IsInRole(Roles.Veteriner);
        var isStaff = isAdmin || isVet;

        try
        {
            var toolResult = toolName switch
            {
                "klinikleri_listele" => await ToolListClinicsAsync(),
                "hizmetleri_listele" => await ToolListServicesAsync(args),
                "uygun_veteriner_bul" => await ToolFindVetsAsync(args),
                "asi_takvimi" => await ToolVaccinationScheduleAsync(args, userId, isStaff),
                "randevu_olustur" => await ToolCreateAppointmentAsync(args, userId, isAdmin, isVet),
                "randevu_durum_guncelle" => await ToolUpdateAppointmentStatusAsync(args, userId, isAdmin),
                "klinik_istatistikleri" => await ToolClinicStatsAsync(isAdmin),
                _ => null
            };

            if (toolResult is null)
                return ErrorResponse(request.Id, -32602, $"Bilinmeyen MCP aracı: {toolName}");

            return new JsonRpcResponse
            {
                Id = request.Id,
                Result = toolResult
            };
        }
        catch (Exception ex)
        {
            return new JsonRpcResponse
            {
                Id = request.Id,
                Result = ToolError($"Araç çalıştırılırken beklenmeyen bir hata oluştu: {ex.Message}")
            };
        }
    }

    private async Task<McpCallToolResult> ToolListClinicsAsync()
    {
        var clinics = await _clinicService.GetAllAsync(onlyActive: true);
        var payload = clinics.Select(c => new
        {
            c.Id,
            c.Name,
            c.Address,
            c.Phone,
            WorkingHours = $"{c.OpeningTime:HH\\:mm} - {c.ClosingTime:HH\\:mm}",
            ActiveServiceCount = c.Services.Count(s => s.IsActive),
            ActiveVetCount = c.Veterinarians.Count(v => v.IsActive)
        }).ToList();

        return ToolOk(payload);
    }

    private async Task<McpCallToolResult> ToolListServicesAsync(JsonElement? args)
    {
        var clinicId = GetInt(args, "clinicId");
        var maxPrice = GetDecimal(args, "maxPrice");

        var items = await _serviceItemService.GetAllAsync(clinicId, onlyActive: true);
        var filtered = items.AsEnumerable();
        if (maxPrice.HasValue)
            filtered = filtered.Where(s => s.Price <= maxPrice.Value);

        var payload = filtered.Select(s => new
        {
            s.Id,
            s.ClinicId,
            ClinicName = s.Clinic.Name,
            s.Name,
            s.Description,
            s.DurationMinutes,
            s.Price
        }).ToList();

        return ToolOk(payload);
    }

    private async Task<McpCallToolResult> ToolFindVetsAsync(JsonElement? args)
    {
        var specialty = GetString(args, "specialty");
        var serviceItemId = GetInt(args, "serviceItemId");
        var dateText = GetString(args, "date");

        DateOnly? parsedDate = null;
        if (!string.IsNullOrWhiteSpace(dateText))
        {
            if (!DateOnly.TryParseExact(dateText.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                return ToolError("Tarih formatı 'yyyy-MM-dd' olmalıdır (örn: 2026-12-18).");
            parsedDate = d;
        }

        var vets = await _vetService.GetAllAsync(onlyActive: true);
        var filtered = vets.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(specialty))
            filtered = filtered.Where(v => v.Specialty.Contains(specialty.Trim(), StringComparison.OrdinalIgnoreCase));

        if (serviceItemId.HasValue)
            filtered = filtered.Where(v => v.VeterinarianServices.Any(vs => vs.ServiceItemId == serviceItemId.Value));

        if (parsedDate.HasValue)
            filtered = filtered.Where(v => v.Availabilities.Any(a => a.IsAvailable && a.DayOfWeek == parsedDate.Value.DayOfWeek));

        var results = new List<object>();
        foreach (var v in filtered)
        {
            List<string>? slots = null;
            if (parsedDate.HasValue && serviceItemId.HasValue)
            {
                var available = await _appointmentService.GetAvailableSlotsAsync(v.Id, serviceItemId.Value, parsedDate.Value);
                slots = available.Select(s => s.Label).ToList();
            }

            results.Add(new
            {
                v.Id,
                v.FullName,
                v.Specialty,
                ClinicName = v.Clinic.Name,
                Services = v.VeterinarianServices.Select(vs => new { vs.ServiceItemId, vs.ServiceItem.Name }).ToList(),
                AvailableSlots = slots
            });
        }

        return ToolOk(results);
    }

    private async Task<McpCallToolResult> ToolVaccinationScheduleAsync(JsonElement? args, string userId, bool isStaff)
    {
        var petId = GetInt(args, "petId");
        var withinDays = GetInt(args, "withinDays") ?? 30;

        if (petId.HasValue)
        {
            var pet = await _petService.GetByIdAsync(petId.Value);
            if (pet is null)
                return ToolError("Belirtilen evcil hayvan bulunamadı.");

            if (!isStaff && pet.OwnerId != userId)
                return ToolError("Yetkisiz erişim (IDOR): Yalnızca kendi evcil hayvanlarınızın aşı bilgilerini görüntüleyebilirsiniz.");

            var records = await _vaccinationService.GetByPetIdAsync(pet.Id);
            return ToolOk(new
            {
                Pet = new { pet.Id, pet.Name, pet.Species },
                Vaccinations = records.Select(v => new
                {
                    v.Id,
                    v.VaccineName,
                    v.AdministeredDate,
                    v.NextDueDate,
                    AdministeredByVet = v.AdministeredByVet?.FullName,
                    v.Notes
                }).ToList()
            });
        }

        if (withinDays is < 1 or > 365)
            return ToolError("withinDays 1 ile 365 arasında olmalıdır.");

        var upcoming = await _vaccinationService.GetUpcomingDueAsync(isStaff ? null : userId, withinDays);
        var today = DateOnly.FromDateTime(DateTime.Today);

        return ToolOk(new
        {
            WithinDays = withinDays,
            Count = upcoming.Count,
            Items = upcoming.Select(v => new
            {
                v.Id,
                v.PetId,
                PetName = v.Pet.Name,
                PetSpecies = v.Pet.Species,
                v.VaccineName,
                v.AdministeredDate,
                v.NextDueDate,
                Status = v.NextDueDate < today ? "Gecikmiş" : "Yaklaşıyor"
            }).ToList()
        });
    }

    private async Task<McpCallToolResult> ToolCreateAppointmentAsync(
        JsonElement? args,
        string userId,
        bool isAdmin,
        bool isVet)
    {
        if (isVet && !isAdmin)
            return ToolError("Veteriner hekim hesapları hasta adına yeni randevu oluşturamaz.");

        var petId = GetInt(args, "petId");
        var vetId = GetInt(args, "veterinarianId");
        var serviceId = GetInt(args, "serviceItemId");
        var startTimeText = GetString(args, "startTime");
        var ownerNotes = GetString(args, "ownerNotes");

        if (petId is null || vetId is null || serviceId is null || string.IsNullOrWhiteSpace(startTimeText))
            return ToolError("petId, veterinarianId, serviceItemId ve startTime alanları zorunludur.");

        if (!DateTime.TryParse(startTimeText.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var startTime))
            return ToolError("startTime geçerli bir ISO tarih-saat olmalıdır (örn: 2026-12-18T10:00).");

        var result = await _appointmentService.CreateAsync(
            new CreateAppointmentRequest(petId.Value, vetId.Value, serviceId.Value, startTime, ownerNotes),
            userId,
            isAdmin);

        if (!result.Success)
            return ToolError(result.ErrorMessage ?? "Randevu oluşturulamadı.");

        var created = await _appointmentService.GetByIdAsync(result.Data!.Id);
        return ToolOk(new
        {
            Message = "Randevu başarıyla oluşturuldu.",
            AppointmentId = created!.Id,
            Pet = created.Pet.Name,
            Veterinarian = created.Veterinarian.FullName,
            Service = created.ServiceItem.Name,
            StartTime = created.StartTime.ToString("yyyy-MM-ddTHH:mm"),
            EndTime = created.EndTime.ToString("yyyy-MM-ddTHH:mm"),
            created.Price,
            created.Status
        });
    }

    private async Task<McpCallToolResult> ToolUpdateAppointmentStatusAsync(
        JsonElement? args,
        string userId,
        bool isAdmin)
    {
        var appointmentId = GetInt(args, "appointmentId");
        var action = GetString(args, "action")?.Trim().ToLowerInvariant();
        var note = GetString(args, "note");

        if (appointmentId is null || string.IsNullOrWhiteSpace(action))
            return ToolError("appointmentId ve action ('approve', 'reject', 'complete', 'cancel') zorunludur.");

        ServiceResult result = action switch
        {
            "approve" => await _appointmentService.ApproveAsync(appointmentId.Value, userId, isAdmin),
            "reject" => await _appointmentService.RejectAsync(appointmentId.Value, note, userId, isAdmin),
            "complete" => await _appointmentService.CompleteAsync(appointmentId.Value, note, userId, isAdmin),
            "cancel" => await _appointmentService.CancelByOwnerAsync(appointmentId.Value, note, userId, isAdmin),
            _ => ServiceResult.Fail("Geçersiz action değeri. İzin verilenler: approve, reject, complete, cancel.")
        };

        if (!result.Success)
            return ToolError(result.ErrorMessage ?? "İşlem gerçekleştirilemedi.");

        return ToolOk(new
        {
            AppointmentId = appointmentId.Value,
            Action = action,
            Message = "Randevu durumu başarıyla güncellendi."
        });
    }

    private async Task<McpCallToolResult> ToolClinicStatsAsync(bool isAdmin)
    {
        if (!isAdmin)
            return ToolError("Yetkisiz erişim: Klinik istatistikleri yalnızca Admin rolüne açıktır.");

        var stats = await _reportService.GetDashboardStatsAsync();
        return ToolOk(stats);
    }

    private static McpCallToolResult ToolOk(object payload) =>
        new([new McpContentBlock("text", JsonSerializer.Serialize(payload, JsonOpts))], IsError: false);

    private static McpCallToolResult ToolError(string message) =>
        new([new McpContentBlock("text", message)], IsError: true);

    private static JsonRpcResponse ErrorResponse(JsonElement? id, int code, string message) =>
        new() { Id = id, Error = new JsonRpcError { Code = code, Message = message } };

    private static string? GetString(JsonElement? args, string key)
    {
        if (args is null || !args.Value.TryGetProperty(key, out var prop))
            return null;

        return prop.ValueKind == JsonValueKind.String ? prop.GetString() : prop.ToString();
    }

    private static int? GetInt(JsonElement? args, string key)
    {
        if (args is null || !args.Value.TryGetProperty(key, out var prop))
            return null;

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out var val))
            return val;

        if (prop.ValueKind == JsonValueKind.String && int.TryParse(prop.GetString(), out var parsed))
            return parsed;

        return null;
    }

    private static decimal? GetDecimal(JsonElement? args, string key)
    {
        if (args is null || !args.Value.TryGetProperty(key, out var prop))
            return null;

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetDecimal(out var val))
            return val;

        if (prop.ValueKind == JsonValueKind.String &&
            decimal.TryParse(prop.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
            return parsed;

        return null;
    }
}