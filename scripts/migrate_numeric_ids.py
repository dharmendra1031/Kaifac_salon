#!/usr/bin/env python3
from __future__ import annotations

from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
BACKEND = ROOT / "backend"

TECHNICAL_GUID_NEWGUID_FILES = {
    "backend/src/Salon.Api/Authentication/JwtAccessTokenGenerator.cs",
    "backend/src/Salon.Api/Endpoints/Media/MediaEndpoints.cs",
    "backend/src/Salon.Infrastructure/Features/Inventory/InventoryManagementService.cs",
}

def rel(path: Path) -> str:
    return path.relative_to(ROOT).as_posix()

def replace_once(text: str, old: str, new: str, label: str) -> str:
    count = text.count(old)
    if count != 1:
        raise RuntimeError(f"{label}: expected exactly one match, found {count}")
    return text.replace(old, new, 1)

def migrate_initial_setup(text: str) -> str:
    pattern = re.compile(
        r'''                var salonId = long\.NewGuid\(\);\n'''
        r'''                var branchId = long\.NewGuid\(\);\n'''
        r'''                var ownerUserId = long\.NewGuid\(\);\n'''
        r'''                var ownerRoleId = long\.NewGuid\(\);\n\n'''
        r'''                var salon = new global::Salon\.Domain\.Entities\.Salon\n'''
        r'''                \{.*?'''
        r'''                var ownerUser = new AppUser\n'''
        r'''                \{.*?'''
        r'''                \};\n''',
        re.S,
    )
    replacement = '''                var salon = new global::Salon.Domain.Entities.Salon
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
'''
    text, count = pattern.subn(replacement, text, count=1)
    if count != 1:
        raise RuntimeError("InitialSetupService: setup construction block was not found")

    old_adds = '''                _dbContext.Salons.Add(salon);
                _dbContext.SalonSettings.Add(salonSettings);
                _dbContext.Branches.Add(branch);
                _dbContext.BranchSettings.Add(branchSettings);
                _dbContext.Roles.Add(ownerRole);
                _dbContext.AppUsers.Add(ownerUser);
'''
    new_adds = '''                _dbContext.SalonSettings.Add(salonSettings);
                _dbContext.BranchSettings.Add(branchSettings);
'''
    text = replace_once(text, old_adds, new_adds, "InitialSetupService add block")

    replacements = {
        "salonId": "salon.Id",
        "branchId": "branch.Id",
        "ownerUserId": "ownerUser.Id",
        "ownerRoleId": "ownerRole.Id",
    }
    for old, new in replacements.items():
        text = re.sub(rf"\b{old}\b", new, text)

    text = text.replace("long salon.Id,", "long salonId,")
    text = text.replace("long branch.Id,", "long branchId,")
    text = text.replace("long ownerUser.Id)", "long ownerUserId)")

    helper = re.compile(
        r'''    private static IEnumerable<DocumentSequence> CreateDefaultDocumentSequences\(\n'''
        r'''        long salonId,\n'''
        r'''        long branchId,\n'''
        r'''        long ownerUserId\)\n'''
        r'''    \{.*?'''
        r'''    \}\n\n    private static string NormalizeCode''',
        re.S,
    )
    m = helper.search(text)
    if not m:
        raise RuntimeError("InitialSetupService: document sequence helper not found")
    block = m.group(0)
    block = block.replace("SalonId = salon.Id", "SalonId = salonId")
    block = block.replace("BranchId = branch.Id", "BranchId = branchId")
    block = block.replace("ScopeId = branch.Id", "ScopeId = branchId")
    block = block.replace("CreatedByUserId = ownerUser.Id", "CreatedByUserId = ownerUserId")
    text = text[:m.start()] + block + text[m.end():]
    return text

