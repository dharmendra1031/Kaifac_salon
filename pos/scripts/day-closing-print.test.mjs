import assert from 'node:assert/strict';
import test from 'node:test';
import {
  formatDayClosingDate,
  openDayClosingDatePicker,
  openDayClosingPdf,
} from '../src/features/reports/dayClosingPrint.ts';

test('Day Closing shows business dates as dd-MM-yyyy', () => {
  assert.equal(formatDayClosingDate('2026-11-05'), '05-11-2026');
  assert.equal(formatDayClosingDate('2026-03-09'), '09-03-2026');
});

test('Day Closing calendar action opens the native date picker', () => {
  let opened = 0;
  let focused = 0;
  openDayClosingDatePicker({
    showPicker() {
      opened += 1;
    },
    focus() {
      focused += 1;
    },
  });
  assert.equal(opened, 1);
  assert.equal(focused, 0);
});

test('Day Closing date picker falls back to focus and click when unsupported', () => {
  let focused = 0;
  let clicked = 0;
  openDayClosingDatePicker({
    focus() {
      focused += 1;
    },
    click() {
      clicked += 1;
    },
  });
  openDayClosingDatePicker(null);
  assert.equal(focused, 1);
  assert.equal(clicked, 1);
});

test('Day Closing date picker still focuses input when native picker cannot open', () => {
  let focused = 0;
  openDayClosingDatePicker({
    showPicker() {
      throw new Error('Picker unavailable');
    },
    focus() {
      focused += 1;
    },
    click() {},
  });
  assert.equal(focused, 1);
});

function preview() {
  return {
    closed: false,
    close() {
      this.closed = true;
    },
    location: {
      replace(url) {
        this.url = url;
      },
    },
  };
}

test('Day Closing print sends branch, date, session, format, language and report view to the PDF endpoint', async () => {
  const originalWindow = globalThis.window;
  const originalCreate = URL.createObjectURL;
  const originalRevoke = URL.revokeObjectURL;
  globalThis.window = {
    setTimeout() {
      return 1;
    },
  };
  URL.createObjectURL = () => 'blob:day-closing-test';
  URL.revokeObjectURL = () => {};
  try {
    for (const format of ['a4', '80mm']) {
      const opened = preview();
      let called = false;
      await openDayClosingPdf(
        opened,
        {
          branchId: 107,
          date: '2026-11-02',
          registerSessionId: '42',
          format,
          language: 'ar',
          view: 'details',
        },
        'token',
        async (path, init, token) => {
          const url = new URL(path, 'https://example.test');
          assert.equal(url.pathname, '/api/reports/day-closing/pdf');
          assert.equal(url.searchParams.get('branchId'), '107');
          assert.equal(url.searchParams.get('date'), '2026-11-02');
          assert.equal(url.searchParams.get('registerSessionId'), '42');
          assert.equal(url.searchParams.get('format'), format);
          assert.equal(url.searchParams.get('language'), 'ar');
          assert.equal(url.searchParams.get('view'), 'details');
          assert.equal(init.headers.Accept, 'application/pdf');
          assert.equal(token, 'token');
          called = true;
          return new Blob(['%PDF-test'], { type: 'application/pdf' });
        },
      );
      assert.equal(called, true);
      assert.equal(opened.location.url, 'blob:day-closing-test');
      assert.equal(opened.closed, false);
    }
  } finally {
    globalThis.window = originalWindow;
    URL.createObjectURL = originalCreate;
    URL.revokeObjectURL = originalRevoke;
  }
});

test('Day Closing print closes preview and preserves the server failure', async () => {
  const opened = preview();
  await assert.rejects(
    openDayClosingPdf(
      opened,
      {
        branchId: 1,
        date: '2026-11-02',
        registerSessionId: '',
        format: '80mm',
        language: 'en',
      },
      'token',
      async () => {
        throw new Error('Reports Export permission required.');
      },
    ),
    /Reports Export permission required/,
  );
  assert.equal(opened.closed, true);
});
