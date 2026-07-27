namespace KaifacSalon.Domain.Entities;

public sealed class Product : MasterEntity
{
    public Guid SalonId { get; set; }
    public required string Code { get; set; }
    public required string NameEnglish { get; set; }
    public required string NameArabic { get; set; }
    public string? PrimaryImageUrl { get; set; }
    public string? GalleryImageUrlsJson { get; set; }
    public string? DescriptionEnglish { get; set; }
    public string? DescriptionArabic { get; set; }
    public string? Brand { get; set; }
    public required string UnitOfMeasure { get; set; }
    public decimal CostPrice { get; set; }
    public decimal RetailPrice { get; set; }
    public int DisplayOrder { get; set; }
    public bool TrackStock { get; set; } = true;

    public Salon Salon { get; set; } = null!;
    public ICollection<ProductBarcode> Barcodes { get; set; } = new List<ProductBarcode>();
    public ICollection<BranchProductSetting> BranchSettings { get; set; } = new List<BranchProductSetting>();
    public ICollection<BranchStockBalance> StockBalances { get; set; } = new List<BranchStockBalance>();
}

public sealed class ProductBarcode : MasterEntity
{
    public Guid SalonId { get; set; }
    public Guid ProductId { get; set; }
    public required string Barcode { get; set; }
    public required string BarcodeType { get; set; }
    public bool IsPrimary { get; set; }

    public Product Product { get; set; } = null!;
}

public sealed class BranchProductSetting : MasterEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid ProductId { get; set; }
    public decimal? OverridePrice { get; set; }
    public decimal ReorderLevel { get; set; }
    public bool IsAvailableForSale { get; set; } = true;

    public Branch Branch { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

public sealed class BranchStockBalance : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid ProductId { get; set; }
    public decimal QuantityOnHand { get; set; }
    public decimal QuantityReserved { get; set; }
    public decimal AverageUnitCost { get; set; }
    public DateTime? LastMovementAtUtc { get; set; }

    public Branch Branch { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
