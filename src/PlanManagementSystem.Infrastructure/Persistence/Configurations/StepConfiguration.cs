using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlanManagementSystem.Domain.Plans;
using PlanManagementSystem.Infrastructure.Persistence.Converters;

namespace PlanManagementSystem.Infrastructure.Persistence.Configurations;

public sealed class StepConfiguration : IEntityTypeConfiguration<Step>
{
    public void Configure(EntityTypeBuilder<Step> builder)
    {
        builder.ToTable("Steps");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .HasColumnName("Id")
            .HasColumnType("TEXT")
            .ValueGeneratedNever();

        builder.Property(s => s.Name)
            .HasColumnName("Name")
            .HasColumnType("TEXT")
            .HasMaxLength(StepName.MaxLength)
            .IsRequired()
            .HasConversion(new StepNameValueConverter());

        builder.Property(s => s.Order)
            .HasColumnName("Order")
            .HasColumnType("INTEGER")
            .IsRequired();

        builder.Property(s => s.EstimatedTime)
            .HasColumnName("EstimatedMinutes")
            .HasColumnType("INTEGER")
            .IsRequired()
            .HasConversion(new EstimatedTimeValueConverter());

        builder.HasIndex("PlanId").HasDatabaseName("IX_Steps_PlanId");
        builder.HasIndex("PlanId", "Order").HasDatabaseName("IX_Steps_PlanId_Order");
    }
}