using System.Text.Json.Serialization;
using WeddingPlanner.Api.Auth;
using WeddingPlanner.Application;
using WeddingPlanner.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication();

// Errors (including unhandled exceptions) are returned as RFC 9457 ProblemDetails.
builder.Services.AddProblemDetails();

builder.Services.AddControllers(options =>
{
    // By default [ApiController] rejects null non-nullable properties before FluentValidation runs,
    // with differently worded messages. Turn that off so FluentValidation is the single source of validation errors.
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
})
.AddJsonOptions(options =>
{
    // Enums as names ("Owner") instead of numbers (1), in responses and requests:
    // readable for the client, and the OpenAPI document lists the allowed values.
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // The OpenAPI document is public in Development; the fallback policy would otherwise require a token.
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

// Authentication (who are you? reads the bearer token) must run before authorization (are you allowed?).
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
