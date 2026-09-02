#!/usr/bin/env python3
from __future__ import annotations

from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
BACKEND = ROOT / "backend"
MIGRATIONS = BACKEND / "src" / "Salon.Infrastructure" / "Persistence" / "Migrations"

TECHNICAL_RANDOM_GUID_FILES = {
    "backend/src/Salon.Api/Authentication/JwtAccessTokenGenerator.cs",
    "backend/src/Salon.Api/Endpoints/Media/MediaEndpoints.cs",
    "backend/src/Salon.Infrastructure/Features/Inventory/InventoryManagementService.cs",
}


def rel(path: Path) -> str:
    return path.relative_to(ROOT).as_posix()


def required_replace(text: str, old: str, new: str, label: str) -> str:
    if old not in text:
        raise RuntimeError(f"{label}: expected text not found")
    return text.replace(old, new, 1)


def migrate_initial_setup(text: str) -> str:
    start = text.find("                var salonId = long.NewGuid();")
    end_marker = "                _dbContext.AppUsers.Add(ownerUser);"
    end = text.find(end_marker, start)
    if start < 0 or end < 0:
        raise RuntimeError("InitialSetupService: setup identity block not found")
    end += len(end_marker)

    replacement = '''                // SQL Server BIGINT IDENTITY values are created in dependency order.
                var salon = new global::Salon.Domain.Entities.Salon
                {
                    CountryProfileId = country.Id,
                    Code = NormalizeCode(command.SalonCode),
                    Name = command.SalonName.Trim(),
                    BusinessPhone = NormalizeOptional(command.BusinessPhone),
                    BusinessEmail = NormalizeEmail(command.BusinessEmail)
                };
                _dbContext.Salons.Add(salon);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var ownerUser = new AppUser
                {
                    SalonId = salon.Id,
                    FullName = command.OwnerName.Trim(),
                    EmailNormalized = ownerEmail,
                    PhoneNormalized = ownerPhone,
                    PasswordHash = _passwordHasher.Hash(command.Password),
                    UserType = "OWNER"
                };
                _dbContext.AppUsers.Add(ownerUser);
                await _dbContext.SaveChangesAsync(cancellationToken);
                salon.CreatedByUserId = ownerUser.Id;
                ownerUser.CreatedByUserId = ownerUser.Id;

                var salonSettings = new SalonSettings
                {
                    SalonId = salon.Id,
                    CountryCode = country.CountryCode,
                    CurrencyCode = country.DefaultCurrencyCode,
                    CurrencySymbol = country.DefaultCurrencySymbol,
                    CurrencyDecimalDigits = country.DefaultCurrencyDecimalDigits,
                    TimeZoneId = country.DefaultTimeZoneId,
                    DefaultLanguageCode = country.DefaultLanguageCode,
                    DateFormat = country.DateFormat,
                    TimeFormat = country.TimeFormat,
                    WeekStartDay = country.WeekStartDay,
                    FiscalYearStartMonth = country.FiscalYearStartMonth,
                    FiscalYearStartDay = country.FiscalYearStartDay,
                    InvoiceRoundingMode = "HALF_UP",
                    InvoiceRoundingDecimalDigits = country.DefaultCurrencyDecimalDigits,
                    IsTaxEnabled = false,
                    PricesIncludeTax = false,
                    CreatedByUserId = ownerUser.Id
                };

                var branch = new Branch
                {
                    SalonId = salon.Id,
                    Code = NormalizeCode(command.BranchCode),
                    Name = command.BranchName.Trim(),
                    Phone = NormalizeOptional(command.BranchPhone),
                    Email = NormalizeEmail(command.BranchEmail),
                    AddressLine1 = NormalizeOptional(command.AddressLine1),
                    AddressLine2 = NormalizeOptional(command.AddressLine2),
                    Locality = NormalizeOptional(command.Locality),
                    AdministrativeArea = NormalizeOptional(command.AdministrativeArea),
                    PostalCode = NormalizeOptional(command.PostalCode),
                    CountryCode = country.CountryCode,
                    TimeZoneId = country.DefaultTimeZoneId,
                    CreatedByUserId = ownerUser.Id
                };
                _dbContext.Branches.Add(branch);
                await _dbContext.SaveChangesAsync(cancellationToken);

                var branchSettings = new BranchSettings
                {
                    BranchId = branch.Id,
                    CreatedByUserId = ownerUser.Id
                };

                var ownerRole = new Role
                {
                    SalonId = salon.Id,
                    Code = "OWNER",
                    Name = "Owner",
                    Description = "Full salon-level access for the business owner.",
                    CreatedByUserId = ownerUser.Id
                };
                _dbContext.Roles.Add(ownerRole);
                await _dbContext.SaveChangesAsync(cancellationToken);

                _dbContext.SalonSettings.Add(salonSettings);
                _dbContext.BranchSettings.Add(branchSettings);'''
    text = text[:start] + replacement + text[end:]

    boundary = text.find("    private static IReadOnlyCollection<Language> ResolveEnabledLanguages")
    if boundary < 0:
        raise RuntimeError("InitialSetupService: helper boundary not found")
    head, tail = text[:boundary], text[boundary:]
    for old, new in (("salonId", "salon.Id"), ("branchId", "branch.Id"),
                     ("ownerUserId", "ownerUser.Id"), ("ownerRoleId", "ownerRole.Id")):
        head = re.sub(rf"\b{old}\b", new, head)
    return head + tail


