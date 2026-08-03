import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/customer_components.dart';
import '../../../app/customer_theme.dart';
import '../../catalog/domain/customer_catalog.dart';
import '../domain/customer_booking_models.dart';
import 'customer_checkout_pages.dart';

class CustomerStaffSelectionPage extends StatefulWidget {
  const CustomerStaffSelectionPage({
    required this.service,
    required this.catalog,
    super.key,
  });

  final CustomerCatalogService service;
  final CustomerCatalog catalog;

  @override
  State<CustomerStaffSelectionPage> createState() =>
      _CustomerStaffSelectionPageState();
}

class _CustomerStaffSelectionPageState
    extends State<CustomerStaffSelectionPage> {
  static const _staff = <CustomerBookingStaff>[
    CustomerBookingStaff(
      id: 'emma-johnson',
      name: 'Emma Johnson',
      role: 'Senior stylist',
    ),
    CustomerBookingStaff(
      id: 'maya-ali',
      name: 'Maya Ali',
      role: 'Colour specialist',
    ),
    CustomerBookingStaff(
      id: 'liam-harris',
      name: 'Liam Harris',
      role: 'Hair stylist',
    ),
  ];

  String? _selectedStaffId;

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: Text('choose_staff'.tr)),
    body: SafeArea(
      bottom: false,
      child: ListView(
        padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
        children: <Widget>[
          Text(
            'choose_stylist_title'.tr,
            style: Theme.of(context).textTheme.headlineSmall,
          ),
          const SizedBox(height: 6),
          Text(
            'choose_stylist_subtitle'.tr,
            style: Theme.of(
              context,
            ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
          ),
          const SizedBox(height: 20),
          _SelectionCard(
            selected: _selectedStaffId == null,
            onTap: () => setState(() => _selectedStaffId = null),
            leading: const Icon(Icons.auto_awesome_rounded),
            title: 'any_available_stylist'.tr,
            subtitle: 'fastest_available_time'.tr,
          ),
          const SizedBox(height: 20),
          CustomerSectionHeader(title: 'our_stylists'.tr),
          const SizedBox(height: 12),
          ..._staff.map(
            (staff) => Padding(
              padding: const EdgeInsets.only(bottom: 10),
              child: _SelectionCard(
                selected: _selectedStaffId == staff.id,
                onTap: () => setState(() => _selectedStaffId = staff.id),
                leading: CustomerInitialsAvatar(label: staff.name),
                title: staff.name,
                subtitle: staff.role,
              ),
            ),
          ),
        ],
      ),
    ),
    bottomNavigationBar: _BookingBottomAction(
      label: 'continue_action'.tr,
      onPressed:
          () => Get.to<void>(
            () => CustomerDateSelectionPage(
              service: widget.service,
              catalog: widget.catalog,
              staff:
                  _staff
                      .where((staff) => staff.id == _selectedStaffId)
                      .firstOrNull,
            ),
          ),
    ),
  );
}

class CustomerDateSelectionPage extends StatefulWidget {
  const CustomerDateSelectionPage({
    required this.service,
    required this.catalog,
    required this.staff,
    super.key,
  });

  final CustomerCatalogService service;
  final CustomerCatalog catalog;
  final CustomerBookingStaff? staff;

  @override
  State<CustomerDateSelectionPage> createState() =>
      _CustomerDateSelectionPageState();
}

class _CustomerDateSelectionPageState extends State<CustomerDateSelectionPage> {
  late DateTime _selectedDate;

  @override
  void initState() {
    super.initState();
    final today = DateUtils.dateOnly(DateTime.now());
    _selectedDate = today.add(const Duration(days: 1));
  }

  @override
  Widget build(BuildContext context) {
    final today = DateUtils.dateOnly(DateTime.now());
    return Scaffold(
      appBar: AppBar(title: Text('select_date'.tr)),
      body: SafeArea(
        bottom: false,
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
          children: <Widget>[
            Text(
              'select_date_title'.tr,
              style: Theme.of(context).textTheme.headlineSmall,
            ),
            const SizedBox(height: 6),
            Text(
              'select_date_subtitle'.tr,
              style: Theme.of(
                context,
              ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
            ),
            const SizedBox(height: 20),
            Card(
              child: Padding(
                padding: const EdgeInsets.symmetric(vertical: 8),
                child: CalendarDatePicker(
                  initialDate: _selectedDate,
                  firstDate: today,
                  lastDate: today.add(const Duration(days: 90)),
                  onDateChanged: (date) => setState(() => _selectedDate = date),
                ),
              ),
            ),
          ],
        ),
      ),
      bottomNavigationBar: _BookingBottomAction(
        label: 'continue_action'.tr,
        onPressed:
            () => Get.to<void>(
              () => CustomerTimeSelectionPage(
                service: widget.service,
                catalog: widget.catalog,
                staff: widget.staff,
                date: _selectedDate,
              ),
            ),
      ),
    );
  }
}

class CustomerTimeSelectionPage extends StatefulWidget {
  const CustomerTimeSelectionPage({
    required this.service,
    required this.catalog,
    required this.staff,
    required this.date,
    super.key,
  });

  final CustomerCatalogService service;
  final CustomerCatalog catalog;
  final CustomerBookingStaff? staff;
  final DateTime date;

  @override
  State<CustomerTimeSelectionPage> createState() =>
      _CustomerTimeSelectionPageState();
}

