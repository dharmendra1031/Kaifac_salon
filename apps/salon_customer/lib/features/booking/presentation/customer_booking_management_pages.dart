import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/customer_components.dart';
import '../../../app/customer_theme.dart';
import '../data/customer_booking_repository.dart';
import '../domain/customer_booking_models.dart';
import '../../preferences/presentation/customer_preference_controller.dart';
import 'customer_booking_controller.dart';

class CustomerBookingPreview {
  const CustomerBookingPreview({
    required this.id,
    required this.serviceName,
    required this.stylistName,
    required this.date,
    required this.time,
    required this.priceLabel,
    required this.isUpcoming,
    this.appointmentId = '',
    this.versionNumber = 0,
    this.slotsOverride,
  });

  final String id;
  final String serviceName;
  final String stylistName;
  final DateTime date;
  final String time;
  final String priceLabel;
  final bool isUpcoming;
  final String appointmentId;
  final int versionNumber;
  final List<CustomerBookingSlot>? slotsOverride;
}

class CustomerBookingsPage extends StatefulWidget {
  const CustomerBookingsPage({this.bookingsOverride, super.key});

  final List<CustomerBookingPreview>? bookingsOverride;

  @override
  State<CustomerBookingsPage> createState() => _CustomerBookingsPageState();
}

class _CustomerBookingsPageState extends State<CustomerBookingsPage> {
  List<CustomerBookingPreview> _bookings = const <CustomerBookingPreview>[];
  bool _showUpcoming = true;
  bool _isLoading = false;
  String? _errorMessage;

  @override
  void initState() {
    super.initState();
    if (widget.bookingsOverride != null) {
      _bookings = widget.bookingsOverride!;
    } else {
      _loadBookings();
    }
  }

  Future<void> _loadBookings() async {
    if (!Get.isRegistered<CustomerBookingController>()) return;
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });
    final controller = Get.find<CustomerBookingController>();
    await controller.loadBookings(upcoming: _showUpcoming);
    if (!mounted) return;
    setState(() {
      _isLoading = false;
      _errorMessage = controller.errorMessage.value;
      _bookings = controller.bookings
          .map(
            (booking) => CustomerBookingPreview(
              id: booking.number,
              serviceName: booking.serviceNames.join(', '),
              stylistName: booking.employeeNames.join(', '),
              date: booking.date,
              time: booking.startTime,
              priceLabel: booking.totalPrice.toStringAsFixed(3),
              isUpcoming: booking.isUpcoming,
              appointmentId: booking.id,
              versionNumber: booking.versionNumber,
            ),
          )
          .toList(growable: false);
    });
  }

  @override
  Widget build(BuildContext context) {
    final visible = _bookings
        .where((booking) => booking.isUpcoming == _showUpcoming)
        .toList(growable: false);
    return Scaffold(
      appBar: AppBar(toolbarHeight: 24),
      body: SafeArea(
        child: RefreshIndicator(
          onRefresh: _loadBookings,
          child: ListView(
            physics: const AlwaysScrollableScrollPhysics(),
            padding: const EdgeInsets.fromLTRB(20, 4, 20, 24),
            children: <Widget>[
              CustomerSectionHeader(
                title: 'my_bookings'.tr,
                subtitle: 'View and manage appointments.',
              ),
              const SizedBox(height: 34),
              _BookingFilter(
                showUpcoming: _showUpcoming,
                onChanged: (value) {
                  setState(() => _showUpcoming = value);
                  if (widget.bookingsOverride == null) _loadBookings();
                },
              ),
              const SizedBox(height: 16),
              if (_isLoading)
                const CustomerLoadingState(label: 'Loading your bookings…')
              else if (_errorMessage != null)
                CustomerErrorState(
                  title: "We couldn't load your bookings",
                  message:
                      'Check your connection and try again. Your existing appointments are safe.',
                  onRetry: _loadBookings,
                )
              else if (visible.isEmpty)
                _EmptyBookings(upcoming: _showUpcoming)
              else
                ...visible.map(
                  (booking) => Padding(
                    padding: const EdgeInsets.only(bottom: 12),
                    child: _BookingCard(
                      booking: booking,
                      onTap:
                          () => Get.to<void>(
                            () => CustomerBookingDetailsPage(booking: booking),
                          ),
                    ),
                  ),
                ),
            ],
          ),
        ),
      ),
    );
  }
}

class _BookingFilter extends StatelessWidget {
  const _BookingFilter({required this.showUpcoming, required this.onChanged});

