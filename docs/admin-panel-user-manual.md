# Admin Panel User Manual

Last updated: 2026-08-30

Ye manual Kaifac Salon Admin Panel ke actual verified screens par based hai. Screenshots Playwright audit se liye gaye hain aur yahan embed kiye gaye hain, isliye user training, QA handover, aur production onboarding ke liye ye document directly use ho sakta hai.

Screenshots folder:

`../.artifacts/admin-playwright-audit/`

## 1. Admin Panel Ka Purpose

Admin Panel salon business ka back-office control center hai. Yahan se owner/admin services, packages, customers, memberships, staff, inventory, appointments, reports, payroll, commissions, branches, users aur roles manage kar sakte hain.

Admin Panel ka main kaam:

- Salon setup aur master data maintain karna
- Customers, employees aur memberships manage karna
- Inventory, suppliers, purchase orders aur stock transfers control karna
- Appointments aur operational reports monitor karna
- Payroll, attendance aur commission process karna
- User roles aur permissions secure rakhna

## 2. Access Aur Login

Admin Panel use karne ke liye active admin account, correct password, aur required permissions honi chahiye. Login ke baad sidebar me wahi modules dikhte hain jinke permissions current user ke role me enabled hain.

Basic login flow:

1. Admin Panel URL open karein.
2. Email aur password enter karein.
3. Login button press karein.
4. Dashboard load hone ke baad branch, profile aur permissions verify karein.
5. Work complete hone ke baad profile menu se logout karein.

Important:

- Agar menu item missing hai to usually permission missing hoti hai.
- Agar data load nahi ho raha hai to API/backend connection, branch access, ya session expiry check karein.
- Production environment me admin frontend ko valid backend API URL ke saath configure hona chahiye.

## 3. Common Layout Aur Controls

Admin Panel ka layout mostly same rehta hai:

- Left sidebar: modules aur sections
- Top bar: search, language, profile, branch/context controls
- Main area: selected module ka data
- Tabs: ek module ke andar sub-sections
- Table/index view: records list
- Dialog/editor: add/edit forms
- Save bar: unsaved changes ko save/cancel karne ke liye

Common buttons:

- Add/Create: naya record create karta hai
- Edit: existing record update karta hai
- Refresh: latest data reload karta hai
- Activate/Deactivate: record ko usable ya inactive banata hai
- Save: form changes persist karta hai
- Cancel: changes discard karta hai

Common table behavior:

- Desktop par data rows aur columns me dikhte hain.
- Mobile par rows card-style labels ke saath dikh sakti hain.
- Filters aur search ka use large data list me fast lookup ke liye karein.

## 4. Dashboard

Dashboard opening screen hai. Yahan salon ki current business health ka quick overview milta hai.

Use karein:

1. Today sales, appointments, customer activity aur inventory alerts dekhein.
2. Branch/time filter available ho to correct branch/date select karein.
3. Low stock ya pending activity cards par dhyan dein.
4. Operational issue dikhne par related module open karein.

![Dashboard](../.artifacts/admin-playwright-audit/desktop-chromium-01-dashboard.png)

Best practice:

- Day start par Dashboard check karein.
- Low stock, upcoming appointments aur sales trend daily monitor karein.

## 5. Services

Services module salon ke service catalog ko manage karta hai. POS aur appointment booking dono services master data par depend karte hain.

Service manage karne ka flow:

1. Services module open karein.
2. Pehle category create ya select karein.
3. Add Service par click karein.
4. Service name, duration, category, price aur status fill karein.
5. Save karein.
6. Agar service temporarily unavailable hai to deactivate karein, delete nahi.

![Services List](../.artifacts/admin-playwright-audit/desktop-chromium-02-services.png)

![Service Dialog](../.artifacts/admin-playwright-audit/desktop-chromium-30-dialog-service.png)

![Category Dialog](../.artifacts/admin-playwright-audit/desktop-chromium-31-dialog-category.png)

Important rules:

- Active category ke bina service properly visible nahi hogi.
- Duration correct rakhein kyunki appointment slots isi par calculate hote hain.
- Price POS billing aur reports me impact karta hai.

