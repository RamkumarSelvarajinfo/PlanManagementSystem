using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlanManagementSystem.Domain.Plans;
using PlanManagementSystem.Infrastructure.Persistence.Converters;

namespace PlanManagementSystem.Infrastructure.Persistence.Configurations;

public sealed class PlanConfiguration : IEntityTypeConfiguration<Plan>
{
    public void Configure(EntityTypeBuilder<Plan> builder)
    {
        builder.ToTable("Plans");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasColumnName("Id")
            .HasColumnType("TEXT")
            .ValueGeneratedNever();

        builder.Property(p => p.Name)
            .HasColumnName("Name")
            .HasColumnType("TEXT")
            .HasMaxLength(PlanName.MaxLength)
            .IsRequired()
            .HasConversion(new PlanNameValueConverter());

        builder.Property(p => p.CreatedAt)
            .HasColumnName("CreatedAt")
            .HasColumnType("TEXT")
            .IsRequired();

        builder.HasIndex(p => p.Name).HasDatabaseName("IX_Plans_Name");

        var stepsNavigation = builder.Metadata.FindNavigation(nameof(Plan.Steps))!;
        stepsNavigation.SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany<Step>(nameof(Plan.Steps))
            .WithOne()
            .HasForeignKey("PlanId")
            .OnDelete(DeleteBehavior.Cascade);
    }
}