def migrate_customer_management(text: str) -> str:
    text = required_replace(text, "        var customerId = long.NewGuid();\n", "", "customer id generator")
    text = required_replace(text, "            Id = customerId,\n", "", "customer explicit id")
    text = required_replace(
        text,
        "            Code = GenerateCustomerCode(customerId),",
        "            Code = $\"CUS-PENDING-{scope.UserId}-{DateTime.UtcNow.Ticks}\",",
        "customer pending code",
    )
    text = required_replace(
        text,
        "        _dbContext.Customers.Add(customer);\n        AddAudit(\n",
        "        _dbContext.Customers.Add(customer);\n        await SaveWithWriteHandlingAsync(cancellationToken);\n        customer.Code = GenerateCustomerCode(customer.Id);\n\n        AddAudit(\n",
        "customer identity save",
    )
    start = text.find("    private static string GenerateCustomerCode(long customerId)")
    if start < 0:
        raise RuntimeError("customer code generator not found")
    semi = text.find(";", start)
    if semi < 0:
        raise RuntimeError("customer code generator terminator not found")
    text = text[:start] + '    private static string GenerateCustomerCode(long customerId) => $"CUS-{customerId:D8}";' + text[semi + 1:]
    return text


def migrate_customer_signup(text: str) -> str:
    text = required_replace(
        text,
        "        dbContext.CustomerSignupChallenges.Add(challenge);\n        dbContext.OutboxMessages.Add(new OutboxMessage",
        "        dbContext.CustomerSignupChallenges.Add(challenge);\n        await dbContext.SaveChangesAsync(cancellationToken);\n\n        dbContext.OutboxMessages.Add(new OutboxMessage",
        "signup challenge identity save",
    )
    text = required_replace(text, "        var customerId = long.NewGuid();\n", "", "signup customer generator")
    text = required_replace(text, "            Id = customerId,\n", "", "signup explicit customer id")
    # Generic numeric-format cleanup has already changed :N to the default integer format.
    text = required_replace(
        text,
        "            Code = $\"CUS-{customerId}\"[..24].ToUpperInvariant(),",
        "            Code = $\"CUS-PENDING-{challenge.Id}\",",
        "signup pending customer code",
    )
    text = required_replace(
        text,
        "        };\n        dbContext.Customers.Add(customer);\n        var role = await dbContext.Roles.SingleOrDefaultAsync",
        "        };\n        dbContext.Customers.Add(customer);\n        await dbContext.SaveChangesAsync(cancellationToken);\n        customer.Code = $\"CUS-{customer.Id:D8}\";\n        await dbContext.SaveChangesAsync(cancellationToken);\n\n        var role = await dbContext.Roles.SingleOrDefaultAsync",
        "signup customer identity save",
    )
    text = required_replace(
        text,
        "        if (role.Id == 0) dbContext.Roles.Add(role);\n        if (!role.IsActive)",
        "        if (role.Id == 0)\n        {\n            dbContext.Roles.Add(role);\n            await dbContext.SaveChangesAsync(cancellationToken);\n        }\n        if (!role.IsActive)",
        "signup role identity save",
    )
    text = required_replace(
        text,
        "        dbContext.AppUsers.Add(user);\n        var branches = await dbContext.Branches.AsNoTracking().Where(item =>",
        "        dbContext.AppUsers.Add(user);\n        await dbContext.SaveChangesAsync(cancellationToken);\n\n        var branches = await dbContext.Branches.AsNoTracking().Where(item =>",
        "signup user identity save",
    )
    return text


