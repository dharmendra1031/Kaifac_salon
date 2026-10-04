import { readFile, readdir } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import postcss from 'postcss';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const stylesRoot = path.join(root, 'src', 'styles');
const files = (await collectCss(stylesRoot)).sort();
const failures = [];
const selectorOwners = new Map();

for (const file of files) {
  const relative = path.relative(root, file).replaceAll(path.sep, '/');
  const content = await readFile(file, 'utf8');
  const seen = new Set();

  if (content.includes('!important')) failures.push(`${relative} contains !important`);

  postcss.parse(content).walkRules((rule) => {
    const scope = atRuleScope(rule);
    for (const selector of rule.selectors ?? []) {
      const key = `${scope}::${selector.replace(/\s+/g, ' ').trim()}`;
      if (seen.has(key)) failures.push(`${relative} repeats ${selector} in ${scope}`);
      seen.add(key);

      const owners = selectorOwners.get(key) ?? new Set();
      owners.add(relative);
      selectorOwners.set(key, owners);
    }
  });
}

for (const [selector, owners] of selectorOwners) {
  if (owners.size > 1) failures.push(`${selector} is owned by ${[...owners].join(', ')}`);
}

if (failures.length) {
  console.error(`CSS audit failed:\n- ${failures.join('\n- ')}`);
  process.exitCode = 1;
} else {
  console.log(`CSS audit passed: ${files.length} files, no overrides or !important rules.`);
}

function atRuleScope(rule) {
  const parts = [];
  for (let parent = rule.parent; parent?.type !== 'root'; parent = parent.parent) {
    if (parent.type === 'atrule') parts.unshift(`@${parent.name} ${parent.params}`);
  }
  return parts.join(' > ') || 'root';
}

async function collectCss(directory) {
  const files = [];
  for (const entry of await readdir(directory, { withFileTypes: true })) {
    const fullPath = path.join(directory, entry.name);
    if (entry.isDirectory()) files.push(...(await collectCss(fullPath)));
    else if (entry.isFile() && entry.name.endsWith('.css')) files.push(fullPath);
  }
  return files;
}
