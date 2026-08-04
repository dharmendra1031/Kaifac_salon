import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/customer_components.dart';
import '../../../app/customer_theme.dart';
import '../../catalog/domain/customer_catalog.dart';
import '../data/customer_booking_repository.dart';
import '../../offers/domain/customer_offer_models.dart';
import '../../offers/presentation/customer_offer_controller.dart';
import '../domain/customer_booking_models.dart';

typedef CustomerCouponValidator =
    Future<CustomerCouponValidation?> Function(
      String code,
      String branchId,
      List<String> serviceIds,
    );

class CustomerBookingSummaryPage extends StatefulWidget {
  const CustomerBookingSummaryPage({
    required this.service,
    required this.catalog,
    required this.staff,
    required this.date,
    required this.time,
    this.draft,
    this.couponValidator,
    this.bookingAction,
    super.key,
  });

  final CustomerCatalogService service;
  final CustomerCatalog catalog;
  final CustomerBookingStaff? staff;
  final DateTime date;
  final String time;
  final CustomerBookingDraft? draft;
  final CustomerCouponValidator? couponValidator;
  final Future<void> Function()? bookingAction;

  @override
  State<CustomerBookingSummaryPage> createState() =>
      _CustomerBookingSummaryPageState();
}

class _CustomerBookingSummaryPageState
    extends State<CustomerBookingSummaryPage> {
  String? _couponCode;
  double _validatedDiscount = 0;

  double get _discount => _validatedDiscount;
  double get _total => widget.service.price - _discount;

  @override
  Widget build(BuildContext context) {
    final isArabic = Get.locale?.languageCode == 'ar';
    final serviceName =
        isArabic && widget.service.nameArabic.isNotEmpty
            ? widget.service.nameArabic
            : widget.service.nameEnglish;
    final dateLabel = MaterialLocalizations.of(
      context,
    ).formatFullDate(widget.date);
    return Scaffold(
      appBar: AppBar(title: Text('booking_summary'.tr)),
      body: SafeArea(
        bottom: false,
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
          children: <Widget>[
            Text(
              'review_booking'.tr,
              style: Theme.of(context).textTheme.headlineSmall,
            ),
            const SizedBox(height: 6),
            Text(
              'review_booking_subtitle'.tr,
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
                        CustomerInitialsAvatar(label: serviceName),
                        const SizedBox(width: 14),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: <Widget>[
                              Text(
                                serviceName,
                                style: Theme.of(context).textTheme.titleMedium,
                              ),
                              const SizedBox(height: 4),
                              Text(
                                '${widget.service.durationMinutes} ${'minutes'.tr}',
                                style: Theme.of(context).textTheme.bodySmall
                                    ?.copyWith(color: CustomerColors.textMuted),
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
                    _SummaryDetailRow(
                      icon: Icons.person_outline_rounded,
                      label: 'stylist'.tr,
                      value: widget.staff?.name ?? 'any_available_stylist'.tr,
                    ),
                    const SizedBox(height: 12),
                    _SummaryDetailRow(
                      icon: Icons.calendar_today_outlined,
                      label: 'date'.tr,
                      value: dateLabel,
                    ),
                    const SizedBox(height: 12),
                    _SummaryDetailRow(
                      icon: Icons.schedule_rounded,
                      label: 'time'.tr,
                      value: widget.time,
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),
            Card(
              child: InkWell(
                borderRadius: BorderRadius.circular(16),
                onTap: _openCoupon,
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Row(
                    children: <Widget>[
                      const Icon(Icons.local_offer_outlined),
                      const SizedBox(width: 12),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: <Widget>[
                            Text(
                              _couponCode ?? 'apply_coupon'.tr,
                              style: Theme.of(context).textTheme.titleMedium,
                            ),
                            if (_couponCode != null)
                              Text(
                                '${'coupon_validated'.tr}: ${_money(_discount)}',
                                style: Theme.of(context).textTheme.bodySmall
                                    ?.copyWith(color: CustomerColors.success),
                              ),
                          ],
                        ),
                      ),
                      const Icon(Icons.chevron_right_rounded),
                    ],
                  ),
                ),
              ),
            ),
            const SizedBox(height: 20),
            CustomerSectionHeader(title: 'price_details'.tr),
            const SizedBox(height: 12),
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  children: <Widget>[
                    _PriceRow(
                      label: 'subtotal'.tr,
                      value: _money(widget.service.price),
                    ),
                    if (_discount > 0) ...<Widget>[
                      const SizedBox(height: 10),
                      _PriceRow(
                        label: 'discount'.tr,
                        value: '-${_money(_discount)}',
                        valueColor: CustomerColors.success,
                      ),
                    ],
                    const Padding(
                      padding: EdgeInsets.symmetric(vertical: 14),
                      child: Divider(),
                    ),
                    _PriceRow(
                      label: 'total'.tr,
                      value: _money(_total),
                      emphasized: true,
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
      bottomNavigationBar: _BottomAction(
        label: 'continue_to_payment'.tr,
        onPressed:
            () => Get.to<void>(
              () => CustomerPaymentMethodPage(
                total: _total,
                currencySymbol: widget.catalog.currencySymbol,
                currencyDecimalDigits: widget.catalog.currencyDecimalDigits,
                draft: widget.draft,
                bookingAction: widget.bookingAction,
              ),
            ),
      ),
    );
  }

  String _money(double value) =>
      '${widget.catalog.currencySymbol} ${value.toStringAsFixed(widget.catalog.currencyDecimalDigits)}';

  Future<void> _openCoupon() async {
    final result = await Get.to<CustomerCouponValidation>(
      () => CustomerCouponPage(
        branchId: widget.catalog.selectedBranchId,
        serviceIds: <String>[widget.service.id],
        validator: widget.couponValidator,
      ),
    );
    if (result != null && mounted) {
      setState(() {
        _couponCode = result.code;
        _validatedDiscount = result.discountAmount;
      });
    }
  }
}

class CustomerCouponPage extends StatefulWidget {
  const CustomerCouponPage({
    this.branchId = '',
    this.serviceIds = const <String>[],
    this.validator,
    super.key,
  });

  final String branchId;
  final List<String> serviceIds;
  final CustomerCouponValidator? validator;

  @override
  State<CustomerCouponPage> createState() => _CustomerCouponPageState();
}

class _CustomerCouponPageState extends State<CustomerCouponPage> {
  final _controller = TextEditingController();

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: Text('apply_coupon'.tr)),
    body: SafeArea(
      child: Padding(
        padding: const EdgeInsets.all(20),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: <Widget>[
            Text(
              'coupon_title'.tr,
              style: Theme.of(context).textTheme.headlineSmall,
            ),
            const SizedBox(height: 6),
            Text(
              'coupon_subtitle'.tr,
              style: Theme.of(
                context,
              ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
            ),
            const SizedBox(height: 20),
            TextField(
              controller: _controller,
              textCapitalization: TextCapitalization.characters,
              onChanged: (_) => setState(() {}),
              decoration: InputDecoration(
                labelText: 'coupon_code'.tr,
                hintText: 'Coupon code',
                prefixIcon: const Icon(Icons.local_offer_outlined),
              ),
            ),
            const SizedBox(height: 16),
            const Spacer(),
            FilledButton(
              onPressed: _controller.text.trim().isEmpty ? null : _apply,
              child: Text('apply_coupon'.tr),
            ),
          ],
        ),
      ),
    ),
  );

  Future<void> _apply() async {
    final code = _controller.text.trim().toUpperCase();
    final controller =
        Get.isRegistered<CustomerOfferController>()
            ? Get.find<CustomerOfferController>()
            : null;
    final result =
        widget.validator != null
            ? await widget.validator!(code, widget.branchId, widget.serviceIds)
            : await controller?.validate(
              code: code,
              branchId: widget.branchId,
              serviceIds: widget.serviceIds,
            );
    if (result != null) {
      Get.back<CustomerCouponValidation>(result: result);
    } else if (mounted) {
      Get.snackbar(
        'invalid_coupon_title'.tr,
        controller?.errorMessage.value ?? 'invalid_coupon_message'.tr,
      );
    }
  }
}

class CustomerPaymentMethodPage extends StatefulWidget {
  const CustomerPaymentMethodPage({
    required this.total,
    required this.currencySymbol,
    required this.currencyDecimalDigits,
    this.draft,
    this.bookingAction,
    super.key,
  });

  final double total;
  final String currencySymbol;
  final int currencyDecimalDigits;
  final CustomerBookingDraft? draft;
  final Future<void> Function()? bookingAction;

  @override
  State<CustomerPaymentMethodPage> createState() =>
      _CustomerPaymentMethodPageState();
}

class _CustomerPaymentMethodPageState extends State<CustomerPaymentMethodPage> {
  @override
  Widget build(BuildContext context) {
    final totalLabel =
        '${widget.currencySymbol} ${widget.total.toStringAsFixed(widget.currencyDecimalDigits)}';
    return Scaffold(
      appBar: AppBar(title: Text('payment_method'.tr)),
      body: SafeArea(
        bottom: false,
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
          children: <Widget>[
            Text(
              'payment_method_title'.tr,
              style: Theme.of(context).textTheme.headlineSmall,
            ),
            const SizedBox(height: 6),
            Text(
              'payment_method_subtitle'.tr,
              style: Theme.of(
                context,
              ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
            ),
            const SizedBox(height: 20),
            _PaymentOption(
              icon: Icons.storefront_rounded,
              title: 'pay_at_salon'.tr,
              subtitle: 'pay_at_salon_subtitle'.tr,
              selected: true,
              onTap: () {},
            ),
            const SizedBox(height: 24),
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: _PriceRow(
                  label: 'amount_to_pay'.tr,
                  value: totalLabel,
                  emphasized: true,
                ),
              ),
            ),
          ],
        ),
      ),
      bottomNavigationBar: _BottomAction(
        label: '${'pay_now'.tr} - $totalLabel',
        onPressed:
            () => Get.to<void>(
              () => CustomerPaymentProcessingPage(
                draft: widget.draft,
                bookingAction: widget.bookingAction,
              ),
            ),
      ),
    );
  }
}

