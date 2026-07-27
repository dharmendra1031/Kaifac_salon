import { readFile, readdir, stat } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const adminRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const sourceRoot = path.join(adminRoot, 'src');
const entryFile = path.join(sourceRoot, 'main.tsx');

const cssFiles = await collectCssFiles(sourceRoot);
const failures = [];
const warnings = [];

await auditImports();
await auditFiles();

if (warnings.length > 0) {
  console.warn('\nCSS audit warnings:');
  warnings.forEach((warning) => console.warn(`- ${warning}`));
}

if (failures.length > 0) {
  console.error('\nCSS audit failed:');
  failures.forEach((failure) => console.error(`- ${failure}`));
  process.exitCode = 1;
} else {
  console.log(`CSS audit passed for ${cssFiles.length} files.`);
}

async function auditImports() {
  const entry = await readFile(entryFile, 'utf8');
  const imports = [...entry.matchAll(/import\s+['"](.+?\.css)['"];?/g)].map((match) => match[1]);
  const seen = new Set();

  for (const cssImport of imports) {
    if (seen.has(cssImport)) failures.push(`Duplicate CSS import in src/main.tsx: ${cssImport}`);
    seen.add(cssImport);
  }
}

async function auditFiles() {
  const selectorOwners = new Map();

  for (const file of cssFiles) {
    const relative = path.relative(adminRoot, file).replaceAll(path.sep, '/');
    const content = await readFile(file, 'utf8');
    if (!content.trim()) {
      failures.push(`Empty stylesheet: ${relative}`);
      continue;
    }

    const selectors = extractSelectors(content);
    const seenInFile = new Set();

    for (const selector of selectors) {
      if (seenInFile.has(selector)) failures.push(`Repeated selector in ${relative}: ${selector}`);
      seenInFile.add(selector);

      const owners = selectorOwners.get(selector) ?? [];
      owners.push(relative);
      selectorOwners.set(selector, owners);
    }
  }

  for (const [selector, owners] of selectorOwners) {
    const uniqueOwners = [...new Set(owners)];
    if (uniqueOwners.length < 2) continue;
    if (!isFinalLayerOverlap(uniqueOwners)) continue;
    warnings.push(`Final-layer selector overlap (${selector}): ${uniqueOwners.join(', ')}`);
  }
}

function extractSelectors(content) {
  const withoutComments = content.replace(/\/\*[\s\S]*?\*\//g, '');
  const selectors = [];
  const blockPattern = /([^{}]+)\{/g;
  let match;

  while ((match = blockPattern.exec(withoutComments)) !== null) {
    const raw = match[1].trim();
    if (!raw || raw.startsWith('@')) continue;
    if (/^(from|to|\d+(?:\.\d+)?%)$/.test(raw)) continue;

    for (const selector of raw.split(',')) {
      const normalized = selector.replace(/\s+/g, ' ').trim();
      if (normalized) selectors.push(normalized);
    }
  }

  return selectors;
}

function isFinalLayerOverlap(owners) {
  const finalLayers = [
    'src/styles/admin-theme.css',
    'src/styles/legacy-compat.css',
    'src/styles/sidebar.css',
    'src/features/loyalty/loyalty.css',
    'src/features/services/services.css',
  ];
  return owners.filter((owner) => finalLayers.includes(owner)).length > 1;
}

async function collectCssFiles(directory) {
  const files = [];
  for (const entry of await readdir(directory)) {
    const fullPath = path.join(directory, entry);
    const details = await stat(fullPath);
    if (details.isDirectory()) files.push(...await collectCssFiles(fullPath));
    else if (details.isFile() && fullPath.endsWith('.css')) files.push(fullPath);
  }
  return files.sort();
}