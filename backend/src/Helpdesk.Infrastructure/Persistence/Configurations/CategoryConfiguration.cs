using Helpdesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Helpdesk.Infrastructure.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(x => x.Name)
            .IsUnique();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        var seededAt = new DateTimeOffset(2026, 3, 13, 0, 0, 0, TimeSpan.Zero);

        builder.HasData(
            new Category { Id = Guid.Parse("16fd2706-8baf-433b-82eb-8c7fada847da"), Name = "IT Support", CreatedAt = seededAt },
            new Category { Id = Guid.Parse("6d6f9e20-64c1-4a97-b0c3-f845f40a2da0"), Name = "Software", CreatedAt = seededAt },
            new Category { Id = Guid.Parse("d4e7f7f0-d77b-4ca7-b7b7-49835283cd8a"), Name = "Hardware", CreatedAt = seededAt },
            new Category { Id = Guid.Parse("8fb2450b-29cb-451f-b35d-19f74e4b8a89"), Name = "Access Request", CreatedAt = seededAt },
            new Category { Id = Guid.Parse("2c1b5dc3-4b17-4c63-92c3-31b2f43f9f2e"), Name = "Other", CreatedAt = seededAt });
    }
}