class CustomerPaymentProcessingPage extends StatefulWidget {
  const CustomerPaymentProcessingPage({
    this.draft,
    this.bookingAction,
    super.key,
  });

  final CustomerBookingDraft? draft;
  final Future<void> Function()? bookingAction;

  @override
  State<CustomerPaymentProcessingPage> createState() =>
      _CustomerPaymentProcessingPageState();
}

class _CustomerPaymentProcessingPageState
    extends State<CustomerPaymentProcessingPage> {
  @override
  void initState() {
    super.initState();
    _completeBooking();
  }

  Future<void> _completeBooking() async {
    try {
      final bookingAction = widget.bookingAction;
      if (bookingAction != null) {
        await bookingAction();
        if (mounted) Get.off<void>(() => const CustomerPaymentSuccessPage());
        return;
      }
      final draft = widget.draft;
      if (draft == null) {
        throw StateError(
          'Booking details are missing. Please select a slot again.',
        );
      }
      await Get.find<CustomerBookingRepository>().create(
        branchId: draft.branchId,
        selection: CustomerBookingSelection(serviceId: draft.serviceId),
        slot: draft.slot,
      );
      if (mounted) Get.off<void>(() => const CustomerPaymentSuccessPage());
    } catch (error) {
      if (!mounted) return;
      Get.back<void>();
      Get.snackbar('request_failed'.tr, error.toString());
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    body: SafeArea(
      child: Center(
        child: Padding(
          padding: const EdgeInsets.all(32),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: <Widget>[
              const CircularProgressIndicator(),
              const SizedBox(height: 24),
              Text(
                'processing_payment'.tr,
                style: Theme.of(context).textTheme.headlineSmall,
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: 8),
              Text(
                'processing_payment_subtitle'.tr,
                style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                  color: CustomerColors.textMuted,
                ),
                textAlign: TextAlign.center,
              ),
            ],
          ),
        ),
      ),
    ),
  );
}

