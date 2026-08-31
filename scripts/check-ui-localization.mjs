import { readdir, readFile } from 'node:fs/promises';
import { extname, join, relative } from 'node:path';
import process from 'node:process';

const root = process.cwd();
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

const translatedScript = /[\u0600-\u06ff\u0750-\u077f\u08a0-\u08ff\u0900-\u097f]/u;
const directLocaleLiteral = /locale\s*===\s*['"](?:ar|hi)['"]\s*\?\s*['"][^'"]+['"]/u;
const localBilingualDictionary = /\ben\s*:\s*\{[\s\S]{0,12000}?\bar\s*:\s*\{/u;

const failures = [];

for (const sourceRoot of sourceRoots) {
  for (const file of await walk(join(root, sourceRoot))) {
    const repoPath = relative(root, file).replaceAll('\\', '/');
    if (allowedLocalizationFiles.has(repoPath)) continue;
    if (!['.ts', '.tsx'].includes(extname(file))) continue;

    const source = await readFile(file, 'utf8');
    if (translatedScript.test(source)) {
      failures.push(`${repoPath}: translated Arabic/Hindi text must live in a locale file`);
    }
    if (directLocaleLiteral.test(source)) {
      failures.push(`${repoPath}: direct locale text ternary found; use the locale dictionary`);
    }
    if (localBilingualDictionary.test(source)) {
      failures.push(`${repoPath}: local en/ar dictionary found; move it to the central locale layer`);
    }
  }
}

if (failures.length > 0) {
  console.error('Localization boundary check failed:\n');
  failures.forEach((failure) => console.error(`- ${failure}`));
  process.exitCode = 1;
} else {
  console.log('Localization boundary check passed. UI translations stay in locale files.');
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
