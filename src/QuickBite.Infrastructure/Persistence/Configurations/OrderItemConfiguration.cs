using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence.Configurations;

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).UseIdentityAlwaysColumn();

        // Snapshot columns: copied from the dish when the order was placed and never updated.
        builder.Property(i => i.DishName).HasMaxLength(Dish.NameMaxLength).IsRequired();
        builder.Property(i => i.UnitPrice).HasPrecision(10, 2);
        builder.Property(i => i.LineTotal).HasPrecision(10, 2);

        // Reference back to the menu dish. Restrict: a dish used in an order can never be deleted.
        builder.HasOne<Dish>().WithMany().HasForeignKey(i => i.DishId).OnDelete(DeleteBehavior.Restrict);
    }
}
