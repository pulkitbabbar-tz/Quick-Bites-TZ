using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Customers;

namespace QuickBite.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).UseIdentityAlwaysColumn();

        builder.Property(c => c.FullName).HasMaxLength(Customer.FullNameMaxLength).IsRequired();
        builder.Property(c => c.Email).HasMaxLength(Customer.EmailMaxLength).IsRequired();
        builder.Property(c => c.Phone).HasMaxLength(10).IsRequired();
        builder.Property(c => c.JoinedAt).IsRequired();

        // US-09 AC2: one email = one customer. The entity always stores the email lower-cased, and this
        // unique index is the final guarantee, even if two sign-ups with the same email arrive at the same
        // moment (the second INSERT fails and the API answers 409).
        builder.HasIndex(c => c.Email).IsUnique().HasDatabaseName(DatabaseConstraints.CustomerEmailUniqueIndex);
    }
}