## 6. Service Packages

Packages multiple services ko ek bundle me sell karne ke liye use hote hain.

Package create karne ka flow:

1. Packages module open karein.
2. Add Package par click karein.
3. Package name, included services, validity aur price fill karein.
4. Branch availability configure karein.
5. Save karein.

![Packages List](../.artifacts/admin-playwright-audit/desktop-chromium-03-packages.png)

![Package Branch Prices](../.artifacts/admin-playwright-audit/desktop-chromium-17-packages-branch-prices.png)

![Package Dialog](../.artifacts/admin-playwright-audit/desktop-chromium-32-dialog-package.png)

Best practice:

- Package pricing save karne se pehle branch-wise price verify karein.
- Package me inactive service include karne se booking/POS flow confusing ho sakta hai.

## 7. Customers

Customers module me customer records, contact details, birthdays, status aur membership/subscription link manage hote hain.

Customer add/edit flow:

1. Customers module open karein.
2. Search se existing customer check karein.
3. Add Customer par click karein.
4. Name, phone, email, birthday aur other details fill karein.
5. Save karein.
6. Duplicate customer avoid karne ke liye phone number search zaroor karein.

![Customers List](../.artifacts/admin-playwright-audit/desktop-chromium-04-customers.png)

![Customer Dialog](../.artifacts/admin-playwright-audit/desktop-chromium-33-dialog-customer.png)

Mobile view me customer rows labels ke saath readable format me convert hoti hain.

![Customers Mobile View](../.artifacts/admin-playwright-audit/mobile-chromium-04-customers.png)

Important:

- Inactive customer ko reports aur history ke liye retain karein.
- Birthday filter marketing aur loyalty campaigns ke liye useful hai.

## 8. Membership Plans

Membership Plans recurring ya fixed-benefit customer plans define karte hain.

Plan create karne ka flow:

1. Membership Plans module open karein.
2. Add Plan par click karein.
3. Plan name, price, validity, discount/benefits aur status fill karein.
4. Branch availability check karein.
5. Save karein.

![Membership Plans](../.artifacts/admin-playwright-audit/desktop-chromium-05-membership-plans.png)

![Membership Plan Dialog](../.artifacts/admin-playwright-audit/desktop-chromium-34-dialog-membership-plan.png)

Best practice:

- Plan benefits ko clear rakhein.
- Price aur validity update karne se pehle active subscriptions ka impact samjhein.

## 9. Subscriptions

Subscriptions customer ko membership plan se connect karti hain.

Subscription create karne ka flow:

1. Subscriptions module open karein.
2. Add Subscription par click karein.
3. Customer select karein.
4. Membership plan aur branch select karein.
5. Start/end date ya validity confirm karein.
6. Save karein.

![Subscriptions](../.artifacts/admin-playwright-audit/desktop-chromium-06-subscriptions.png)

![Plan Subscription Link](../.artifacts/admin-playwright-audit/desktop-chromium-18-plans-subscriptions-link.png)

![Subscription Dialog](../.artifacts/admin-playwright-audit/desktop-chromium-35-dialog-subscription.png)

Important:

- Expired subscriptions ko renew karein.
- Wrong customer selection billing aur loyalty mismatch create kar sakta hai.

## 10. Loyalty

Loyalty module customer points aur rewards tracking ke liye hai.

Use karein:

1. Customer search karein.
2. Points balance check karein.
3. Allowed ho to manual adjustment karein.
4. Reason/comment fill karein taaki audit trail clear rahe.

![Loyalty](../.artifacts/admin-playwright-audit/desktop-chromium-07-loyalty.png)

Best practice:

- Manual points adjustment sirf authorized role se karein.
- Har adjustment ka reason maintain karein.

## 11. Employees

Employees module staff master data manage karta hai. Appointments, payroll, attendance aur commissions staff records par depend karte hain.

Employee add/edit flow:

1. Employees module open karein.
2. Add Employee par click karein.
3. Name, contact, branch assignment aur role details fill karein.
4. Services/skills assign karein.
5. Bookable/active status set karein.
6. Save karein.