class _CustomerTimeSelectionPageState extends State<CustomerTimeSelectionPage> {
  static const _morning = <String>['09:00 AM', '10:00 AM', '11:30 AM'];
  static const _afternoon = <String>['12:30 PM', '02:00 PM', '03:30 PM'];
  static const _evening = <String>['05:00 PM', '06:30 PM', '08:00 PM'];

  String? _selectedTime;

  @override
  Widget build(BuildContext context) {
    final dateLabel = MaterialLocalizations.of(
      context,
    ).formatFullDate(widget.date);
    return Scaffold(
      appBar: AppBar(title: Text('select_time'.tr)),
      body: SafeArea(
        bottom: false,
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
          children: <Widget>[
            Text(
              'select_time_title'.tr,
              style: Theme.of(context).textTheme.headlineSmall,
            ),
            const SizedBox(height: 6),
            Text(
              dateLabel,
              style: Theme.of(
                context,
              ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
            ),
            const SizedBox(height: 24),
            _TimeSection(
              title: 'morning'.tr,
              values: _morning,
              selectedValue: _selectedTime,
              onSelected: _selectTime,
            ),
            const SizedBox(height: 20),
            _TimeSection(
              title: 'afternoon'.tr,
              values: _afternoon,
              selectedValue: _selectedTime,
              onSelected: _selectTime,
            ),
            const SizedBox(height: 20),
            _TimeSection(
              title: 'evening'.tr,
              values: _evening,
              selectedValue: _selectedTime,
              onSelected: _selectTime,
            ),
          ],
        ),
      ),
      bottomNavigationBar: _BookingBottomAction(
        label: 'continue_action'.tr,
        onPressed:
            _selectedTime == null
                ? null
                : () => Get.to<void>(
                  () => CustomerBookingSummaryPage(
                    service: widget.service,
                    catalog: widget.catalog,
                    staff: widget.staff,
                    date: widget.date,
                    time: _selectedTime!,
                  ),
                ),
      ),
    );
  }

  void _selectTime(String value) => setState(() => _selectedTime = value);
}

class _SelectionCard extends StatelessWidget {
  const _SelectionCard({
    required this.selected,
    required this.onTap,
    required this.leading,
    required this.title,
    required this.subtitle,
  });

  final bool selected;
  final VoidCallback onTap;
  final Widget leading;
  final String title;
  final String subtitle;

  @override
  Widget build(BuildContext context) => Material(
    color: selected ? CustomerColors.cream : CustomerColors.surface,
    shape: RoundedRectangleBorder(
      borderRadius: BorderRadius.circular(16),
      side: BorderSide(
        color: selected ? CustomerColors.coffee : CustomerColors.border,
        width: selected ? 1.5 : 1,
      ),
    ),
    child: InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(16),
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Row(
          children: <Widget>[
            SizedBox.square(dimension: 48, child: Center(child: leading)),
            const SizedBox(width: 14),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: <Widget>[
                  Text(title, style: Theme.of(context).textTheme.titleMedium),
                  const SizedBox(height: 3),
                  Text(
                    subtitle,
                    style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: CustomerColors.textMuted,
                    ),
                  ),
                ],
              ),
            ),
            AnimatedContainer(
              duration: const Duration(milliseconds: 160),
              width: 22,
              height: 22,
              padding: const EdgeInsets.all(4),
              decoration: BoxDecoration(
                shape: BoxShape.circle,
                border: Border.all(
                  color:
                      selected ? CustomerColors.coffee : CustomerColors.border,
                  width: selected ? 2 : 1.5,
                ),
              ),
              child: DecoratedBox(
                decoration: BoxDecoration(
                  color: selected ? CustomerColors.coffee : Colors.transparent,
                  shape: BoxShape.circle,
                ),
              ),
            ),
          ],
        ),
      ),
    ),
  );
}

class _TimeSection extends StatelessWidget {
  const _TimeSection({
    required this.title,
    required this.values,
    required this.selectedValue,
    required this.onSelected,
  });

  final String title;
  final List<String> values;
  final String? selectedValue;
  final ValueChanged<String> onSelected;

  @override
  Widget build(BuildContext context) => Column(
    crossAxisAlignment: CrossAxisAlignment.stretch,
    children: <Widget>[
      Text(title, style: Theme.of(context).textTheme.titleMedium),
      const SizedBox(height: 10),
      Wrap(
        spacing: 10,
        runSpacing: 10,
        children: values
            .map(
              (value) => ChoiceChip(
                label: Text(value),
                selected: selectedValue == value,
                onSelected: (_) => onSelected(value),
                showCheckmark: false,
                side: BorderSide(
                  color:
                      selectedValue == value
                          ? CustomerColors.coffee
                          : CustomerColors.border,
                ),
                selectedColor: CustomerColors.cream,
                backgroundColor: CustomerColors.surface,
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(12),
                ),
              ),
            )
            .toList(growable: false),
      ),
    ],
  );
}

class _BookingBottomAction extends StatelessWidget {
  const _BookingBottomAction({required this.label, required this.onPressed});

  final String label;
  final VoidCallback? onPressed;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.fromLTRB(20, 12, 20, 16),
    decoration: const BoxDecoration(
      color: CustomerColors.surface,
      border: Border(top: BorderSide(color: CustomerColors.border)),
    ),
    child: SafeArea(
      top: false,
      child: SizedBox(
        width: double.infinity,
        child: FilledButton(onPressed: onPressed, child: Text(label)),
      ),
    ),
  );
}
