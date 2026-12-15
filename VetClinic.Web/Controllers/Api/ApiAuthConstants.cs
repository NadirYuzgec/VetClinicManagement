using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace VetClinic.Web.Controllers.Api;

public static class ApiAuthConstants
{
    public const string CookieOrJwt = "Identity.Application," + JwtBearerDefaults.AuthenticationScheme;
}