  final bool showUpcoming;
  final ValueChanged<bool> onChanged;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.all(4),
    decoration: BoxDecoration(
      color: CustomerColors.cream,
      borderRadius: BorderRadius.circular(12),
      border: Border.all(color: CustomerColors.border),
    ),
    child: Row(
      children: <Widget>[
        Expanded(
          child: _BookingFilterItem(
            label: 'upcoming'.tr,
            selected: showUpcoming,
            onTap: () => onChanged(true),
          ),
        ),
        const SizedBox(width: 4),
        Expanded(
          child: _BookingFilterItem(
            label: 'past'.tr,
            selected: !showUpcoming,
            onTap: () => onChanged(false),
          ),
        ),
      ],
    ),
  );
}

class _BookingFilterItem extends StatelessWidget {
  const _BookingFilterItem({
    required this.label,
    required this.selected,
    required this.onTap,
  });

  final String label;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => Semantics(
    button: true,
    selected: selected,
    child: Material(
      color: selected ? CustomerColors.surface : Colors.transparent,
      borderRadius: BorderRadius.circular(9),
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(9),
        child: ConstrainedBox(
          constraints: const BoxConstraints(minHeight: 38),
          child: Center(
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 6),
              child: Text(
                label,
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
                textAlign: TextAlign.center,
                style: Theme.of(context).textTheme.labelLarge?.copyWith(
                  color:
                      selected
                          ? CustomerColors.espresso
                          : CustomerColors.textMuted,
                  fontWeight: selected ? FontWeight.w700 : FontWeight.w600,
                ),
              ),
            ),
          ),
        ),
      ),
    ),
  );
}

class CustomerBookingDetailsPage extends StatelessWidget {
  const CustomerBookingDetailsPage({required this.booking, super.key});

  final CustomerBookingPreview booking;

  @override
  Widget build(BuildContext context) {
    final dateLabel = MaterialLocalizations.of(
      context,
    ).formatFullDate(booking.date);
    return Scaffold(
      appBar: AppBar(title: Text('booking_details'.tr)),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
          children: <Widget>[
            Row(
              children: <Widget>[
                Expanded(
                  child: Text(
                    'booking_details_title'.tr,
                    style: Theme.of(context).textTheme.headlineSmall,
                  ),
                ),
                CustomerStatusChip(
                  label: booking.isUpcoming ? 'confirmed'.tr : 'completed'.tr,
                  tone: CustomerStatusTone.active,
                ),
              ],
            ),
            const SizedBox(height: 6),
            Text(
              booking.id,
              style: Theme.of(
                context,
              ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
            ),
            const SizedBox(height: 20),
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  children: <Widget>[
                    Row(
                      children: <Widget>[
                        CustomerInitialsAvatar(label: booking.serviceName),
                        const SizedBox(width: 14),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: <Widget>[
                              Text(
                                booking.serviceName,
                                style: Theme.of(context).textTheme.titleMedium,
                              ),
                              const SizedBox(height: 4),
                              Text(
                                booking.priceLabel,
                                style: Theme.of(context).textTheme.labelLarge,
                              ),
                            ],
                          ),
                        ),
                      ],
                    ),
                    const Padding(
                      padding: EdgeInsets.symmetric(vertical: 14),
                      child: Divider(),
                    ),
                    _BookingDetailLine(
                      icon: Icons.person_outline_rounded,
                      label: 'stylist'.tr,
                      value: booking.stylistName,
                    ),
                    const SizedBox(height: 12),
                    _BookingDetailLine(
                      icon: Icons.calendar_today_outlined,
                      label: 'date'.tr,
                      value: dateLabel,
                    ),
                    const SizedBox(height: 12),
                    _BookingDetailLine(
                      icon: Icons.schedule_rounded,
                      label: 'time'.tr,
                      value: booking.time,
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 20),
            if (booking.isUpcoming) ...<Widget>[
              FilledButton.icon(
                onPressed:
                    () => Get.to<void>(
                      () => CustomerRescheduleBookingPage(booking: booking),
                    ),
                icon: const Icon(Icons.edit_calendar_outlined),
                label: Text('reschedule_booking'.tr),
              ),
              const SizedBox(height: 10),
              OutlinedButton.icon(
                onPressed:
                    () => Get.to<void>(
                      () => CustomerCancelBookingPage(booking: booking),
                    ),
                icon: const Icon(Icons.close_rounded),
                label: Text('cancel_booking'.tr),
              ),
            ] else ...<Widget>[
              FilledButton.icon(
                onPressed:
                    () => Get.to<void>(
                      () => CustomerBookingReviewPage(booking: booking),
                    ),
                icon: const Icon(Icons.star_outline_rounded),
                label: Text('rate_review'.tr),
              ),
              const SizedBox(height: 10),
              OutlinedButton.icon(
                onPressed: () => Get.until((route) => route.isFirst),
                icon: const Icon(Icons.replay_rounded),
                label: Text('book_again'.tr),
              ),
            ],
          ],
        ),
      ),
    );
  }
}

