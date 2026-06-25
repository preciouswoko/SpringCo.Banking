using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SpringCo.Application.Interfaces;
using SpringCo.Domain.Interfaces;
using SpringCo.Infrastructure.Caching;
using SpringCo.Infrastructure.Persistence;
using SpringCo.Infrastructure.Repositories;
using SpringCo.Infrastructure.Services;

namespace SpringCo.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");

        services.AddDbContext<AppDbContext>(opt =>
            opt.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString),
                my => my.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null)));

        services.AddMemoryCache(options =>
        {
            options.SizeLimit = 1024; 
        });
        services.AddScoped<ICacheService, MemoryCacheService>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();
        services.AddScoped<IAccountNumberGenerator, AccountNumberGenerator>();

        return services;
    }
}
