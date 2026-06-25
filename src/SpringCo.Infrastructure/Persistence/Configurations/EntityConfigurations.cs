using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SpringCo.Domain.Entities;

namespace SpringCo.Infrastructure.Persistence.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> e)
    {
        e.ToTable("Customers");
        e.HasKey(x => x.Id);
        e.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        e.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        e.Property(x => x.Email).HasMaxLength(256).IsRequired();
        e.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        e.Property(x => x.Bvn).HasMaxLength(11);
        e.Property(x => x.RowVersion).IsRowVersion();

        e.HasIndex(x => x.Email).IsUnique();
        e.HasIndex(x => x.PhoneNumber).IsUnique();

        e.HasMany(x => x.Accounts)
         .WithOne(a => a.Customer)
         .HasForeignKey(a => a.CustomerId)
         .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> e)
    {
        e.ToTable("Accounts");
        e.HasKey(x => x.Id);
        e.Property(x => x.AccountNumber).HasMaxLength(20).IsRequired();
        e.Property(x => x.Balance).HasColumnType("decimal(18,2)").IsRequired();
        e.Property(x => x.AccountType).HasConversion<int>();
        e.Property(x => x.Status).HasConversion<int>();
        e.Property(x => x.RowVersion).IsRowVersion();

        e.HasIndex(x => x.AccountNumber).IsUnique();
        e.HasIndex(x => x.CustomerId);

        e.HasMany(x => x.Transactions)
         .WithOne(t => t.Account)
         .HasForeignKey(t => t.AccountId)
         .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> e)
    {
        e.ToTable("Transactions");
        e.HasKey(x => x.Id);
        e.Property(x => x.Reference).HasMaxLength(40).IsRequired();
        e.Property(x => x.Amount).HasColumnType("decimal(18,2)").IsRequired();
        e.Property(x => x.BalanceAfter).HasColumnType("decimal(18,2)").IsRequired();
        e.Property(x => x.Type).HasConversion<int>();
        e.Property(x => x.Status).HasConversion<int>();
        e.Property(x => x.Narration).HasMaxLength(255);
        e.Property(x => x.IdempotencyKey).HasMaxLength(80);
        e.Property(x => x.RowVersion).IsRowVersion();

        e.HasIndex(x => x.Reference).IsUnique();
        e.HasIndex(x => x.AccountId);
        e.HasIndex(x => new { x.IdempotencyKey, x.Type });
    }
}

public sealed class InterestCalculationConfiguration : IEntityTypeConfiguration<InterestCalculation>
{
    public void Configure(EntityTypeBuilder<InterestCalculation> e)
    {
        e.ToTable("InterestCalculations");
        e.HasKey(x => x.Id);
        e.Property(x => x.PrincipalBalance).HasColumnType("decimal(18,2)");
        e.Property(x => x.AnnualRate).HasColumnType("decimal(9,4)");
        e.Property(x => x.InterestAmount).HasColumnType("decimal(18,2)");
        e.Property(x => x.RowVersion).IsRowVersion();
        e.HasIndex(x => x.AccountId);
        e.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> e)
    {
        e.ToTable("AuditLogs");
        e.HasKey(x => x.Id);
        e.Property(x => x.EntityName).HasMaxLength(100).IsRequired();
        e.Property(x => x.Action).HasMaxLength(40).IsRequired();
        e.Property(x => x.PerformedBy).HasMaxLength(100).IsRequired();
        e.Property(x => x.IpAddress).HasMaxLength(64);
        e.Property(x => x.RowVersion).IsRowVersion();
        e.HasIndex(x => new { x.EntityName, x.EntityId });
    }
}

public sealed class ErrorLogConfiguration : IEntityTypeConfiguration<ErrorLog>
{
    public void Configure(EntityTypeBuilder<ErrorLog> e)
    {
        e.ToTable("ErrorLogs");
        e.HasKey(x => x.Id);
        e.Property(x => x.Code).HasMaxLength(80).IsRequired();
        e.Property(x => x.Message).HasMaxLength(1000).IsRequired();
        e.Property(x => x.RowVersion).IsRowVersion();
        e.HasIndex(x => x.CorrelationId);
    }
}

public sealed class IdempotencyConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> e)
    {
        e.ToTable("IdempotencyRecords");
        e.HasKey(x => x.Id);
        e.Property(x => x.Key).HasMaxLength(80).IsRequired();
        e.Property(x => x.RequestHash).HasMaxLength(64).IsRequired();
        e.Property(x => x.ResponseBody).HasColumnType("text");
        e.Property(x => x.Status).HasMaxLength(20);
        e.Property(x => x.RowVersion).IsRowVersion();
        e.HasIndex(x => x.Key).IsUnique();
    }
}