class CustomerRescheduleBookingPage extends StatefulWidget {
  const CustomerRescheduleBookingPage({required this.booking, super.key});

  final CustomerBookingPreview booking;

  @override
  State<CustomerRescheduleBookingPage> createState() =>
      _CustomerRescheduleBookingPageState();
}

class _CustomerRescheduleBookingPageState
    extends State<CustomerRescheduleBookingPage> {
  late DateTime _date;
  String? _time;
  CustomerBookingSlot? _selectedSlot;
  CustomerBookingDetails? _details;
  List<CustomerBookingSlot> _slots = const <CustomerBookingSlot>[];
  bool _isLoading = false;
  String? _errorMessage;

  @override
  void initState() {
    super.initState();
    final today = DateUtils.dateOnly(DateTime.now());
    _date =
        widget.booking.date.isBefore(today)
            ? today.add(const Duration(days: 1))
            : widget.booking.date;
    _loadSlots();
  }

  Future<void> _loadSlots() async {
    if (widget.booking.slotsOverride != null) {
      setState(() => _slots = widget.booking.slotsOverride!);
      return;
    }
    if (widget.booking.appointmentId.isEmpty ||
        !Get.isRegistered<CustomerBookingRepository>()) {
      return;
    }
    setState(() {
      _isLoading = true;
      _errorMessage = null;
      _time = null;
      _selectedSlot = null;
    });
    try {
      final repository = Get.find<CustomerBookingRepository>();
      final details =
          _details ??
          await repository.loadDetails(widget.booking.appointmentId);
      final slots = await repository.loadSlotsForSelections(
        branchId: details.branchId,
        from: _date,
        to: _date,
        selections: details.services
            .map(
              (service) => CustomerBookingSelection(
                serviceId: service.serviceId,
                preferredEmployeeId: service.employeeId,
              ),
            )
            .toList(growable: false),
      );
      if (!mounted) return;
      setState(() {
        _details = details;
        _slots = slots;
      });
    } catch (_) {
      if (mounted) {
        setState(
          () =>
              _errorMessage =
                  'Check your connection and try again. Your original appointment remains unchanged.',
        );
      }
    } finally {
      if (mounted) setState(() => _isLoading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final today = DateUtils.dateOnly(DateTime.now());
    return Scaffold(
      appBar: AppBar(title: Text('reschedule_booking'.tr)),
      body: SafeArea(
        child: Column(
          children: <Widget>[
            Expanded(
              child: ListView(
                padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
                children: <Widget>[
                  Text(
                    'choose_new_slot'.tr,
                    style: Theme.of(context).textTheme.headlineSmall,
                  ),
                  const SizedBox(height: 20),
                  Card(
                    color: CustomerColors.cream,
                    child: ListTile(
                      leading: const Icon(Icons.compare_arrows_rounded),
                      title: const Text('Current appointment'),
                      subtitle: Text(
                        '${MaterialLocalizations.of(context).formatMediumDate(widget.booking.date)} · ${widget.booking.time}',
                      ),
                    ),
                  ),
                  const SizedBox(height: 16),
                  Card(
                    child: CalendarDatePicker(
                      initialDate: _date,
                      firstDate: today,
                      lastDate: today.add(const Duration(days: 90)),
                      onDateChanged: (date) {
                        setState(() => _date = date);
                        _loadSlots();
                      },
                    ),
                  ),
                  const SizedBox(height: 20),
                  CustomerSectionHeader(title: 'available_times'.tr),
                  const SizedBox(height: 10),
                  if (_isLoading)
                    const CustomerLoadingState(
                      label: 'Checking available times…',
                    )
                  else if (_errorMessage != null)
                    CustomerErrorState(
                      title: "We couldn't load available times",
                      message: _errorMessage!,
                      onRetry: _loadSlots,
                    )
                  else if (_slots.isEmpty)
                    const CustomerEmptyState(
                      icon: Icons.event_busy_outlined,
                      title: 'No times on this date',
                      message:
                          'Choose another date. Your original appointment remains reserved.',
                    )
                  else
                    Wrap(
                      spacing: 10,
                      runSpacing: 10,
                      children: _slots
                          .map(
                            (slot) => ChoiceChip(
                              label: Text(slot.startTime),
                              selected: _time == slot.startTime,
                              onSelected:
                                  (_) => setState(() {
                                    _time = slot.startTime;
                                    _selectedSlot = slot;
                                  }),
                              showCheckmark: false,
                            ),
                          )
                          .toList(growable: false),
                    ),
                ],
              ),
            ),
            _ManagementBottomAction(
              label: 'confirm_reschedule'.tr,
              onPressed: _time == null ? null : _reschedule,
            ),
          ],
        ),
      ),
    );
  }

  Future<void> _reschedule() async {
    if (_details != null &&
        _selectedSlot != null &&
        Get.isRegistered<CustomerBookingRepository>()) {
      try {
        await Get.find<CustomerBookingRepository>().reschedule(
          details: _details!,
          slot: _selectedSlot!,
        );
      } catch (_) {
        if (mounted) {
          Get.snackbar(
            'Reschedule not completed',
            'Your original appointment is unchanged. Check your connection and try again.',
          );
        }
        return;
      }
    }
    Get.back<void>();
    Get.snackbar(
      'booking_rescheduled'.tr,
      'booking_rescheduled_message'.tr,
      snackPosition: SnackPosition.BOTTOM,
    );
  }
}

class CustomerCancelBookingPage extends StatefulWidget {
  const CustomerCancelBookingPage({required this.booking, super.key});

  final CustomerBookingPreview booking;

  @override
  State<CustomerCancelBookingPage> createState() =>
      _CustomerCancelBookingPageState();
}

class _CustomerCancelBookingPageState extends State<CustomerCancelBookingPage> {
  String? _reason;

  @override
  Widget build(BuildContext context) {
    final reasons = <String>[
      'schedule_changed'.tr,
      'booked_by_mistake'.tr,
      'found_another_time'.tr,
      'other_reason'.tr,
    ];
    return Scaffold(
      appBar: AppBar(title: Text('cancel_booking'.tr)),
      body: SafeArea(
        child: Column(
          children: <Widget>[
            Expanded(
              child: ListView(
                padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
                children: <Widget>[
                  Text(
                    'cancel_reason_title'.tr,
                    style: Theme.of(context).textTheme.headlineSmall,
                  ),
                  const SizedBox(height: 6),
                  Text(
                    'cancel_reason_subtitle'.tr,
                    style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                      color: CustomerColors.textMuted,
                    ),
                  ),
                  const SizedBox(height: 12),
                  Container(
                    padding: const EdgeInsets.all(14),
                    decoration: BoxDecoration(
                      color: const Color(0xFFFFF7E6),
                      borderRadius: BorderRadius.circular(12),
                    ),
                    child: const Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: <Widget>[
                        Icon(Icons.info_outline_rounded),
                        SizedBox(width: 10),
                        Expanded(
                          child: Text(
                            'Any cancellation fee or refund consequence will be confirmed by the salon policy before processing.',
                          ),
                        ),
                      ],
                    ),
                  ),
                  const SizedBox(height: 20),
                  ...reasons.map(
                    (reason) => Padding(
                      padding: const EdgeInsets.only(bottom: 10),
                      child: _ReasonTile(
                        reason: reason,
                        selected: _reason == reason,
                        onTap: () => setState(() => _reason = reason),
                      ),
                    ),
                  ),
                ],
              ),
            ),
            _ManagementBottomAction(
              label: 'continue_cancellation'.tr,
              onPressed: _reason == null ? null : _confirmCancellation,
              destructive: true,
            ),
          ],
        ),
      ),
    );
  }

  Future<void> _confirmCancellation() async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder:
          (dialogContext) => AlertDialog(
            icon: const Icon(
              Icons.warning_amber_rounded,
              color: CustomerColors.error,
            ),
            title: Text('cancel_confirmation_title'.tr),
            content: Text('cancel_confirmation_message'.tr),
            actions: <Widget>[
              TextButton(
                onPressed: () => Navigator.pop(dialogContext, false),
                child: Text('keep_booking'.tr),
              ),
              FilledButton(
                style: FilledButton.styleFrom(
                  backgroundColor: CustomerColors.error,
                ),
                onPressed: () => Navigator.pop(dialogContext, true),
                child: Text('confirm_cancel'.tr),
              ),
            ],
          ),
    );
    if (confirmed == true) {
      if (widget.booking.appointmentId.isNotEmpty &&
          Get.isRegistered<CustomerBookingRepository>()) {
        try {
          await Get.find<CustomerBookingRepository>().cancel(
            appointmentId: widget.booking.appointmentId,
            versionNumber: widget.booking.versionNumber,
            reason: _reason!,
          );
        } catch (_) {
          if (!mounted) return;
          Get.snackbar(
            'Cancellation not completed',
            'Your appointment is still active. Check your connection and try again.',
          );
          return;
        }
      }
      Get.until((route) => route.isFirst);
      Get.snackbar(
        'booking_cancelled'.tr,
        'booking_cancelled_message'.tr,
        snackPosition: SnackPosition.BOTTOM,
      );
    }
  }
}