![Employees](../.artifacts/admin-playwright-audit/desktop-chromium-08-employees.png)

![Employee Editor](../.artifacts/admin-playwright-audit/desktop-chromium-36-editor-employee.png)

Important:

- Bookable employees hi appointment assignment me expected hote hain.
- Branch assignment galat hone par staff correct branch me visible nahi hoga.

## 12. Attendance Aur Time Off

Attendance staff working time track karta hai. Time Off leave requests aur approvals ke liye use hota hai.

Attendance workflow:

1. Attendance module open karein.
2. Date/branch/staff filters set karein.
3. Check-in/check-out records review karein.
4. Missing ya incorrect entries edit/approve karein.
5. Payroll se pehle attendance validate karein.

![Attendance](../.artifacts/admin-playwright-audit/desktop-chromium-09-attendance.png)

![Time Off](../.artifacts/admin-playwright-audit/desktop-chromium-19-attendance-time-off.png)

Best practice:

- Payroll run se pehle attendance anomalies close karein.
- Time off approval status clear rakhein.

## 13. Commissions

Commissions module staff incentive rules aur earnings track karta hai.

Commission workflow:

1. Commission rules review/create karein.
2. Service/product/employee scope define karein.
3. Rate, priority aur active status set karein.
4. Earnings tab me calculated commissions verify karein.
5. Incorrect entry ko reverse/adjust karein if allowed.

![Commissions](../.artifacts/admin-playwright-audit/desktop-chromium-10-commissions.png)

![Commission Earnings](../.artifacts/admin-playwright-audit/desktop-chromium-20-commission-earnings.png)

Important:

- Multiple active rules overlap kar sakte hain, priority carefully set karein.
- Payroll finalization se pehle commission earnings verify karein.

## 14. Payroll

Payroll module staff salary, attendance, commissions aur deductions ka payout process manage karta hai.

Payroll workflow:

1. Payroll module open karein.
2. Correct period select/create karein.
3. Attendance aur commission data verify karein.
4. Payroll calculate/recalculate karein.
5. Salary entries review karein.
6. Approve karein.
7. Payment record karein.

![Payroll](../.artifacts/admin-playwright-audit/desktop-chromium-11-payroll.png)

Best practice:

- Payroll approve karne ke baad changes restricted ho sakte hain.
- Payment status aur payout date accurately maintain karein.

## 15. Products

Products module retail items, barcode, pricing aur inventory sale setup ke liye hai.

Product create/edit flow:

1. Products module open karein.
2. Add Product par click karein.
3. Product name, SKU/barcode, category, price aur cost fill karein.
4. Branch availability configure karein.
5. Save karein.

![Products](../.artifacts/admin-playwright-audit/desktop-chromium-12-products.png)

![Product Editor](../.artifacts/admin-playwright-audit/desktop-chromium-37-editor-product.png)

Important:

- Unique SKU/barcode maintain karein.
- Product price POS billing me directly use hota hai.

## 16. Inventory

Inventory module stock balance, suppliers, purchase orders, goods receipts, transfers aur barcode labels manage karta hai.

Inventory overview:

1. Inventory module open karein.
2. Stock balances check karein.
3. Low stock items identify karein.
4. Suppliers, purchase orders aur receipts manage karein.
5. Branch stock transfers perform karein.

![Inventory](../.artifacts/admin-playwright-audit/desktop-chromium-13-inventory.png)

Mobile inventory view:

![Inventory Mobile View](../.artifacts/admin-playwright-audit/mobile-chromium-13-inventory.png)

### Suppliers

Suppliers tab vendors ko manage karta hai.

![Suppliers](../.artifacts/admin-playwright-audit/desktop-chromium-22-inventory-suppliers.png)

### Purchase Orders

Purchase Orders supplier se stock request karne ke liye use hote hain.

Flow:

1. Purchase Orders tab open karein.
2. New PO create karein.
3. Supplier select karein.
4. Products, quantities aur costs add karein.
5. Submit/approve status manage karein.

![Purchase Orders](../.artifacts/admin-playwright-audit/desktop-chromium-23-inventory-purchase-orders.png)

