import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:salon_app_core/salon_app_core.dart';

import '../../../app/customer_components.dart';
import '../../../app/customer_theme.dart';
import '../../catalog/domain/customer_catalog.dart';
import '../data/customer_booking_repository.dart';
import '../domain/customer_booking_models.dart';
import 'customer_checkout_pages.dart';

class CustomerStaffSelectionPage extends StatefulWidget {
  const CustomerStaffSelectionPage({
    required this.service,
    required this.catalog,
    this.staffOverride,
    this.slotsOverride,
    super.key,
  });

  final CustomerCatalogService service;
  final CustomerCatalog catalog;
  final List<CustomerBookingStaff>? staffOverride;
  final List<CustomerBookingSlot>? slotsOverride;

  @override
  State<CustomerStaffSelectionPage> createState() =>
      _CustomerStaffSelectionPageState();
}

class _CustomerStaffSelectionPageState
    extends State<CustomerStaffSelectionPage> {
  late Future<CustomerBookingOptions> _staffFuture;
  List<CustomerBookingStaff> _staff = const <CustomerBookingStaff>[];
  CustomerBookingPolicy _policy = const CustomerBookingPolicy();
  String? _selectedStaffId;
  bool _hasAutoAdvanced = false;
  bool _hasAppliedPolicy = false;

  @override
  void initState() {
    super.initState();
    _staffFuture = _loadStaff();
  }

  Future<CustomerBookingOptions> _loadStaff() =>
      widget.staffOverride != null
          ? Future<CustomerBookingOptions>.value(
            CustomerBookingOptions(
              policy: const CustomerBookingPolicy(),
              staff: widget.staffOverride!,
            ),
          )
          : Get.isRegistered<CustomerBookingRepository>()
          ? Get.find<CustomerBookingRepository>().loadOptions(
            branchId: widget.catalog.selectedBranchId,
            serviceId: widget.service.id,
          )
          : Future<CustomerBookingOptions>.value(
            const CustomerBookingOptions(
              policy: CustomerBookingPolicy(),
              staff: <CustomerBookingStaff>[],
            ),
          );

  void _retryStaff() => setState(() => _staffFuture = _loadStaff());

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
          const _BookingProgress(currentStep: 1),
          const SizedBox(height: 20),
          FutureBuilder<CustomerBookingOptions>(
            future: _staffFuture,
            builder: (context, snapshot) {
              if (snapshot.connectionState != ConnectionState.done) {
                return const CustomerLoadingState(
                  label: 'Finding available professionals…',
                );
              }
              if (snapshot.hasError) {
                return CustomerErrorState(
                  title: "We couldn't load the team",
                  message:
                      'You can continue with any professional, or try loading the team again.',
                  onRetry: _retryStaff,
                );
              }
              final options =
                  snapshot.data ??
                  const CustomerBookingOptions(
                    policy: CustomerBookingPolicy(),
                    staff: <CustomerBookingStaff>[],
                  );
              _policy = options.policy;
              _staff = options.staff;
              if (!_hasAppliedPolicy) {
                _hasAppliedPolicy = true;
                WidgetsBinding.instance.addPostFrameCallback((_) {
                  if (mounted) setState(() {});
                });
              }
              if (!_policy.onlineBookingEnabled) {
                return CustomerErrorState(
                  title: 'Online booking unavailable',
                  message:
                      'This salon is not accepting online bookings right now.',
                  onRetry: Get.back<void>,
                  retryLabel: 'Go back',
                );
              }
              if (_policy.hidesStaff && !_hasAutoAdvanced) {
                _hasAutoAdvanced = true;
                WidgetsBinding.instance.addPostFrameCallback((_) {
                  if (!mounted) return;
                  Get.off<void>(
                    () => CustomerDateSelectionPage(
                      service: widget.service,
                      catalog: widget.catalog,
                      staff: null,
                      policy: _policy,
                      slotsOverride: widget.slotsOverride,
                    ),
                  );
                });
                return const CustomerLoadingState(
                  label: 'Preparing available dates…',
                );
              }
              return Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: <Widget>[
                  if (_policy.allowsAnyStaffChoice) ...<Widget>[
                    _SelectionCard(
                      selected: _selectedStaffId == null,
                      onTap: () => setState(() => _selectedStaffId = null),
                      leading: const Icon(Icons.auto_awesome_rounded),
                      title: 'any_available_stylist'.tr,
                      subtitle: 'fastest_available_time'.tr,
                    ),
                    const SizedBox(height: 20),
                  ],
                  if (!_policy.hidesStaff) ...<Widget>[
                    CustomerSectionHeader(title: 'our_stylists'.tr),
                    const SizedBox(height: 12),
                  ],
                  if (_staff.isEmpty && !_policy.hidesStaff)
                    const CustomerEmptyState(
                      icon: Icons.people_outline_rounded,
                      title: 'No specific professionals listed',
                      message:
                          'Continue with Any available professional to get the earliest suitable time.',
                    ),
                  if (_staff.isNotEmpty && !_policy.hidesStaff)
                    ..._staff.map(
                      (staff) => Padding(
                        padding: const EdgeInsets.only(bottom: 10),
                        child: _SelectionCard(
                          selected: _selectedStaffId == staff.id,
                          onTap:
                              () => setState(() => _selectedStaffId = staff.id),
                          leading: CustomerInitialsAvatar(label: staff.name),
                          title: staff.name,
                          subtitle: staff.role,
                        ),
                      ),
                    ),
                ],
              );
            },
          ),
        ],
      ),
    ),
    bottomNavigationBar: _BookingBottomAction(
      label: 'continue_action'.tr,
      onPressed:
          !_hasAppliedPolicy ||
                  ((_policy.requiresStaff || !_policy.allowAnyEmployee) &&
                      _selectedStaffId == null)
              ? null
              : () => Get.to<void>(
                () => CustomerDateSelectionPage(
                  service: widget.service,
                  catalog: widget.catalog,
                  staff:
                      _staff
                          .where((staff) => staff.id == _selectedStaffId)
                          .firstOrNull,
                  policy: _policy,
                  slotsOverride: widget.slotsOverride,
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
    this.policy = const CustomerBookingPolicy(),
    this.slotsOverride,
    super.key,
  });

  final CustomerCatalogService service;
  final CustomerCatalog catalog;
  final CustomerBookingStaff? staff;
  final CustomerBookingPolicy policy;
  final List<CustomerBookingSlot>? slotsOverride;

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
            const _BookingProgress(currentStep: 2),
            const SizedBox(height: 16),
            _BookingContextCard(
              serviceName: widget.service.nameEnglish,
              staffName: widget.staff?.name ?? 'Any available professional',
            ),
            const SizedBox(height: 20),
            Card(
              child: Padding(
                padding: const EdgeInsets.symmetric(vertical: 8),
                child: CalendarDatePicker(
                  initialDate: _selectedDate,
                  firstDate: today,
                  lastDate: today.add(
                    Duration(days: widget.policy.maximumAdvanceDays),
                  ),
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
                policy: widget.policy,
                date: _selectedDate,
                slotsOverride: widget.slotsOverride,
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
    this.policy = const CustomerBookingPolicy(),
    this.slotsOverride,
    super.key,
  });

  final CustomerCatalogService service;
  final CustomerCatalog catalog;
  final CustomerBookingStaff? staff;
  final DateTime date;
  final CustomerBookingPolicy policy;
  final List<CustomerBookingSlot>? slotsOverride;

  @override
  State<CustomerTimeSelectionPage> createState() =>
      _CustomerTimeSelectionPageState();
}

class _CustomerTimeSelectionPageState extends State<CustomerTimeSelectionPage> {
  late Future<List<CustomerBookingSlot>> _slotsFuture;
  String? _selectedTime;
  CustomerBookingSlot? _selectedSlot;

  @override
  void initState() {
    super.initState();
    _slotsFuture = _loadSlots();
  }

  Future<List<CustomerBookingSlot>> _loadSlots() =>
      widget.slotsOverride != null
          ? Future<List<CustomerBookingSlot>>.value(widget.slotsOverride)
          : Get.isRegistered<CustomerBookingRepository>()
          ? Get.find<CustomerBookingRepository>().loadSlots(
            branchId: widget.catalog.selectedBranchId,
            from: widget.date,
            to: widget.date,
            selection: CustomerBookingSelection(
              serviceId: widget.service.id,
              preferredEmployeeId: widget.staff?.id,
            ),
          )
          : Future<List<CustomerBookingSlot>>.value(
            const <CustomerBookingSlot>[],
          );

  void _retrySlots() => setState(() => _slotsFuture = _loadSlots());

  @override
  Widget build(BuildContext context) {
    final dateLabel = formatDisplayDate(widget.date);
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
            const _BookingProgress(currentStep: 3),
            const SizedBox(height: 16),
            _BookingContextCard(
              serviceName: widget.service.nameEnglish,
              staffName: widget.staff?.name ?? 'Any available professional',
            ),
            const SizedBox(height: 20),
            FutureBuilder<List<CustomerBookingSlot>>(
              future: _slotsFuture,
              builder: (context, snapshot) {
                if (snapshot.connectionState != ConnectionState.done) {
                  return const CustomerLoadingState(
                    label: 'Checking available times…',
                  );
                }
                if (snapshot.hasError) {
                  return CustomerErrorState(
                    title: "We couldn't load available times",
                    message:
                        'Check your connection and try again. Your service and professional selections are safe.',
                    onRetry: _retrySlots,
                  );
                }
                final slots = snapshot.data ?? const <CustomerBookingSlot>[];
                final values = slots
                    .map((slot) => slot.startTime)
                    .toSet()
                    .toList(growable: false);
                if (values.isEmpty) {
                  return CustomerEmptyState(
                    icon: Icons.event_busy_outlined,
                    title: 'no_slots_title'.tr,
                    message:
                        'No times are available on this date. Choose another date or professional.',
                    actionLabel: 'Choose another date',
                    onAction: Get.back<void>,
                  );
                }
                final morning = values
                    .where((value) => _hourOf(value) < 12)
                    .toList(growable: false);
                final afternoon = values
                    .where(
                      (value) => _hourOf(value) >= 12 && _hourOf(value) < 17,
                    )
                    .toList(growable: false);
                final evening = values
                    .where((value) => _hourOf(value) >= 17)
                    .toList(growable: false);
                void select(String value) {
                  _selectedSlot = slots.firstWhere(
                    (slot) => slot.startTime == value,
                  );
                  _selectTime(value);
                }

                return Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: <Widget>[
                    if (morning.isNotEmpty)
                      _TimeSection(
                        title: 'Morning',
                        values: morning,
                        selectedValue: _selectedTime,
                        onSelected: select,
                      ),
                    if (morning.isNotEmpty && afternoon.isNotEmpty)
                      const SizedBox(height: 20),
                    if (afternoon.isNotEmpty)
                      _TimeSection(
                        title: 'Afternoon',
                        values: afternoon,
                        selectedValue: _selectedTime,
                        onSelected: select,
                      ),
                    if ((morning.isNotEmpty || afternoon.isNotEmpty) &&
                        evening.isNotEmpty)
                      const SizedBox(height: 20),
                    if (evening.isNotEmpty)
                      _TimeSection(
                        title: 'Evening',
                        values: evening,
                        selectedValue: _selectedTime,
                        onSelected: select,
                      ),
                  ],
                );
              },
            ),
          ],
        ),
      ),
      bottomNavigationBar: _BookingBottomAction(
        label: 'continue_action'.tr,
        onPressed:
            _selectedTime == null ||
                    _selectedSlot == null ||
                    _selectedSlot!.assignments.isEmpty
                ? null
                : () => Get.to<void>(
                  () => CustomerBookingSummaryPage(
                    service: widget.service,
                    catalog: widget.catalog,
                    staff: widget.staff,
                    date: widget.date,
                    time: _selectedTime!,
                    draft: CustomerBookingDraft(
                      branchId: widget.catalog.selectedBranchId,
                      serviceId: widget.service.id,
                      slot: _selectedSlot!,
                    ),
                    policy: widget.policy,
                  ),
                ),
      ),
    );
  }

  void _selectTime(String value) => setState(() => _selectedTime = value);

  int _hourOf(String value) =>
      int.tryParse(value.split(':').firstOrNull ?? '') ?? 0;
}

