using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence.Configurations;

internal sealed class DishConfiguration : IEntityTypeConfiguration<Dish>
{
    public void Configure(EntityTypeBuilder<Dish> builder)
    {
        builder.ToTable("Dishes");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).UseIdentityAlwaysColumn();

        builder.Property(d => d.Name).HasMaxLength(Dish.NameMaxLength).IsRequired();
        builder.Property(d => d.Description).HasMaxLength(Dish.DescriptionMaxLength);
        builder.Property(d => d.Price).HasPrecision(10, 2); // INR, 2 decimal places
        builder.Property(d => d.Category).HasConversion<string>().HasMaxLength(20); // stored as readable text

        // A dish belongs to exactly one restaurant. Restrict = the database refuses to delete a
        // restaurant that still has dishes, so menu and order history can never disappear by accident.
        builder.HasOne<Restaurant>()
            .WithMany()
            .HasForeignKey(d => d.RestaurantId)
            .OnDelete(DeleteBehavior.Restrict);

        // The menu screen filters by restaurant (+ category / availability) and sorts by price or name.
        builder.HasIndex(d => new { d.RestaurantId, d.Category });
    }
}