class CustomerBookingReviewPage extends StatefulWidget {
  const CustomerBookingReviewPage({required this.booking, super.key});

  final CustomerBookingPreview booking;

  @override
  State<CustomerBookingReviewPage> createState() =>
      _CustomerBookingReviewPageState();
}

class _CustomerBookingReviewPageState extends State<CustomerBookingReviewPage> {
  int _rating = 0;
  final _review = TextEditingController();

  @override
  void dispose() {
    _review.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(),
    body: SafeArea(
      child: ListView(
        padding: const EdgeInsets.all(20),
        children: <Widget>[
          Text(
            'Rate your experience',
            style: Theme.of(context).textTheme.headlineSmall,
          ),
          const SizedBox(height: 6),
          Text(
            '${widget.booking.serviceName} · ${widget.booking.stylistName}',
            style: Theme.of(
              context,
            ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
          ),
          const SizedBox(height: 34),
          Card(
            child: ListTile(
              minTileHeight: 92,
              contentPadding: const EdgeInsets.symmetric(
                horizontal: 18,
                vertical: 10,
              ),
              leading: CustomerInitialsAvatar(
                label: widget.booking.serviceName,
              ),
              title: Text(
                widget.booking.serviceName,
                style: Theme.of(context).textTheme.titleMedium,
              ),
              subtitle: Text(
                '${'completed_on'.tr} ${MaterialLocalizations.of(context).formatMediumDate(widget.booking.date)}',
              ),
            ),
          ),
          const SizedBox(height: 34),
          Text(
            'review_title'.tr,
            style: Theme.of(context).textTheme.titleLarge,
            textAlign: TextAlign.center,
          ),
          const SizedBox(height: 18),
          Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: List<Widget>.generate(5, (index) {
              final value = index + 1;
              return IconButton(
                tooltip: '$value',
                onPressed: () => setState(() => _rating = value),
                iconSize: 38,
                color: CustomerColors.gold,
                icon: Icon(
                  value <= _rating
                      ? Icons.star_rounded
                      : Icons.star_border_rounded,
                ),
              );
            }),
          ),
          const SizedBox(height: 38),
          Text('Write a review', style: Theme.of(context).textTheme.labelLarge),
          const SizedBox(height: 10),
          TextField(
            controller: _review,
            maxLines: 5,
            decoration: InputDecoration(
              labelText: 'share_feedback'.tr,
              alignLabelWithHint: true,
            ),
          ),
        ],
      ),
    ),
    bottomNavigationBar: SafeArea(
      minimum: const EdgeInsets.fromLTRB(20, 10, 20, 16),
      child: FilledButton(
        onPressed:
            _rating == 0
                ? null
                : () async {
                  final controller =
                      Get.isRegistered<CustomerPreferenceController>()
                          ? Get.find<CustomerPreferenceController>()
                          : null;
                  if (controller != null &&
                      widget.booking.appointmentId.isNotEmpty &&
                      !await controller.submitReview(
                        widget.booking.appointmentId,
                        _rating,
                        _review.text.trim().isEmpty
                            ? null
                            : _review.text.trim(),
                      )) {
                    if (mounted) {
                      Get.snackbar(
                        'Review not submitted',
                        'Check your connection and try again. Your written review remains on this screen.',
                      );
                    }
                    return;
                  }
                  Get.until((route) => route.isFirst);
                  Get.snackbar(
                    'thank_you'.tr,
                    'review_submitted'.tr,
                    snackPosition: SnackPosition.BOTTOM,
                  );
                },
        child: Text('submit_review'.tr),
      ),
    ),
  );
}

