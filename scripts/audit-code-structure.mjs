import { readdirSync, readFileSync, statSync } from 'node:fs';
import { extname, join, relative } from 'node:path';
import { fileURLToPath } from 'node:url';

const repositoryRoot = fileURLToPath(new URL('../', import.meta.url));
const policies = [
  // The report service was split from one 8,647-line file into bounded partials.
  // Keep the updated file-count baseline strict for future backend changes.
  { root: 'backend/src', extensions: new Set(['.cs']), largeFileLimit: 44, maximumLines: 1410 },
  // Current audited baseline. This remains a non-regression budget: adding another
  // large file fails the gate while existing screens are split incrementally.
  { root: 'admin/src', extensions: new Set(['.ts', '.tsx', '.css']), largeFileLimit: 46, maximumLines: 1900 },
  { root: 'pos/src', extensions: new Set(['.ts', '.tsx', '.css']), largeFileLimit: 8, maximumLines: 1800 },
];

const failures = [];

for (const policy of policies) {
  const files = walk(join(repositoryRoot, policy.root))
    .filter((file) => policy.extensions.has(extname(file)))
    .filter((file) => !file.includes(`${join('Persistence', 'Migrations')}`));
  const results = files.map((file) => ({ file, lines: lineCount(file) }));
  const largeFiles = results.filter(({ lines }) => lines > 400);
  const oversized = results.filter(({ lines }) => lines > policy.maximumLines);

  if (largeFiles.length > policy.largeFileLimit) {
    failures.push(
      `${policy.root} has ${largeFiles.length} files over 400 lines; budget is ${policy.largeFileLimit}.`,
    );
  }
  for (const item of oversized) {
    failures.push(`${display(item.file)} has ${item.lines} lines; maximum is ${policy.maximumLines}.`);
  }

  console.log(
    `${policy.root}: ${files.length} files, ${largeFiles.length}/${policy.largeFileLimit} over 400 lines`,
  );
}

const frontendFiles = ['admin/src', 'pos/src'].flatMap((root) =>
  walk(join(repositoryRoot, root))
    .filter((file) => ['.ts', '.tsx'].includes(extname(file))),
);
const unsafeAnyPattern = /(?:\:\s*any\b|<any>|\bas\s+any\b)/g;
for (const file of frontendFiles) {
  const matches = readFileSync(file, 'utf8').match(unsafeAnyPattern) ?? [];
  if (matches.length) failures.push(`${display(file)} contains ${matches.length} explicit any usage(s).`);
}

const removedBackendPaths = [
  'backend/src/Salon.Infrastructure/Features/Employees/GuardedEmployeeManagementService.cs',
];
for (const path of removedBackendPaths) {
  if (statExists(join(repositoryRoot, path))) {
    failures.push(`${path} is a removed wrapper and must not be recreated.`);
  }
}

const removedPosCompatibilityPaths = [
  'pos/src/core/apiClient.ts',
  'pos/src/core/posEvents.ts',
  'pos/src/features/checkout/PosCheckout.tsx',
  'pos/src/features/invoices/InvoiceManagement.tsx',
  'pos/src/features/tools/posToolsTypes.ts',
  'pos/src/features/checkout/checkoutUtils.ts',
  'pos/src/features/sale/PosFullStateBridge.tsx',
];
for (const path of removedPosCompatibilityPaths) {
  if (statExists(join(repositoryRoot, path))) {
    failures.push(`${path} is a removed compatibility boundary and must not be recreated.`);
  }
}

const forbiddenPosSourcePatterns = [
  { pattern: /core\/apiClient/, reason: 'use shared/api/apiClient directly' },
  { pattern: /OPEN_POS_TOOLS_EVENT|SALON:pos:open-tools/, reason: 'use typed shell commands' },
  { pattern: /POS_ADD_ITEM_EVENT|SALON:pos:add-item/, reason: 'call the sale context action directly' },
  { pattern: /POS_DRAFT_CHANGED_EVENT|SALON:pos:draft-changed/, reason: 'read the sale context directly' },
  { pattern: /window\.location\.reload\s*\(/, reason: 'restore feature state through typed React actions' },
  { pattern: /querySelector[^\n]*invoice-history-launcher/, reason: 'use the shell invoice command' },
  { pattern: /checkout\/checkoutUtils/, reason: 'use the owning shared or feature utility' },
];
for (const file of frontendFiles.filter((path) => display(path).startsWith('pos/'))) {
  const source = readFileSync(file, 'utf8');
  for (const rule of forbiddenPosSourcePatterns) {
    if (rule.pattern.test(source)) failures.push(`${display(file)}: ${rule.reason}.`);
  }

  const path = display(file);
  if (
    path.startsWith('pos/src/features/') &&
    !path.startsWith('pos/src/features/checkout/') &&
    /checkout\/checkoutTypes/.test(source)
  ) {
    failures.push(`${path}: move the contract to its owning feature or shared/types.`);
  }
}

if (failures.length) {
  console.error('\nCode structure audit failed:');
  failures.forEach((failure) => console.error(`- ${failure}`));
  process.exit(1);
}

console.log('Code structure audit passed.');

function walk(directory) {
  return readdirSync(directory).flatMap((entry) => {
    const path = join(directory, entry);
    return statSync(path).isDirectory() ? walk(path) : [path];
  });
}

function lineCount(file) {
  const content = readFileSync(file, 'utf8');
  return content ? content.split(/\r?\n/).length : 0;
}

function statExists(path) {
  try {
    statSync(path);
    return true;
  } catch {
    return false;
  }
}

function display(file) {
  return relative(repositoryRoot, file).replaceAll('\\', '/');
}
