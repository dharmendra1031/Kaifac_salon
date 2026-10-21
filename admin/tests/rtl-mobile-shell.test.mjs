import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';

const responsive = readFileSync(
  new URL('../src/styles/responsive-content.css', import.meta.url), 'utf8',
);
const premium = readFileSync(
  new URL('../src/styles/admin-premium-system.css', import.meta.url), 'utf8',
);
const shell = readFileSync(new URL('../src/app/AdminShell.tsx', import.meta.url), 'utf8');
const arabic = readFileSync(new URL('../../translations/arabic.ts', import.meta.url), 'utf8');
const branding = readFileSync(new URL('../src/core/branding.ts', import.meta.url), 'utf8');

function rule(source, selector) {
  const start = source.lastIndexOf(selector + ' {');
  assert.notEqual(start, -1, `Missing CSS selector: ${selector}`);
  const close = source.indexOf('}', start);
  return source.slice(start, close + 1);
}

test('Arabic mobile drawer is anchored to the RTL right edge and closed offscreen', () => {
  const drawer = rule(responsive, "[dir='rtl'] .sidebar");
  assert.match(drawer, /inset-inline-start:\s*0\s*!important/);
  assert.match(drawer, /inset-inline-end:\s*auto\s*!important/);
  assert.match(drawer, /transform:\s*translateX\(105%\)\s*!important/);

  const closed = rule(responsive, "[dir='rtl'] .sidebar:not(.is-open)");
  assert.match(closed, /visibility:\s*hidden/);
  assert.match(closed, /pointer-events:\s*none/);

  const open = rule(responsive, "[dir='rtl'] .sidebar.is-open");
  assert.match(open, /visibility:\s*visible/);
  assert.match(open, /pointer-events:\s*auto/);
});

test('Arabic mobile dashboard keeps buttons and filter inputs within viewport', () => {
  const actions = rule(premium, "[dir='rtl'] .live-dashboard .page-header__actions");
  assert.match(actions, /flex-direction:\s*column\s*!important/);
  assert.match(actions, /max-width:\s*100%/);

  const filters = rule(premium, "[dir='rtl'] .live-dashboard .admin-filter-bar__controls");
  assert.match(filters, /grid-template-columns:\s*minmax\(0, 1fr\)/);
  assert.match(filters, /width:\s*100%/);
});

test('Mobile account actions remain available for both languages', () => {
  assert.match(premium, /\.admin-topbar__trailing\s*\{\s*display:\s*flex\s*!important/);
});

test('RTL mobile menu wraps salon title and shows full branch identity from DB', () => {
  const brand = rule(premium, "[dir='rtl'] .figma-admin-brand__text strong");
  assert.match(brand, /white-space:\s*normal/);
  assert.match(brand, /overflow-wrap:\s*anywhere/);
  const branch = rule(premium, "[dir='rtl'] .sidebar__branch-full-name");
  assert.match(branch, /display:\s*block/);
  assert.match(branch, /overflow-wrap:\s*anywhere/);
  assert.ok(shell.includes('className="sidebar__branch-full-name" dir="auto"'));
  assert.ok(shell.includes('{currentBranch.name} · {currentBranch.code}'));
  assert.match(shell, /<SelectInput\s+aria-label=\{t\('Current branch'\)\}\s+dir="auto"/);
});

test('Arabic menu labels translate without modifying navigation destinations', () => {
  for (const key of ['Employees', 'Branch Service Prices', 'Salon Admin']) {
    assert.ok(arabic.includes("['" + key + "', '"));
  }
  assert.ok(shell.includes('<span>{t(item.label)}</span>'));
});

test('Unavailable database logo is hidden rather than displaying broken image', () => {
  assert.ok(branding.includes('image.hidden = !logoUrl || changesSource'));
  assert.ok(branding.includes('image.naturalWidth === 0'));
  assert.ok(branding.includes('image.onerror = () => {'));
});