def migrate_customer_management(text: str) -> str:
    old = '''        var customerId = long.NewGuid();
        var customer = new Customer
        {
            Id = customerId,
            SalonId = scope.SalonId,
            Code = GenerateCustomerCode(customerId),'''
    new = '''        var customer = new Customer
        {
            SalonId = scope.SalonId,
            // SQL Server assigns the numeric Id. The temporary code only exists for
            // the first insert and is replaced immediately with the Id-based code.
            Code = $"CUS-PENDING-{scope.UserId}-{DateTime.UtcNow.Ticks}",'''
    if old not in text:
        raise RuntimeError("CustomerManagementService: create customer ID block not found")
    text = text.replace(old, new, 1)

    anchor = '''        _dbContext.Customers.Add(customer);
        AddAudit(
'''
    if anchor not in text:
        raise RuntimeError("CustomerManagementService: create add/audit anchor not found")
    text = text.replace(
        anchor,
        '''        _dbContext.Customers.Add(customer);
        await SaveWithWriteHandlingAsync(cancellationToken);
        customer.Code = GenerateCustomerCode(customer.Id);

        AddAudit(
''',
        1,
    )
    text, n = re.subn(
        r'private static string GenerateCustomerCode\(long customerId\) =>\s*\$"CUS-\{customerId:N\}"\[\.\.24\]\.ToUpperInvariant\(\);',
        'private static string GenerateCustomerCode(long customerId) => $"CUS-{customerId:D8}";',
        text,
        count=1,
    )
    if n != 1:
        raise RuntimeError("CustomerManagementService: GUID code generator not found")
    return text

def migrate_customer_account(text: str) -> str:
    text = replace_once(
        text,
        "        var publicChallengeId = long.NewGuid();",
        "        var publicChallengeId = -(long)RandomNumberGenerator.GetInt32(1, int.MaxValue);",
        "CustomerAccountService fake challenge",
    )
    text = replace_once(text, "            Id = publicChallengeId,\n", "", "CustomerAccountService challenge Id assignment")
    text = replace_once(
        text,
        '''        await dbContext.SaveChangesAsync(cancellationToken);
        return new(publicChallengeId);
    }

    public async Task<VerifyCustomerPasswordResetResult>''',
        '''        await dbContext.SaveChangesAsync(cancellationToken);
        return new(challenge.Id);
    }

    public async Task<VerifyCustomerPasswordResetResult>''',
        "CustomerAccountService real challenge return",
    )
    return text

def migrate_customer_signup(text: str) -> str:
    text = replace_once(
        text,
        '''        dbContext.CustomerSignupChallenges.Add(challenge);
        dbContext.OutboxMessages.Add(new OutboxMessage''',
        '''        dbContext.CustomerSignupChallenges.Add(challenge);
        await dbContext.SaveChangesAsync(cancellationToken);

        dbContext.OutboxMessages.Add(new OutboxMessage''',
        "CustomerSignupService challenge persistence",
    )

    text = replace_once(text, "        var customerId = long.NewGuid();\n", "", "CustomerSignupService customer id")
    text = replace_once(
        text,
        '''        var customer = new Customer
        {
            Id = customerId,
            SalonId = challenge.SalonId,
            Code = $"CUS-{customerId:N}"[..24].ToUpperInvariant(),''',
        '''        var customer = new Customer
        {
            SalonId = challenge.SalonId,
            Code = $"CUS-PENDING-{challenge.Id}",''',
        "CustomerSignupService customer block",
    )
    text = replace_once(
        text,
        '''        };
        dbContext.Customers.Add(customer);
        var role = await dbContext.Roles.SingleOrDefaultAsync''',
        '''        };
        dbContext.Customers.Add(customer);
        await dbContext.SaveChangesAsync(cancellationToken);
        customer.Code = $"CUS-{customer.Id:D8}";
        await dbContext.SaveChangesAsync(cancellationToken);

        var role = await dbContext.Roles.SingleOrDefaultAsync''',
        "CustomerSignupService customer save",
    )
    text = replace_once(
        text,
        '''        if (role.Id == 0) dbContext.Roles.Add(role);
        if (!role.IsActive)''',
        '''        if (role.Id == 0)
        {
            dbContext.Roles.Add(role);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        if (!role.IsActive)''',
        "CustomerSignupService role save",
    )
    text = replace_once(
        text,
        '''        };
        dbContext.AppUsers.Add(user);
        var branches = await dbContext.Branches.AsNoTracking().Where(item =>''',
        '''        };
        dbContext.AppUsers.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        var branches = await dbContext.Branches.AsNoTracking().Where(item =>''',
        "CustomerSignupService user save",
    )
    return text

