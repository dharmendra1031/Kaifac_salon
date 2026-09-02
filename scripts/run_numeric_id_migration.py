#!/usr/bin/env python3
from __future__ import annotations

import re
import migrate_numeric_ids_v3 as migration


def migrate_customer_management(text: str) -> str:
    # migrate_numeric_ids_v3 matches by suffix, so wrappers such as
    # AppointmentAwareCustomerManagementService.cs also reach this function.
    # Only the concrete service owns the customer identity-generation block.
    if 'CreateCustomerAsync' not in text or 'GenerateCustomerCode' not in text:
        return text

    text, count = re.subn(
        r'^\s*var customerId\s*=\s*(?:long|Guid)\.NewGuid\(\);\s*\r?\n',
        '', text, count=1, flags=re.MULTILINE,
    )
    if count != 1:
        candidates = [line for line in text.splitlines() if 'customerId' in line or 'NewGuid' in line]
        raise RuntimeError(f'customer id generator not found; candidates={candidates[:12]!r}')

    text, count = re.subn(r'^\s*Id\s*=\s*customerId,\s*\r?\n', '', text, count=1, flags=re.MULTILINE)
    if count != 1:
        raise RuntimeError('customer explicit id assignment not found')

    text, count = re.subn(
        r'Code\s*=\s*GenerateCustomerCode\(customerId\),',
        'Code = $"CUS-PENDING-{scope.UserId}-{DateTime.UtcNow.Ticks}",',
        text, count=1,
    )
    if count != 1:
        raise RuntimeError('customer code assignment not found')

    marker = '_dbContext.Customers.Add(customer);'
    pos = text.find(marker)
    if pos < 0:
        raise RuntimeError('customer add marker not found')
    insert_at = pos + len(marker)
    text = text[:insert_at] + '\n        await SaveWithWriteHandlingAsync(cancellationToken);\n        customer.Code = GenerateCustomerCode(customer.Id);' + text[insert_at:]

    start = text.find('private static string GenerateCustomerCode(long customerId)')
    if start < 0:
        start = text.find('private static string GenerateCustomerCode(Guid customerId)')
    if start < 0:
        raise RuntimeError('customer code generator declaration not found')
    semi = text.find(';', start)
    if semi < 0:
        raise RuntimeError('customer code generator terminator not found')
    text = text[:start] + 'private static string GenerateCustomerCode(long customerId) => $"CUS-{customerId:D8}"' + text[semi:]
    return text


def migrate_foundation_seeder(text: str) -> str:
    # Foundation records used deterministic GUID PKs. With BIGINT IDENTITY the DB
    # must create these IDs, while the existing upsert still identifies rows by code/key.
    text = re.sub(r'^\s*Id\s*=\s*StableGuid\([^\n]+\),\s*\r?\n', '', text, flags=re.MULTILINE)
    text, count = re.subn(
        r'\n\s*private static long StableGuid\(string scope, string key\)\s*\{.*?\n\s*\}\s*\n',
        '\n', text, count=1, flags=re.DOTALL,
    )
    if count != 1:
        raise RuntimeError('FoundationDataSeeder StableGuid helper was not removed')
    return text


_original_migrate_file = migration.migrate_file

def migrate_file(path, text: str) -> str:
    updated = _original_migrate_file(path, text)
    updated = updated.replace(':guid}', ':long}')
    # Some endpoint namespaces include a sibling named System, so qualify the BCL
    # namespace from the global root to avoid namespace-shadowing compile errors.
    updated = updated.replace('System.Globalization.CultureInfo', 'global::System.Globalization.CultureInfo')
    if path.name == 'FoundationDataSeeder.cs':
        updated = migrate_foundation_seeder(updated)
    return updated


migration.migrate_customer_management = migrate_customer_management
migration.migrate_file = migrate_file
migration.main()