### Goods Receipts

Goods Receipt received stock ko inventory me add karta hai.

Flow:

1. Goods Receipts tab open karein.
2. PO select karein if applicable.
3. Received quantity enter karein.
4. Cost/expiry/batch info verify karein.
5. Save/post receipt karein.

![Goods Receipts](../.artifacts/admin-playwright-audit/desktop-chromium-24-inventory-goods-receipts.png)

### Transfers

Transfers branch-to-branch stock movement ke liye hote hain.

![Inventory Transfers](../.artifacts/admin-playwright-audit/desktop-chromium-25-inventory-transfers.png)

### Barcode Labels

Barcode Labels products ke printable labels generate karne ke liye use hote hain.

Flow:

1. Barcode Labels tab open karein.
2. Products select karein.
3. Quantity/label settings choose karein.
4. Generate/print labels karein.

![Barcode Labels](../.artifacts/admin-playwright-audit/desktop-chromium-26-inventory-barcode-labels.png)

Important:

- Stock transfer se pehle source branch stock verify karein.
- Goods receipt post karne ke baad inventory quantity update hoti hai.

## 17. Appointments

Appointments module booking calendar aur appointment list manage karta hai.

Appointment create flow:

1. Appointments module open karein.
2. Calendar ya list view me required date select karein.
3. Add Appointment par click karein.
4. Customer select karein ya walk-in details enter karein.
5. Service, staff, branch aur time slot select karein.
6. Status confirm karein.
7. Save karein.

![Appointments Calendar](../.artifacts/admin-playwright-audit/desktop-chromium-14-appointments.png)

![Appointments List](../.artifacts/admin-playwright-audit/desktop-chromium-21-appointments-list.png)

![Appointment Dialog](../.artifacts/admin-playwright-audit/desktop-chromium-38-dialog-appointment.png)

Important:

- Staff availability aur service duration appointment slot calculation me important hai.
- Customer membership/subscription benefits appointment/POS flow me impact kar sakte hain.

## 18. Reports

Reports module management aur finance review ke liye hai.

Use karein:

1. Reports module open karein.
2. Report type select karein.
3. Date range, branch aur filters set karein.
4. Data review karein.
5. Export option available ho to export karein.

![Reports](../.artifacts/admin-playwright-audit/desktop-chromium-15-reports.png)

Best practice:

- Daily sales, appointment performance, inventory movement aur payroll/commission reports regularly review karein.
- Reports read karte waqt selected branch/date range verify karein.

## 19. Administration

Administration module system setup, users, roles, branches aur settings ke liye hai. Ye high-impact area hai, isliye sirf authorized admin ko access dena chahiye.

![Administration Overview](../.artifacts/admin-playwright-audit/desktop-chromium-16-administration.png)

### Users

Users tab me admin/staff login accounts manage hote hain.

Flow:

1. Administration > Users open karein.
2. Add User par click karein.
3. Name, email, role aur branch access assign karein.
4. Active status set karein.
5. Save karein.

![Administration Users](../.artifacts/admin-playwright-audit/desktop-chromium-27-administration-users.png)

Important:

- User ko minimum required permissions hi dein.
- Inactive employees ke login access disable karein.

### Roles And Permissions

Roles tab me permission groups define hote hain.

Flow:

1. Administration > Roles open karein.
2. Role create/edit karein.
3. Module-wise permissions select karein.
4. Save karein.
5. User assignment verify karein.

![Administration Roles](../.artifacts/admin-playwright-audit/desktop-chromium-28-administration-roles.png)

Critical:

- Apne current admin role se important permissions remove karne se lockout risk ho sakta hai.
- POS sale, inventory transfer, payroll approve jaise permissions carefully assign karein.

### Settings

Settings tab salon-level configuration ke liye hai.

Typical settings:

- Salon name and contact
- Branch settings
- Currency and tax behavior
- Languages
- Payment methods
- Appointment and business rules

![Administration Settings](../.artifacts/admin-playwright-audit/desktop-chromium-29-administration-settings.png)

Important:

- Payment methods POS checkout ko affect karte hain.
- Currency/tax settings reports aur billing me directly impact karte hain.

## 20. Daily Operating Workflow

### Day Start

1. Dashboard open karein.
2. Today appointments check karein.
3. Low stock alerts review karein.
4. Staff attendance readiness verify karein.
5. POS branch/register permissions confirm karein if needed.

### During Day

1. New customers add/update karein.
2. Appointments monitor karein.
3. Inventory movement update rakhein.
4. Failed saves ya permission issues immediately resolve karein.

### Day End

1. Reports me daily sales check karein.
2. Attendance records verify karein.
3. Commission earnings review karein.
4. Stock critical items note karein.
5. Next day appointments check karein.

## 21. Setup Order For New Salon Or Branch

Recommended setup order:

1. Administration settings configure karein.
2. Branches setup karein.
3. Roles and permissions create karein.
4. Users create karein.
5. Services and categories create karein.
6. Products and suppliers add karein.
7. Employees create aur branch assign karein.
8. Membership plans/packages setup karein.
9. Inventory opening stock enter karein.
10. Appointments and POS workflow test karein.

## 22. Troubleshooting Guide

### Menu Item Missing

Cause:

- Role permission missing
- Branch access missing
- User inactive

Action:

- Administration > Roles me permission check karein.
- Administration > Users me branch assignment verify karein.

### Data Load Nahi Ho Raha

Cause:

- Session expired
- Backend/API unavailable
- Branch access issue
- Network issue

Action:

- Page refresh karein.
- Logout/login karein.
- Correct environment/backend URL verify karein.
- Admin role permissions check karein.

### Save Button Disabled

Cause:

- Required field missing
- Invalid value
- Permission missing
- Existing record conflict

Action:

- Form required fields fill karein.
- Error message read karein.
- Permission verify karein.

### Table Alignment Ya Data Mismatch

Expected behavior:

- Desktop par table headers aur row cells aligned rahenge.
- Mobile par labels ke saath card-style rows show ho sakti hain.

Action:

- Browser zoom 100% rakhein.
- Page refresh karein.
- Agar issue repeat ho to screenshot ke saath module name, browser, screen size aur steps note karein.

### Service POS Me Visible Nahi

Possible cause:

- Service inactive
- Category inactive
- Branch availability missing
- Staff/service assignment missing

Action:

- Services module me service status check karein.
- Branch availability aur category status verify karein.

### Appointment Slot Available Nahi

Possible cause:

- Staff unavailable
- Service duration overlap
- Staff branch assignment missing
- Time off/attendance conflict

Action:

- Employee availability check karein.
- Appointment date/time aur branch verify karein.

### Inventory Quantity Wrong Lag Rahi Hai

Possible cause:

- Goods receipt pending
- Transfer not completed
- Wrong branch selected
- Manual adjustment missing

Action:

- Inventory movements review karein.
- Goods receipt aur transfer status check karein.

## 23. Security Best Practices

- Har user ka separate login account banayein.
- Password sharing avoid karein.
- Role-based access use karein.
- Payroll, settings, users aur roles permissions limited rakhein.
- Inactive staff/customer records deactivate karein, delete nahi.
- Production environment me localhost API fallback use na karein.
- Admin account se logout zaroor karein on shared systems.

## 24. QA Handover Notes

Admin Panel ke current verified areas:

- Dashboard
- Services
- Packages
- Customers
- Membership Plans
- Subscriptions
- Loyalty
- Employees
- Attendance
- Commissions
- Payroll
- Products
- Inventory
- Appointments
- Reports
- Administration
- Users
- Roles
- Settings

Verified behaviors:

- Desktop, laptop, small PC aur mobile screenshots generated.
- Admin full UI audit passed.
- Table alignment, mobile labels, header/body geometry aur cell overflow checks added.
- Admin production build check passed.

Production handover ke liye recommended final checks:

- Real production backend URL set karein.
- Real admin users and roles verify karein.
- Branch data and POS permissions validate karein.
- Payment methods aur tax/currency settings confirm karein.
- Backup and audit policy confirm karein.

