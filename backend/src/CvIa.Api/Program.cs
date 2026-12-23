using System.Text.Json.Serialization;

using CvIa.Api.Billing;
using CvIa.Api.Cv;
using CvIa.Api.Documents;
using CvIa.Api.Identity;
using CvIa.Api.Identity.Cookies;
using CvIa.Api.Identity.Google;
using CvIa.Api.JobOffers;
using CvIa.Api.Shared;
using CvIa.Api.Shared.Authentication;
using CvIa.Api.Shared.Csrf;
using CvIa.Api.Shared.Logging;
using CvIa.Api.Shared.Middleware;
using CvIa.Api.Shared.Network;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Infrastructure;
using CvIa.Infrastructure.Shared.Persistence;

using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = 1_048_576;
});

// 1. Services : avant Build()
builder.Services.AddStructuredLogging(builder.Configuration);
builder.Services.AddOpenApi();
builder.Services.AddErrorHandling();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<CvIaDbContext>();

builder.Services.AddValidation();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    options.SerializerOptions.PropertyNameCaseInsensitive = false;
    options.SerializerOptions.AllowDuplicateProperties = false;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddJwtAuthentication();
builder.Services.AddRateLimiting();
builder.Services.AddTrustedProxies();
builder.Services.AddIdentityCookies();
builder.Services.AddGoogleSignIn(builder.Environment);
builder.Services.AddCorsAllowList(builder.Configuration, builder.Environment.IsProduction());
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddSingleton<IEmailConfirmationLinks, EmailConfirmationLinks>();

var app = builder.Build();

// 2. Pipeline et routes : après Build(). L'ordre compte.
app.UseTrustedProxies();
app.UseSecurityHeaders();
app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseCsrfHeader();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();

var api = app.MapGroup("/api/v1");
api.MapIdentity();
api.MapBilling();
api.MapCv();
api.MapTailoredCvs();
api.MapDocuments();
api.MapJobOffers();

app.Run();

public partial class Program;