def migrate_customer_account(text: str) -> str:
    text = required_replace(
        text,
        "        var publicChallengeId = long.NewGuid();",
        "        var publicChallengeId = -Random.Shared.NextInt64(1, long.MaxValue);",
        "password reset fake challenge id",
    )
    text = required_replace(text, "            Id = publicChallengeId,\n", "", "password reset explicit challenge id")
    text = required_replace(
        text,
        "        await dbContext.SaveChangesAsync(cancellationToken);\n        return new(publicChallengeId);\n    }\n\n    public async Task<VerifyCustomerPasswordResetResult>",
        "        await dbContext.SaveChangesAsync(cancellationToken);\n        return new(challenge.Id);\n    }\n\n    public async Task<VerifyCustomerPasswordResetResult>",
        "password reset real challenge id",
    )
    return text


def migrate_file(path: Path, text: str) -> str:
    key = rel(path)
    if key in TECHNICAL_RANDOM_GUID_FILES:
        text = text.replace("Guid.NewGuid()", "__TECH_GUID__")

    text = re.sub(r"\bGuid\b", "long", text)
    text = text.replace("long.Empty", "0")
    text = text.replace("ParseGuidClaim", "ParseLongClaim")
    text = text.replace('.ToString("N")', '.ToString(System.Globalization.CultureInfo.InvariantCulture)')
    text = re.sub(r":N(?=\})", "", text)
    text = text.replace("__TECH_GUID__", "Guid.NewGuid()")

    if key.endswith("FoundationEntities.cs"):
        text = text.replace("public long Id { get; set; } = long.NewGuid();", "public long Id { get; set; }")
    if key.endswith("InitialSetupService.cs"):
        text = migrate_initial_setup(text)
    elif key.endswith("CustomerManagementService.cs"):
        text = migrate_customer_management(text)
    elif key.endswith("CustomerSignupService.cs"):
        text = migrate_customer_signup(text)
    elif key.endswith("CustomerAccountService.cs"):
        text = migrate_customer_account(text)

    if "backend/tests/" in key:
        text = text.replace("long.NewGuid()", "Random.Shared.NextInt64(1, long.MaxValue)")
    if key.endswith("InventoryPurchaseValidators.cs"):
        text = text.replace("long.NewGuid()", "1L")
    if key.endswith("Program.cs"):
        text = text.replace("long.NewGuid()", "long.MaxValue")

    if "long.NewGuid()" in text:
        raise RuntimeError(f"{key}: unhandled entity long.NewGuid() remains")
    return text


def main() -> None:
    changed = 0
    for path in sorted(BACKEND.rglob("*.cs")):
        if MIGRATIONS in path.parents or any(part in {"bin", "obj"} for part in path.parts):
            continue
        original = path.read_text(encoding="utf-8")
        updated = migrate_file(path, original)
        if updated != original:
            path.write_text(updated, encoding="utf-8", newline="\n")
            changed += 1

    if MIGRATIONS.exists():
        for path in MIGRATIONS.glob("*.cs"):
            path.unlink()

    foundation = BACKEND / "src" / "Salon.Domain" / "Entities" / "FoundationEntities.cs"
    if "public long Id { get; set; }" not in foundation.read_text(encoding="utf-8"):
        raise RuntimeError("Entity.Id conversion failed")

    unexpected = []
    for path in sorted(BACKEND.rglob("*.cs")):
        if MIGRATIONS in path.parents or any(part in {"bin", "obj"} for part in path.parts):
            continue
        if re.search(r"\bGuid\b", path.read_text(encoding="utf-8")) and rel(path) not in TECHNICAL_RANDOM_GUID_FILES:
            unexpected.append(rel(path))
    if unexpected:
        raise RuntimeError("Unexpected Guid remains: " + ", ".join(unexpected))

    print(f"Numeric migration rewrote {changed} backend C# files.")


if __name__ == "__main__":
    main()
