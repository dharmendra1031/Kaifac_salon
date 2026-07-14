# Service Packages Review Checklist

## Database

- [ ] Migration is generated only after the latest Service and Customer migrations.
- [ ] Package, item, branch availability and branch service price tables are present.
- [ ] Same-salon composite foreign keys are present.
- [ ] Filtered unique indexes and check constraints match the architecture document.
- [ ] No CustomerPackage, package purchase or usage table is created in this module.

## Backend

- [ ] Release build passes.
- [ ] Package create, edit, detail and status APIs work.
- [ ] Branch price create, edit and status APIs work.
- [ ] Duplicate package codes return 409.
- [ ] Stale versions return 409.
- [ ] Currency precision validation follows salon settings.
- [ ] Overlapping branch prices return 409.
- [ ] Concurrent overlapping branch-price writes cannot both succeed.
- [ ] Salon and branch role scopes are enforced for each target branch.

## Admin

- [ ] Lint passes.
- [ ] Production build passes.
- [ ] English and Arabic package fields render correctly.
- [ ] Dynamic service items can be added/removed.
- [ ] Duplicate service selection is rejected.
- [ ] Branch package price and date windows save correctly.
- [ ] Package operational warnings are accurate.
- [ ] Read-only branches do not show price actions.
- [ ] Branch-scoped users do not see package-master write controls.
- [ ] Mobile layouts and modal scroll locks work.

## Integration boundaries

- [ ] Existing Services and Customers screens still work.
- [ ] No customer package balance or usage is stored yet.
- [ ] Future Customer Benefits/POS modules can reference the package master without changing current primary keys.
