using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Salon.Infrastructure.Persistence.Configurations;

internal sealed class StockTransactionReadNavigationConfiguration
    : IEntityTypeConfiguration<StockTransaction>
{
    public void Configure(EntityTypeBuilder<StockTransaction> builder)
    {
        builder.Navigation(item => item.Branch).AutoInclude();
    }
}