class _BookingProgress extends StatelessWidget {
  const _BookingProgress({required this.currentStep});

  final int currentStep;

  @override
  Widget build(BuildContext context) => Semantics(
    label: 'Booking step $currentStep of 4',
    child: Row(
      children: List<Widget>.generate(4, (index) {
        final active = index < currentStep;
        return Expanded(
          child: Container(
            height: 4,
            margin: EdgeInsetsDirectional.only(end: index == 3 ? 0 : 6),
            decoration: BoxDecoration(
              color: active ? CustomerColors.coffee : CustomerColors.border,
              borderRadius: BorderRadius.circular(99),
            ),
          ),
        );
      }),
    ),
  );
}

class _BookingContextCard extends StatelessWidget {
  const _BookingContextCard({
    required this.serviceName,
    required this.staffName,
  });

  final String serviceName;
  final String staffName;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.all(14),
    decoration: BoxDecoration(
      color: CustomerColors.cream,
      borderRadius: BorderRadius.circular(12),
      border: Border.all(color: CustomerColors.border),
    ),
    child: Row(
      children: <Widget>[
        const Icon(Icons.content_cut_rounded, color: CustomerColors.coffee),
        const SizedBox(width: 12),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: <Widget>[
              Text(serviceName, style: Theme.of(context).textTheme.labelLarge),
              const SizedBox(height: 2),
              Text(
                staffName,
                style: Theme.of(context).textTheme.bodySmall?.copyWith(
                  color: CustomerColors.textMuted,
                ),
              ),
            ],
          ),
        ),
      ],
    ),
  );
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
