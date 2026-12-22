using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence.Configurations;

internal sealed class RestaurantConfiguration : IEntityTypeConfiguration<Restaurant>
{
    public void Configure(EntityTypeBuilder<Restaurant> builder)
    {
        builder.ToTable("Restaurants");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).UseIdentityAlwaysColumn();

        builder.Property(r => r.Name).HasMaxLength(Restaurant.NameMaxLength).IsRequired();
        builder.Property(r => r.City).HasMaxLength(Restaurant.CityMaxLength).IsRequired();
        builder.Property(r => r.JoinedAt).IsRequired();

        // Browsing filters by city / open and sorts by name or date joined (US-02).
        builder.HasIndex(r => r.City);

        // Optimistic concurrency: PostgreSQL's hidden "xmin" column changes on every update.
        // If two requests load the same row and both save, the second gets a conflict instead of
        // silently overwriting the first.
        builder.Property<uint>("RowVersion").IsRowVersion();
    }
}
