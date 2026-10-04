import assert from 'node:assert/strict';
import test from 'node:test';
import { loadAllAppointmentPages } from '../src/features/appointments/loadAllAppointmentPages.ts';

test('calendar collects every appointment page for the selected date range', async () => {
  const requested = [];
  const items = await loadAllAppointmentPages(async (page) => {
    requested.push(page);
    return {
      page,
      pageSize: 2,
      totalCount: 3,
      totalPages: 2,
      items: page === 1 ? [{ id: 1 }, { id: 2 }] : [{ id: 3 }],
    };
  });
  assert.deepEqual(requested, [1, 2]);
  assert.deepEqual(items.map((item) => item.id), [1, 2, 3]);
});

test('calendar rejects a missing page instead of showing false empty dates', async () => {
  await assert.rejects(
    loadAllAppointmentPages(async (page) => ({
      page: page === 2 ? 1 : page,
      pageSize: 2,
      totalCount: 3,
      totalPages: 2,
      items: page === 1 ? [{ id: 1 }, { id: 2 }] : [{ id: 3 }],
    })),
    /page/i,
  );
});