class _BookingCard extends StatelessWidget {
  const _BookingCard({required this.booking, required this.onTap});

  final CustomerBookingPreview booking;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final date = MaterialLocalizations.of(
      context,
    ).formatMediumDate(booking.date);
    return Card(
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(12),
        child: Padding(
          padding: const EdgeInsets.all(18),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: <Widget>[
              Row(
                children: <Widget>[
                  CustomerInitialsAvatar(label: booking.serviceName, size: 52),
                  const SizedBox(width: 14),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: <Widget>[
                        Text(
                          booking.serviceName,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: Theme.of(context).textTheme.titleMedium,
                        ),
                        const SizedBox(height: 2),
                        Text(
                          booking.stylistName,
                          style: Theme.of(context).textTheme.bodySmall
                              ?.copyWith(color: CustomerColors.textMuted),
                        ),
                      ],
                    ),
                  ),
                  CustomerStatusChip(
                    label: booking.isUpcoming ? 'confirmed'.tr : 'completed'.tr,
                    tone: CustomerStatusTone.active,
                  ),
                ],
              ),
              const Padding(
                padding: EdgeInsets.symmetric(vertical: 6),
                child: Divider(),
              ),
              Row(
                children: <Widget>[
                  const Icon(
                    Icons.calendar_today_outlined,
                    size: 18,
                    color: CustomerColors.coffee,
                  ),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Text(
                      '$date · ${booking.time}',
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                  ),
                  const SizedBox(width: 8),
                  Flexible(
                    child: Text(
                      booking.priceLabel,
                      maxLines: 1,
                      textAlign: TextAlign.end,
                      style: Theme.of(context).textTheme.labelLarge,
                    ),
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _BookingDetailLine extends StatelessWidget {
  const _BookingDetailLine({
    required this.icon,
    required this.label,
    required this.value,
  });

  final IconData icon;
  final String label;
  final String value;

  @override
  Widget build(BuildContext context) => Row(
    children: <Widget>[
      Icon(icon, size: 20, color: CustomerColors.coffee),
      const SizedBox(width: 12),
      Expanded(
        child: Text(
          label,
          style: Theme.of(
            context,
          ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
        ),
      ),
      Flexible(
        child: Text(
          value,
          style: Theme.of(context).textTheme.labelLarge,
          textAlign: TextAlign.end,
        ),
      ),
    ],
  );
}

class _ReasonTile extends StatelessWidget {
  const _ReasonTile({
    required this.reason,
    required this.selected,
    required this.onTap,
  });

  final String reason;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => Material(
    color: selected ? CustomerColors.cream : CustomerColors.surface,
    shape: RoundedRectangleBorder(
      borderRadius: BorderRadius.circular(14),
      side: BorderSide(
        color: selected ? CustomerColors.coffee : CustomerColors.border,
      ),
    ),
    child: InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(14),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Row(
          children: <Widget>[
            Expanded(child: Text(reason)),
            Icon(
              selected
                  ? Icons.radio_button_checked_rounded
                  : Icons.radio_button_off_rounded,
              color: selected ? CustomerColors.coffee : CustomerColors.border,
            ),
          ],
        ),
      ),
    ),
  );
}

class _ManagementBottomAction extends StatelessWidget {
  const _ManagementBottomAction({
    required this.label,
    required this.onPressed,
    this.destructive = false,
  });

  final String label;
  final VoidCallback? onPressed;
  final bool destructive;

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
        child: FilledButton(
          style:
              destructive
                  ? FilledButton.styleFrom(
                    backgroundColor: CustomerColors.error,
                  )
                  : null,
          onPressed: onPressed,
          child: Text(label),
        ),
      ),
    ),
  );
}

class _EmptyBookings extends StatelessWidget {
  const _EmptyBookings({required this.upcoming});

  final bool upcoming;

  @override
  Widget build(BuildContext context) => CustomerEmptyState(
    icon: upcoming ? Icons.calendar_month_outlined : Icons.history_rounded,
    title: upcoming ? 'no_upcoming_bookings'.tr : 'no_past_bookings'.tr,
    message:
        upcoming
            ? 'When you book a salon visit, its date, time and status will appear here.'
            : 'Your completed and cancelled appointments will appear here.',
  );
}
