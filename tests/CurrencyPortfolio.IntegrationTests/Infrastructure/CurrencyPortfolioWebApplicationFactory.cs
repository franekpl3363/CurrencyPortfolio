using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Infrastructure.ExchangeRates;
using CurrencyPortfolio.Infrastructure.Persistence;
using CurrencyPortfolio.Infrastructure.Scheduling;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CurrencyPortfolio.IntegrationTests.Infrastructure;

public class CurrencyPortfolioWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly FakeNbpMessageHandler _fakeNbpHandler = new();
    private readonly SqliteConnection _connection;

    public FakeNbpMessageHandler FakeNbpHandler => _fakeNbpHandler;

    public CurrencyPortfolioWebApplicationFactory()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove existing DbContext registration
            var dbDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<CurrencyPortfolioDbContext>));
            if (dbDescriptor is not null)
            {
                services.Remove(dbDescriptor);
            }

            // Use shared in-memory SQLite connection for tests
            services.AddDbContext<CurrencyPortfolioDbContext>(options =>
            {
                options.UseSqlite(_connection);
            });

            services.AddScoped<ICurrencyPortfolioDbContext>(provider =>
                provider.GetRequiredService<CurrencyPortfolioDbContext>());

            // Remove existing NBP client registrations
            var nbpDescriptors = services.Where(d =>
                d.ServiceType == typeof(INbpExchangeRateClient) ||
                d.ServiceType == typeof(IHttpClientFactory))
                .ToList();

            foreach (var descriptor in nbpDescriptors)
            {
                services.Remove(descriptor);
            }

            // Register fake NBP client
            services.AddSingleton(_fakeNbpHandler);
            services.AddHttpClient<INbpExchangeRateClient, NbpExchangeRateClient>(client =>
            {
                client.BaseAddress = new Uri("https://fake-nbp.test");
            })
            .ConfigurePrimaryHttpMessageHandler(() => _fakeNbpHandler);

            // Remove background services for tests
            var hostedServiceDescriptors = services.Where(d =>
                d.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService) &&
                d.ImplementationType == typeof(ExchangeRateSyncBackgroundService))
                .ToList();

            foreach (var descriptor in hostedServiceDescriptors)
            {
                services.Remove(descriptor);
            }
        });

        builder.UseEnvironment("Testing");
    }

    public CurrencyPortfolioDbContext CreateDbContext()
    {
        var scope = Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<CurrencyPortfolioDbContext>();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
