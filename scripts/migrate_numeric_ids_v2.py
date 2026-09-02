#!/usr/bin/env python3
from __future__ import annotations

from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
BACKEND = ROOT / "backend"
MIGRATIONS = BACKEND / "src" / "Salon.Infrastructure" / "Persistence" / "Migrations"

# These Guid.NewGuid() calls are technical randomness, not domain/entity identifiers.
TECHNICAL_RANDOM_GUID_FILES = {
    "backend/src/Salon.Api/Authentication/JwtAccessTokenGenerator.cs",
    "backend/src/Salon.Api/Endpoints/Media/MediaEndpoints.cs",
    "backend/src/Salon.Infrastructure/Features/Inventory/InventoryManagementService.cs",
}


def rel(path: Path) -> str:
    return path.relative_to(ROOT).as_posix()


def replace_once(text: str, old: str, new: str, label: str) -> str:
    if old not in text:
        raise RuntimeError(f"{label}: expected text was not found")
    return text.replace(old, new, 1)


def migrate_initial_setup(text: str) -> str:
    start_marker = "                var salonId = long.NewGuid();\n"
    end_marker = "                _dbContext.AppUsers.Add(ownerUser);\n"
    start = text.find(start_marker)
    end = text.find(end_marker, start)
    if start < 0 or end < 0:
        raise RuntimeError("InitialSetupService: GUID setup block not found")
    end += len(end_marker)

    replacement = '''                // Numeric identity setup is inserted in dependency order so every FK
                // receives a real SQL Server BIGINT ID instead of a temporary zero value.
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
                _dbContext.BranchSettings.Add(branchSettings);
'''
    text = text[:start] + replacement + text[end:]

    # Only replace the local setup variables in InitializeAsync. Helper parameter names below
    # intentionally remain salonId/branchId/ownerUserId.
    helper_start = text.find("    private static IReadOnlyCollection<Language> ResolveEnabledLanguages")
    if helper_start < 0:
        raise RuntimeError("InitialSetupService: helper boundary not found")
    head, tail = text[:helper_start], text[helper_start:]
    for old, new in {
        "salonId": "salon.Id",
        "branchId": "branch.Id",
        "ownerUserId": "ownerUser.Id",
        "ownerRoleId": "ownerRole.Id",
    }.items():
        head = re.sub(rf"\b{old}\b", new, head)
    return head + tail


def migrate_customer_management(text: str) -> str:
    text, count = re.subn(
        r'''\s*var customerId = long\.NewGuid\(\);\n'''
        r'''\s*var customer = new Customer\n'''
        r'''\s*\{\n'''
        r'''\s*Id = customerId,\n'''
        r'''\s*SalonId = scope\.SalonId,\n'''
        r'''\s*Code = GenerateCustomerCode\(customerId\),''',
        '''\n        var customer = new Customer
        {
            SalonId = scope.SalonId,
            // SQL Server assigns Id. Use a short-lived unique code until the first save.
            Code = $"CUS-PENDING-{scope.UserId}-{DateTime.UtcNow.Ticks}",''',
        text,
        count=1,
    )
    if count != 1:
        raise RuntimeError("CustomerManagementService: create block not found")

    text = replace_once(
        text,
        "        _dbContext.Customers.Add(customer);\n        AddAudit(\n",
        "        _dbContext.Customers.Add(customer);\n        await SaveWithWriteHandlingAsync(cancellationToken);\n        customer.Code = GenerateCustomerCode(customer.Id);\n\n        AddAudit(\n",
        "CustomerManagementService first identity save",
    )
    text, count = re.subn(
        r'''private static string GenerateCustomerCode\(long customerId\) =>\s*\n?\s*\$"CUS-\{customerId(?::N)?\}"(?:\[\.\.24\]\.ToUpperInvariant\(\))?;''',
        'private static string GenerateCustomerCode(long customerId) => $"CUS-{customerId:D8}";',
        text,
        count=1,
    )
    if count != 1:
        raise RuntimeError("CustomerManagementService: customer code generator not found")
    return text


