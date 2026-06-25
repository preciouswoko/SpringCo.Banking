using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SpringCo.Application.Interfaces;
using SpringCo.Application.Services;

namespace SpringCo.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<IInterestService, InterestService>();
        services.AddScoped<IRelationshipService, RelationshipService>();
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        return services;
    }
}
