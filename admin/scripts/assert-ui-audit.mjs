import { readdir, readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const adminRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const auditRoot = path.resolve(adminRoot, '../.artifacts/admin-playwright-audit');

let filenames;
try {
  filenames = (await readdir(auditRoot)).filter((name) => name.endsWith('-issues.json'));
} catch {
  throw new Error(`Admin UI audit output was not created: ${auditRoot}`);
}

if (filenames.length === 0) {
  throw new Error('Admin full UI audit did not produce any issues.json reports.');
}

const failures = [];
for (const filename of filenames) {
  const report = JSON.parse(await readFile(path.join(auditRoot, filename), 'utf8'));
  const issues = Array.isArray(report.issues) ? report.issues : [];
  const pageErrors = Array.isArray(report.pageErrors) ? report.pageErrors : [];
  if (issues.length > 0 || pageErrors.length > 0) {
    failures.push({ filename, issues, pageErrors });
  }
}

if (failures.length > 0) {
  console.error('Admin UI audit found actionable layout or missing-control defects:');
  console.error(JSON.stringify(failures, null, 2));
  process.exitCode = 1;
} else {
  console.log(`Admin UI audit passed across ${filenames.length} browser reports.`);
}
