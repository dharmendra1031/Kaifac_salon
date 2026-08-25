import { readFile, readdir, stat } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import postcss from 'postcss';

const adminRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const sourceRoot = path.join(adminRoot, 'src');
const entryFile = path.join(sourceRoot, 'main.tsx');
const stylesheetEntryFile = path.join(sourceRoot, 'styles', 'app.css');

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
  const directImports = [...entry.matchAll(/import\s+['"](.+?\.css)['"];?/g)].map((match) => match[1]);

  if (directImports.length !== 1 || directImports[0] !== './styles/app.css') {
    failures.push('src/main.tsx must load CSS only through ./styles/app.css.');
  }

  const stylesheetEntry = await readFile(stylesheetEntryFile, 'utf8');
  const imports = [...stylesheetEntry.matchAll(/@import\s+['"](.+?\.css)['"];?/g)].map((match) => match[1]);
  const seen = new Set();

  for (const cssImport of imports) {
    if (seen.has(cssImport)) failures.push(`Duplicate CSS import in src/styles/app.css: ${cssImport}`);
    seen.add(cssImport);

    const target = path.resolve(path.dirname(stylesheetEntryFile), cssImport);
    try {
      const details = await stat(target);
      if (!details.isFile()) failures.push(`CSS import is not a file: ${cssImport}`);
    } catch {
      failures.push(`Missing CSS import in src/styles/app.css: ${cssImport}`);
    }
  }

  const importedFiles = new Set(
    imports.map((cssImport) => path.resolve(path.dirname(stylesheetEntryFile), cssImport)),
  );

  for (const file of cssFiles) {
    if (file === stylesheetEntryFile) continue;
    if (!importedFiles.has(file)) {
      warnings.push(`Stylesheet is not loaded by src/styles/app.css: ${path.relative(adminRoot, file).replaceAll(path.sep, '/')}`);
    }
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

    for (const { selector, scope } of selectors) {
      const scopedSelector = `${scope}::${selector}`;
      if (seenInFile.has(scopedSelector)) warnings.push(`Repeated selector in ${relative} (${scope}): ${selector}`);
      seenInFile.add(scopedSelector);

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
  const selectors = [];
  const root = postcss.parse(content);
  root.walkRules((rule) => {
    const scopeParts = [];
    let parent = rule.parent;
    while (parent && parent.type !== 'root') {
      if (parent.type === 'atrule') scopeParts.unshift(`@${parent.name} ${parent.params}`.trim());
      parent = parent.parent;
    }
    const scope = scopeParts.join(' > ') || 'root';
    for (const selector of rule.selectors ?? []) {
      const normalized = selector.replace(/\s+/g, ' ').trim();
      if (normalized) selectors.push({ selector: normalized, scope });
    }
  });

  return selectors;
}

function isFinalLayerOverlap(owners) {
  const finalLayers = [
    'src/styles/admin-premium-system.css',
    'src/styles/ui-cleanup.css',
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
