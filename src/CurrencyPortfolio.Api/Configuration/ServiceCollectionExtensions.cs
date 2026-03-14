using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Application.ExchangeRates;
using CurrencyPortfolio.Application.Transactions;
using CurrencyPortfolio.Application.Wallets;
using CurrencyPortfolio.Infrastructure.Configuration;
using CurrencyPortfolio.Infrastructure.ExchangeRates;
using CurrencyPortfolio.Infrastructure.Persistence;
using CurrencyPortfolio.Infrastructure.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace CurrencyPortfolio.Api.Configuration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<CurrencyPortfolioDbContext>(options =>
        {
            options.UseSqlite(connectionString, sqliteOptions =>
            {
                sqliteOptions.MigrationsAssembly(typeof(CurrencyPortfolioDbContext).Assembly.FullName);
            });
        });

        services.AddScoped<ICurrencyPortfolioDbContext>(provider =>
            provider.GetRequiredService<CurrencyPortfolioDbContext>());

        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        services.AddScoped<CreateWalletHandler>();
        services.AddScoped<GetWalletByIdHandler>();
        services.AddScoped<GetWalletsHandler>();

        services.AddScoped<DepositFundsHandler>();
        services.AddScoped<WithdrawFundsHandler>();
        services.AddScoped<ConvertFundsHandler>();
        services.AddScoped<GetWalletTransactionHistoryHandler>();

        return services;
    }

    public static IServiceCollection AddExchangeRateServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<ExchangeRateSyncOptions>(
            configuration.GetSection(ExchangeRateSyncOptions.SectionName));

        var syncOptions = new ExchangeRateSyncOptions();
        configuration.GetSection(ExchangeRateSyncOptions.SectionName).Bind(syncOptions);

        services.AddHttpClient<INbpExchangeRateClient, NbpExchangeRateClient>(client =>
        {
            client.BaseAddress = new Uri(syncOptions.NbpApiBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(syncOptions.HttpTimeoutSeconds);
        });

        services.AddScoped<SyncExchangeRatesHandler>();
        services.AddScoped<GetLatestExchangeRateTableHandler>();

        services.AddSingleton<ExchangeRateSyncService>();
        services.AddHostedService<ExchangeRateSyncBackgroundService>();

        return services;
    }
}
