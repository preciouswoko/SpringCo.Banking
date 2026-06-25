using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SpringCo.Infrastructure.Persistence;
using Testcontainers.MySql;
using Xunit;

namespace SpringCo.IntegrationTests;


public sealed class BankingApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MySqlContainer _mysql = new MySqlBuilder()
        .WithDatabase("springco_banking")
        .WithUsername("springco")
        .WithPassword("springco_pwd")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor is not null) services.Remove(descriptor);

            services.AddDbContext<AppDbContext>(o =>
                o.UseMySql(_mysql.GetConnectionString(),
                    ServerVersion.AutoDetect(_mysql.GetConnectionString())));
        });
    }

    public async Task InitializeAsync()
    {
        await _mysql.StartAsync();
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    public new async Task DisposeAsync() => await _mysql.DisposeAsync();
}