class CustomerPaymentSuccessPage extends StatelessWidget {
  const CustomerPaymentSuccessPage({super.key});

  @override
  Widget build(BuildContext context) => Scaffold(
    body: SafeArea(
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: <Widget>[
            Container(
              width: 88,
              height: 88,
              decoration: const BoxDecoration(
                color: Color(0xFFE5F3EA),
                shape: BoxShape.circle,
              ),
              child: const Icon(
                Icons.check_rounded,
                size: 46,
                color: CustomerColors.success,
              ),
            ),
            const SizedBox(height: 24),
            Text(
              'booking_confirmed'.tr,
              style: Theme.of(context).textTheme.headlineSmall,
              textAlign: TextAlign.center,
            ),
            const SizedBox(height: 8),
            Text(
              'booking_confirmed_subtitle'.tr,
              style: Theme.of(
                context,
              ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
              textAlign: TextAlign.center,
            ),
            const SizedBox(height: 32),
            SizedBox(
              width: double.infinity,
              child: FilledButton(
                onPressed: () => Get.until((route) => route.isFirst),
                child: Text('done'.tr),
              ),
            ),
          ],
        ),
      ),
    ),
  );
}

class _SummaryDetailRow extends StatelessWidget {
  const _SummaryDetailRow({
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
      SizedBox(
        width: 58,
        child: Text(
          label,
          style: Theme.of(
            context,
          ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
        ),
      ),
      const SizedBox(width: 8),
      Expanded(
        child: Text(
          value,
          style: Theme.of(context).textTheme.labelLarge,
          textAlign: TextAlign.end,
        ),
      ),
    ],
  );
}

class _PriceRow extends StatelessWidget {
  const _PriceRow({
    required this.label,
    required this.value,
    this.valueColor,
    this.emphasized = false,
  });

  final String label;
  final String value;
  final Color? valueColor;
  final bool emphasized;

  @override
  Widget build(BuildContext context) => Row(
    children: <Widget>[
      Expanded(
        child: Text(
          label,
          style:
              emphasized
                  ? Theme.of(context).textTheme.titleMedium
                  : Theme.of(context).textTheme.bodyMedium,
        ),
      ),
      Text(
        value,
        style: (emphasized
                ? Theme.of(context).textTheme.titleMedium
                : Theme.of(context).textTheme.labelLarge)
            ?.copyWith(color: valueColor),
      ),
    ],
  );
}

class _PaymentOption extends StatelessWidget {
  const _PaymentOption({
    required this.icon,
    required this.title,
    required this.subtitle,
    required this.selected,
    required this.onTap,
  });

  final IconData icon;
  final String title;
  final String subtitle;
  final bool selected;
  final VoidCallback onTap;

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
            SizedBox.square(
              dimension: 48,
              child: Icon(icon, color: CustomerColors.coffee),
            ),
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

class _BottomAction extends StatelessWidget {
  const _BottomAction({required this.label, required this.onPressed});

  final String label;
  final VoidCallback onPressed;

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
