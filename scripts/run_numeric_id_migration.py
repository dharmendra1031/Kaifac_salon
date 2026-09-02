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

    # Avoid depending on whitespace/newline style from the source file.
    text, count = re.subn(
        r'^\s*var customerId\s*=\s*(?:long|Guid)\.NewGuid\(\);\s*\r?\n',
        '',
        text,
        count=1,
        flags=re.MULTILINE,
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
        text,
        count=1,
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


# Keep the original per-file conversion and add route-constraint migration.
# Parameter types becoming long is not enough: ASP.NET route constraints must
# also accept numeric IDs instead of GUIDs.
_original_migrate_file = migration.migrate_file

def migrate_file(path, text: str) -> str:
    updated = _original_migrate_file(path, text)
    return updated.replace(':guid}', ':long}')


migration.migrate_customer_management = migrate_customer_management
migration.migrate_file = migrate_file
migration.main()
