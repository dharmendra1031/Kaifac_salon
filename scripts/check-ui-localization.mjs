import { readdir, readFile } from 'node:fs/promises';
import { dirname, extname, join, relative, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import process from 'node:process';

// Script ko repo root se ya admin/pos working-directory se dono jagah same tarah chalna chahiye.
const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const sourceRoots = ['admin/src', 'pos/src'];
const allowedLocalizationFiles = new Set([
  'admin/src/app/appointmentTranslations.ts',
  'admin/src/app/arabicAdministrationApiMessages.ts',
  'admin/src/app/arabicPhase2Translations.ts',
  'admin/src/app/arabicPhase3Translations.ts',
  'admin/src/app/arabicPhase4Translations.ts',
  'admin/src/app/arabicTranslations.ts',
  'admin/src/app/arabicTranslationsRecent.ts',
  'admin/src/app/arabicTranslationsRuntime.ts',
  'admin/src/app/arabicTranslationsSupplement.ts',
  'admin/src/app/dashboardTranslations.ts',
  'admin/src/app/hindiTranslations.ts',
  'admin/src/app/hindiTranslationsRecent.ts',
  'admin/src/app/settingsTranslations.ts',
  'admin/src/app/translations.ts',
  'pos/src/core/translations.ts',
  'pos/src/core/featureTranslations.ts',
  'pos/src/core/checkoutTranslations.ts',
]);

// Database/data-entry examples may legitimately contain Arabic script, so raw Unicode is not a localization violation.
// What we block is translated UI copy living in a feature dictionary or a literal locale ternary.
const directLocaleLiteral = /(?:locale|language)\s*===\s*['"](?:ar|hi|en)['"]\s*\?\s*['"][^'"]+['"]/u;
const reverseDirectLocaleLiteral = /['"][^'"]+['"]\s*:\s*(?:locale|language)\s*===\s*['"](?:ar|hi|en)['"]/u;
const localBilingualDictionary = /\ben\s*:\s*\{[\s\S]{0,16000}?\bar\s*:\s*\{/u;
const localArabicFirstDictionary = /\bar\s*:\s*\{[\s\S]{0,16000}?\ben\s*:\s*\{/u;

const failures = [];

for (const sourceRoot of sourceRoots) {
  for (const file of await walk(join(root, sourceRoot))) {
    const repoPath = relative(root, file).replaceAll('\\', '/');
    if (allowedLocalizationFiles.has(repoPath)) continue;
    if (!['.ts', '.tsx'].includes(extname(file))) continue;

    const source = await readFile(file, 'utf8');
    if (directLocaleLiteral.test(source) || reverseDirectLocaleLiteral.test(source)) {
      failures.push(`${repoPath}: direct locale text ternary found; use the central locale dictionary`);
    }
    if (localBilingualDictionary.test(source) || localArabicFirstDictionary.test(source)) {
      failures.push(`${repoPath}: local en/ar dictionary found; move it to the central locale layer`);
    }
  }
}

if (failures.length > 0) {
  console.error('Localization boundary check failed:\n');
  failures.forEach((failure) => console.error(`- ${failure}`));
  process.exitCode = 1;
} else {
  console.log('Localization boundary check passed. Feature files do not own translated UI dictionaries.');
}

async function walk(directory) {
  const entries = await readdir(directory, { withFileTypes: true });
  const files = [];
  for (const entry of entries) {
    const path = join(directory, entry.name);
    if (entry.isDirectory()) files.push(...await walk(path));
    else files.push(path);
  }
  return files;
}
