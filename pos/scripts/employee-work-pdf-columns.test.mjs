import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';

test('POS Employee Work PDF binds invoice, service, quantity and discount to separate cells', () => {
  const report = readFileSync(
    new URL('../../backend/src/Salon.Api/Reports/PosEmployeeWork.rdlc', import.meta.url),
    'utf8',
  );
  const schema = readFileSync(
    new URL('../../backend/src/Salon.Api/Reports/ReportsDataSet.xsd', import.meta.url),
    'utf8',
  );
  assert.match(report, /<DataSet Name="PosEmployeeWorkRows">/);
  assert.match(schema, /<xs:element name="PosEmployeeWorkRows">/);
  assert.match(schema, /<xs:element name="InvoiceDateTime" type="xs:string"/);
  for (const [cell, field] of [
    ['D_Key', 'InvoiceDateTime'],
    ['D_Invoice', 'InvoiceNo'],
    ['D_Service', 'ServiceName'],
    ['D_Qty', 'Quantity'],
    ['D_Discount', 'Discount'],
  ]) {
    assert.match(
      report,
      new RegExp(`<Textbox Name="${cell}">[\\s\\S]*?<Value>[^<]*Fields!${field}\\.Value`),
      `${field} should be printed in its own report cell`,
    );
  }
  assert.match(report, /<Visibility>\s*<Hidden>=Not Parameters!ShowDetails.Value<\/Hidden>/);
});