def migrate_csharp(path: Path, text: str) -> str:
    path_key = rel(path)
    keep_guid_newguid = path_key in TECHNICAL_GUID_NEWGUID_FILES
    if keep_guid_newguid:
        text = text.replace("Guid.NewGuid()", "__KEEP_TECHNICAL_GUID_NEWGUID__")

    text = re.sub(r"\bGuid\b", "long", text)
    text = text.replace("long.Empty", "0")
    text = text.replace("__KEEP_TECHNICAL_GUID_NEWGUID__", "Guid.NewGuid()")

    text = text.replace("ParseGuidClaim", "ParseLongClaim")

    if path_key.endswith("MediaEndpoints.cs"):
        text = text.replace('salonId.ToString("N")', 'salonId.ToString(System.Globalization.CultureInfo.InvariantCulture)')
    if path_key.endswith("LoyaltyManagementService.cs"):
        text = text.replace('subjectId.ToString("N")', 'subjectId.ToString(System.Globalization.CultureInfo.InvariantCulture)')
        text = text.replace('branchId.ToString("N")', 'branchId.ToString(System.Globalization.CultureInfo.InvariantCulture)')
    if path_key.endswith("AdministrationManagementService.cs"):
        text = text.replace(
            '$"{item.RoleId:N}|{item.ScopeType}|{item.BranchId?.ToString("N") ?? string.Empty}"',
            '$"{item.RoleId}|{item.ScopeType}|{item.BranchId?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty}"',
        )

    if path_key.endswith("FoundationEntities.cs"):
        text = text.replace("public long Id { get; set; } = long.NewGuid();", "public long Id { get; set; }")

    if path_key.endswith("InitialSetupService.cs"):
        text = migrate_initial_setup(text)
    elif path_key.endswith("CustomerManagementService.cs"):
        text = migrate_customer_management(text)
    elif path_key.endswith("CustomerAccountService.cs"):
        text = migrate_customer_account(text)
    elif path_key.endswith("CustomerSignupService.cs"):
        text = migrate_customer_signup(text)

    if "backend/tests/" in path_key:
        text = text.replace("long.NewGuid()", "Random.Shared.NextInt64(1, long.MaxValue)")
    if path_key.endswith("InventoryPurchaseValidators.cs"):
        text = text.replace("long.NewGuid()", "1L")
    if path_key.endswith("Program.cs"):
        text = text.replace("long.NewGuid()", "long.MaxValue")

    if "long.NewGuid()" in text:
        raise RuntimeError(f"{path_key}: unhandled entity long.NewGuid() remains")

    return text

def main() -> None:
    changed = 0
    migration_dir = BACKEND / "src" / "Salon.Infrastructure" / "Persistence" / "Migrations"
    for path in sorted(BACKEND.rglob("*.cs")):
        if migration_dir in path.parents:
            continue
        if any(part in {"bin", "obj"} for part in path.parts):
            continue
        original = path.read_text(encoding="utf-8")
        migrated = migrate_csharp(path, original)
        if migrated != original:
            path.write_text(migrated, encoding="utf-8", newline="\n")
            changed += 1

    foundation = BACKEND / "src" / "Salon.Domain" / "Entities" / "FoundationEntities.cs"
    check = foundation.read_text(encoding="utf-8")
    if "public long Id { get; set; }" not in check or "Guid Id" in check:
        raise RuntimeError("Foundation entity Id was not converted to long")

    if migration_dir.exists():
        for path in migration_dir.iterdir():
            if path.is_file() and path.suffix == ".cs":
                path.unlink()

    print(f"Numeric ID migration rewrote {changed} C# files.")
    remaining = []
    for path in sorted(BACKEND.rglob("*.cs")):
        if any(part in {"bin", "obj"} for part in path.parts):
            continue
        if "Persistence/Migrations" in rel(path):
            continue
        text = path.read_text(encoding="utf-8")
        if re.search(r"\bGuid\b", text):
            remaining.append(rel(path))
    allowed = TECHNICAL_GUID_NEWGUID_FILES
    unexpected = [item for item in remaining if item not in allowed]
    if unexpected:
        raise RuntimeError("Unexpected Guid usage remains outside technical randomness: " + ", ".join(unexpected))
    print("Remaining Guid usage is limited to technical token/file/idempotency randomness.")

if __name__ == "__main__":
    main()