def migrate_customer_signup(text: str) -> str:
    # Identity challenge must be saved before its Id is used by the outbox/response.
    text = replace_once(
        text,
        "        dbContext.CustomerSignupChallenges.Add(challenge);\n        dbContext.OutboxMessages.Add(new OutboxMessage\n",
        "        dbContext.CustomerSignupChallenges.Add(challenge);\n        await dbContext.SaveChangesAsync(cancellationToken);\n\n        dbContext.OutboxMessages.Add(new OutboxMessage\n",
        "CustomerSignupService challenge identity save",
    )

    text = text.replace("        var customerId = long.NewGuid();\n", "", 1)
    text, count = re.subn(
        r'''        var customer = new Customer\n        \{\n            Id = customerId,\n            SalonId = challenge\.SalonId,\n            Code = \$"CUS-\{customerId(?::N)?\}"\[\.\.24\]\.ToUpperInvariant\(\),''',
        '''        var customer = new Customer
        {
            SalonId = challenge.SalonId,
            Code = $"CUS-PENDING-{challenge.Id}",''',
        text,
        count=1,
    )
    if count != 1:
        raise RuntimeError("CustomerSignupService: customer identity block not found")

    text = replace_once(
        text,
        "        };\n        dbContext.Customers.Add(customer);\n        var role = await dbContext.Roles.SingleOrDefaultAsync",
        "        };\n        dbContext.Customers.Add(customer);\n        await dbContext.SaveChangesAsync(cancellationToken);\n        customer.Code = $\"CUS-{customer.Id:D8}\";\n        await dbContext.SaveChangesAsync(cancellationToken);\n\n        var role = await dbContext.Roles.SingleOrDefaultAsync",
        "CustomerSignupService customer identity save",
    )
    text = replace_once(
        text,
        "        if (role.Id == 0) dbContext.Roles.Add(role);\n        if (!role.IsActive)",
        "        if (role.Id == 0)\n        {\n            dbContext.Roles.Add(role);\n            await dbContext.SaveChangesAsync(cancellationToken);\n        }\n        if (!role.IsActive)",
        "CustomerSignupService role identity save",
    )
    text = replace_once(
        text,
        "        };\n        dbContext.AppUsers.Add(user);\n        var branches = await dbContext.Branches.AsNoTracking().Where(item =>",
        "        };\n        dbContext.AppUsers.Add(user);\n        await dbContext.SaveChangesAsync(cancellationToken);\n\n        var branches = await dbContext.Branches.AsNoTracking().Where(item =>",
        "CustomerSignupService user identity save",
    )
    return text


def migrate_customer_account(text: str) -> str:
    # Fake negative IDs preserve account-enumeration protection while real challenge rows
    # use positive SQL Server identity values.
    text = text.replace(
        "        var publicChallengeId = long.NewGuid();",
        "        var publicChallengeId = -Random.Shared.NextInt64(1, long.MaxValue);",
        1,
    )
    text = text.replace("            Id = publicChallengeId,\n", "", 1)
    text = replace_once(
        text,
        "        await dbContext.SaveChangesAsync(cancellationToken);\n        return new(publicChallengeId);\n    }\n\n    public async Task<VerifyCustomerPasswordResetResult>",
        "        await dbContext.SaveChangesAsync(cancellationToken);\n        return new(challenge.Id);\n    }\n\n    public async Task<VerifyCustomerPasswordResetResult>",
        "CustomerAccountService real challenge id",
    )
    return text


def migrate_file(path: Path, text: str) -> str:
    key = rel(path)

    # Preserve only explicitly technical random GUID generation.
    if key in TECHNICAL_RANDOM_GUID_FILES:
        text = text.replace("Guid.NewGuid()", "__TECHNICAL_RANDOM_GUID__")

    # Domain/entity identifiers become C# long, which maps to SQL Server BIGINT.
    text = re.sub(r"\bGuid\b", "long", text)
    text = text.replace("long.Empty", "0")
    text = text.replace("ParseGuidClaim", "ParseLongClaim")

    # GUID N-format was previously used to make identifier strings compact. Numeric IDs
    # should use their ordinary invariant integer representation.
    text = text.replace('.ToString("N")', '.ToString(System.Globalization.CultureInfo.InvariantCulture)')
    text = re.sub(r":N(?=\})", "", text)

    text = text.replace("__TECHNICAL_RANDOM_GUID__", "Guid.NewGuid()")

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
        raise RuntimeError(f"{key}: unhandled entity ID generator remains")
    return text


def main() -> None:
    changed = 0
    for path in sorted(BACKEND.rglob("*.cs")):
        if MIGRATIONS in path.parents or any(p in {"bin", "obj"} for p in path.parts):
            continue
        original = path.read_text(encoding="utf-8")
        updated = migrate_file(path, original)
        if updated != original:
            path.write_text(updated, encoding="utf-8", newline="\n")
            changed += 1

    # Existing GUID migrations belong to the discarded development DB schema.
    if MIGRATIONS.exists():
        for path in MIGRATIONS.glob("*.cs"):
            path.unlink()

    foundation = BACKEND / "src" / "Salon.Domain" / "Entities" / "FoundationEntities.cs"
    foundation_text = foundation.read_text(encoding="utf-8")
    if "public long Id { get; set; }" not in foundation_text:
        raise RuntimeError("Base Entity.Id was not converted to long")

    # Remaining Guid is permitted only for technical random tokens/file names.
    unexpected = []
    for path in sorted(BACKEND.rglob("*.cs")):
        if MIGRATIONS in path.parents or any(p in {"bin", "obj"} for p in path.parts):
            continue
        text = path.read_text(encoding="utf-8")
        if re.search(r"\bGuid\b", text) and rel(path) not in TECHNICAL_RANDOM_GUID_FILES:
            unexpected.append(rel(path))
    if unexpected:
        raise RuntimeError("Unexpected Guid usage remains: " + ", ".join(unexpected))

    print(f"Rewrote {changed} backend C# files to numeric IDs.")
    print("Entity identifiers are long; remaining GUID usage is technical randomness only.")


if __name__ == "__main__":
    main()
