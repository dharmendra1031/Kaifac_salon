using KaifacSalon.Application.Features.Products;
using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace KaifacSalon.Infrastructure.Features.Products;

/// <summary>
/// Prevents an inactive barcode from being persisted as the product's primary barcode.
/// This guard runs inside SaveChanges so crafted API requests and concurrent updates
/// cannot leave the product catalog in an invalid state.
/// </summary>
public sealed class ProductBarcodeInvariantInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        Validate(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Validate(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Validate(DbContext? dbContext)
    {
        if (dbContext is null)
        {
            return;
        }

        var invalidBarcode = dbContext.ChangeTracker
            .Entries<ProductBarcode>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified)
            .Select(entry => entry.Entity)
            .FirstOrDefault(barcode =>
                barcode.DeletedAtUtc is null &&
                barcode.IsPrimary &&
                !barcode.IsActive);

        if (invalidBarcode is not null)
        {
            throw new ProductManagementConflictException(
                "An inactive barcode cannot be the primary barcode. Activate it first or select another active barcode.");
        }
    }
}
