using System.Reflection;
using CurrencyPortfolio.Api.Configuration;
using CurrencyPortfolio.Api.Middleware;
using CurrencyPortfolio.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var cleanedErrors = new Dictionary<string, string[]>();

            foreach (var (key, entry) in context.ModelState)
            {
                var messages = entry.Errors.Select(e =>
                {
                    if (e.ErrorMessage.Contains("could not be converted to System.Decimal"))
                        return "The provided amount is out of range. Please enter a valid numeric value.";

                    if (e.ErrorMessage.Contains("could not be converted"))
                        return "The provided value has an invalid format.";

                    return e.ErrorMessage;
                }).ToArray();

                if (messages.Length > 0)
                    cleanedErrors[key] = messages;
            }

            // When JSON parsing fails, the body is null so model binding adds a "required" error for the
            // whole request object. Keep only the specific field errors if we already have them.
            if (cleanedErrors.Count > 1)
            {
                cleanedErrors.Remove("request");
                cleanedErrors.Remove("$");
            }

            var problemDetails = new ValidationProblemDetails(cleanedErrors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred.",
                Instance = context.HttpContext.Request.Path
            };

            return new BadRequestObjectResult(problemDetails)
            {
                ContentTypes = { "application/problem+json" }
            };
        };
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    options.IncludeXmlComments(xmlPath);
});

builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddApplicationServices();
builder.Services.AddExchangeRateServices(builder.Configuration);

builder.Services.AddHealthChecks()
    .AddDbContextCheck<CurrencyPortfolioDbContext>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CurrencyPortfolioDbContext>();
    db.Database.Migrate();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
