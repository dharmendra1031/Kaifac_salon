import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:get/get.dart';

import '../../../app/customer_theme.dart';
import '../../account/presentation/customer_account_controller.dart';

class CustomerForgotPasswordPage extends StatefulWidget {
  const CustomerForgotPasswordPage({super.key});

  @override
  State<CustomerForgotPasswordPage> createState() =>
      _CustomerForgotPasswordPageState();
}

class _CustomerForgotPasswordPageState
    extends State<CustomerForgotPasswordPage> {
  final _formKey = GlobalKey<FormState>();
  final _phone = TextEditingController();

  @override
  void dispose() {
    _phone.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(),
    body: SafeArea(
      child: LayoutBuilder(
        builder:
            (context, constraints) => SingleChildScrollView(
              child: ConstrainedBox(
                constraints: BoxConstraints(minHeight: constraints.maxHeight),
                child: IntrinsicHeight(
                  child: Form(
                    key: _formKey,
                    child: Padding(
                      padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: <Widget>[
                          Text(
                            'forgot_password_title'.tr,
                            style: Theme.of(context).textTheme.headlineSmall,
                          ),
                          const SizedBox(height: 6),
                          Text(
                            'Enter your registered phone number.',
                            style: Theme.of(context).textTheme.bodyMedium
                                ?.copyWith(color: CustomerColors.textMuted),
                          ),
                          const SizedBox(height: 46),
                          Text(
                            'phone'.tr,
                            style: Theme.of(context).textTheme.labelLarge,
                          ),
                          const SizedBox(height: 10),
                          TextFormField(
                            controller: _phone,
                            keyboardType: TextInputType.phone,
                            autofillHints: const <String>[
                              AutofillHints.telephoneNumber,
                            ],
                            decoration: const InputDecoration(
                              labelText: 'Mobile number',
                              hintText: '5012 4567',
                              prefixText: '+965  ',
                              helperText:
                                  'We will send the verification code by SMS.',
                            ),
                            validator:
                                (value) =>
                                    value == null || value.trim().length < 8
                                        ? 'valid_phone_required'.tr
                                        : null,
                          ),
                          const SizedBox(height: 18),
                          const Spacer(),
                          SizedBox(
                            width: double.infinity,
                            child: FilledButton(
                              onPressed: () async {
                                if (!(_formKey.currentState?.validate() ??
                                    false)) {
                                  return;
                                }
                                final controller =
                                    Get.isRegistered<
                                          CustomerAccountController
                                        >()
                                        ? Get.find<CustomerAccountController>()
                                        : null;
                                if (controller != null &&
                                    !await controller.requestReset(
                                      _phone.text.trim(),
                                    )) {
                                  if (mounted) {
                                    Get.snackbar(
                                      'Code not sent',
                                      'Check the phone number and your connection, then try again.',
                                    );
                                  }
                                  return;
                                }
                                Get.to<void>(
                                  () => CustomerOtpVerificationPage(
                                    phone: _phone.text.trim(),
                                  ),
                                );
                              },
                              child: Text('send_verification_code'.tr),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              ),
            ),
      ),
    ),
  );
}

class CustomerOtpVerificationPage extends StatefulWidget {
  const CustomerOtpVerificationPage({required this.phone, super.key});

  final String phone;

  @override
  State<CustomerOtpVerificationPage> createState() =>
      _CustomerOtpVerificationPageState();
}

class _CustomerOtpVerificationPageState
    extends State<CustomerOtpVerificationPage> {
  final _controllers = List<TextEditingController>.generate(
    6,
    (_) => TextEditingController(),
  );
  final _focusNodes = List<FocusNode>.generate(6, (_) => FocusNode());

  bool get _complete => _controllers.every((value) => value.text.isNotEmpty);

  @override
  void dispose() {
    for (final controller in _controllers) {
      controller.dispose();
    }
    for (final node in _focusNodes) {
      node.dispose();
    }
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(),
    body: SafeArea(
      child: ListView(
        padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
        children: <Widget>[
          const _RecoveryIcon(icon: Icons.sms_outlined),
          const SizedBox(height: 24),
          Text(
            'verify_code_title'.tr,
            style: Theme.of(context).textTheme.headlineSmall,
            textAlign: TextAlign.center,
          ),
          const SizedBox(height: 8),
          Text(
            '${'verify_code_subtitle'.tr}\n${_maskedPhone(widget.phone)}',
            style: Theme.of(
              context,
            ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
            textAlign: TextAlign.center,
          ),
          const SizedBox(height: 28),
          Directionality(
            textDirection: TextDirection.ltr,
            child: Row(
              mainAxisAlignment: MainAxisAlignment.center,
              children: List<Widget>.generate(6, (index) {
                return Padding(
                  padding: EdgeInsetsDirectional.only(end: index == 5 ? 0 : 6),
                  child: SizedBox(
                    width: 44,
                    child: TextField(
                      key: ValueKey<String>('otp-$index'),
                      controller: _controllers[index],
                      focusNode: _focusNodes[index],
                      keyboardType: TextInputType.number,
                      autofillHints:
                          index == 0
                              ? const <String>[AutofillHints.oneTimeCode]
                              : null,
                      textAlign: TextAlign.center,
                      maxLength: 1,
                      inputFormatters: <TextInputFormatter>[
                        FilteringTextInputFormatter.digitsOnly,
                      ],
                      decoration: const InputDecoration(counterText: ''),
                      onChanged: (value) {
                        if (value.isNotEmpty && index < 5) {
                          _focusNodes[index + 1].requestFocus();
                        }
                        setState(() {});
                      },
                    ),
                  ),
                );
              }),
            ),
          ),
          const SizedBox(height: 20),
          FilledButton(
            onPressed:
                _complete
                    ? () async {
                      final controller =
                          Get.isRegistered<CustomerAccountController>()
                              ? Get.find<CustomerAccountController>()
                              : null;
                      final code = _controllers.map((item) => item.text).join();
                      if (controller != null &&
                          !await controller.verifyReset(code)) {
                        if (mounted) {
                          Get.snackbar(
                            'Code not verified',
                            'The code may be incorrect or expired. Check it and try again.',
                          );
                        }
                        return;
                      }
                      Get.to<void>(() => const CustomerCreatePasswordPage());
                    }
                    : null,
            child: Text('verify_continue'.tr),
          ),
          const SizedBox(height: 8),
          TextButton(
            onPressed: () async {
              final controller = Get.find<CustomerAccountController>();
              if (!await controller.requestReset(widget.phone)) {
                if (mounted) {
                  Get.snackbar(
                    'request_failed'.tr,
                    controller.errorMessage.value ?? 'request_failed'.tr,
                  );
                }
                return;
              }
              if (mounted) {
                Get.snackbar(
                  'code_sent'.tr,
                  'code_sent_message'.tr,
                  snackPosition: SnackPosition.BOTTOM,
                );
              }
            },
            child: Text('resend_code_sms'.tr),
          ),
          TextButton(
            onPressed: Get.back<void>,
            child: Text('change_phone_number'.tr),
          ),
        ],
      ),
    ),
  );

  String _maskedPhone(String value) {
    final digits = value.replaceAll(RegExp(r'\D'), '');
    if (digits.length <= 4) return value;
    return '${digits.substring(0, 3)} •••• ${digits.substring(digits.length - 3)}';
  }
}

class CustomerCreatePasswordPage extends StatefulWidget {
  const CustomerCreatePasswordPage({super.key});

  @override
  State<CustomerCreatePasswordPage> createState() =>
      _CustomerCreatePasswordPageState();
}

class _CustomerCreatePasswordPageState
    extends State<CustomerCreatePasswordPage> {
  final _formKey = GlobalKey<FormState>();
  final _password = TextEditingController();
  final _confirmation = TextEditingController();

  @override
  void dispose() {
    _password.dispose();
    _confirmation.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(),
    body: SafeArea(
      child: Form(
        key: _formKey,
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
          children: <Widget>[
            const _RecoveryIcon(icon: Icons.password_rounded),
            const SizedBox(height: 24),
            Text(
              'create_password_title'.tr,
              style: Theme.of(context).textTheme.headlineSmall,
              textAlign: TextAlign.center,
            ),
            const SizedBox(height: 8),
            Text(
              'create_password_subtitle'.tr,
              style: Theme.of(
                context,
              ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
              textAlign: TextAlign.center,
            ),
            const SizedBox(height: 28),
            TextFormField(
              controller: _password,
              obscureText: true,
              onChanged: (_) => setState(() {}),
              decoration: InputDecoration(labelText: 'new_password'.tr),
              validator:
                  (value) =>
                      value == null || value.length < 8
                          ? 'password_minimum'.tr
                          : null,
            ),
            const SizedBox(height: 10),
            _PasswordRequirement(
              met: _password.text.length >= 8,
              label: 'At least 8 characters',
            ),
            const SizedBox(height: 6),
            _PasswordRequirement(
              met: RegExp(r'[A-Za-z]').hasMatch(_password.text),
              label: 'Contains a letter',
            ),
            const SizedBox(height: 6),
            _PasswordRequirement(
              met: RegExp(r'\d').hasMatch(_password.text),
              label: 'Contains a number',
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _confirmation,
              obscureText: true,
              decoration: InputDecoration(labelText: 'confirm_password'.tr),
              validator:
                  (value) =>
                      value != _password.text
                          ? 'passwords_do_not_match'.tr
                          : null,
            ),
            const SizedBox(height: 20),
            FilledButton(
              onPressed: () async {
                if (!(_formKey.currentState?.validate() ?? false)) return;
                final controller =
                    Get.isRegistered<CustomerAccountController>()
                        ? Get.find<CustomerAccountController>()
                        : null;
                if (controller != null &&
                    !await controller.completeReset(_password.text)) {
                  if (mounted) {
                    Get.snackbar(
                      'Password not saved',
                      'Check your connection and request a new code if this reset has expired.',
                    );
                  }
                  return;
                }
                Get.until((route) => route.isFirst);
                Get.snackbar(
                  'password_updated'.tr,
                  'password_updated_message'.tr,
                  snackPosition: SnackPosition.BOTTOM,
                );
              },
              child: Text('save_new_password'.tr),
            ),
          ],
        ),
      ),
    ),
  );
}

enum CustomerErrorStateType {
  offline,
  sessionExpired,
  branchClosed,
  serviceUnavailable,
  staffUnavailable,
  invalidCoupon,
  noSlots,
  paymentFailed,
  paymentTimeout,
}

class CustomerErrorStatePage extends StatelessWidget {
  const CustomerErrorStatePage({
    required this.type,
    this.onPrimaryAction,
    super.key,
  });

  final CustomerErrorStateType type;
  final VoidCallback? onPrimaryAction;

  @override
  Widget build(BuildContext context) {
    final config = _config(type);
    if (type == CustomerErrorStateType.invalidCoupon) {
      return _InvalidCouponPage(onPrimaryAction: onPrimaryAction);
    }
    return Scaffold(
      appBar: AppBar(),
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: <Widget>[
              Expanded(
                child: Center(
                  child: Semantics(
                    liveRegion: true,
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      children: <Widget>[
                        Container(
                          width: 100,
                          height: 100,
                          decoration: BoxDecoration(
                            color:
                                config.destructive
                                    ? const Color(0xFFF9E4E5)
                                    : CustomerColors.cream,
                            borderRadius: BorderRadius.circular(28),
                          ),
                          child: Icon(
                            config.icon,
                            size: 38,
                            color:
                                config.destructive
                                    ? CustomerColors.error
                                    : CustomerColors.coffee,
                          ),
                        ),
                        const SizedBox(height: 28),
                        Text(
                          config.title.tr,
                          style: Theme.of(context).textTheme.headlineSmall,
                          textAlign: TextAlign.center,
                        ),
                        const SizedBox(height: 12),
                        Text(
                          config.message.tr,
                          style: Theme.of(context).textTheme.bodyMedium
                              ?.copyWith(color: CustomerColors.textMuted),
                          textAlign: TextAlign.center,
                        ),
                        if (type == CustomerErrorStateType.offline ||
                            type == CustomerErrorStateType.noSlots ||
                            type ==
                                CustomerErrorStateType
                                    .staffUnavailable) ...<Widget>[
                          const SizedBox(height: 10),
                          Text(
                            'Your current selections are safe.',
                            style: Theme.of(context).textTheme.labelLarge
                                ?.copyWith(color: CustomerColors.success),
                            textAlign: TextAlign.center,
                          ),
                        ],
                      ],
                    ),
                  ),
                ),
              ),
              SizedBox(
                width: double.infinity,
                child: FilledButton(
                  onPressed: onPrimaryAction ?? Get.back<void>,
                  child: Text(config.action.tr),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _InvalidCouponPage extends StatelessWidget {
  const _InvalidCouponPage({this.onPrimaryAction});

  final VoidCallback? onPrimaryAction;

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(),
    body: SafeArea(
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: <Widget>[
            Text(
              'Coupon not valid',
              style: Theme.of(context).textTheme.headlineSmall,
            ),
            const SizedBox(height: 6),
            Text(
              'This code is invalid or has expired.',
              style: Theme.of(
                context,
              ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
            ),
            const SizedBox(height: 38),
            Text(
              'Coupon code',
              style: Theme.of(
                context,
              ).textTheme.labelLarge?.copyWith(color: CustomerColors.error),
            ),
            const SizedBox(height: 10),
            const TextField(
              decoration: InputDecoration(
                hintText: 'Coupon code',
                errorText: 'Coupon not valid',
              ),
            ),
            const Spacer(),
            SizedBox(
              width: double.infinity,
              child: FilledButton(
                onPressed: onPrimaryAction ?? Get.back<void>,
                child: const Text('Try another code'),
              ),
            ),
          ],
        ),
      ),
    ),
  );
}

class _RecoveryIcon extends StatelessWidget {
  const _RecoveryIcon({required this.icon});

  final IconData icon;

  @override
  Widget build(BuildContext context) => Center(
    child: Container(
      width: 88,
      height: 88,
      decoration: const BoxDecoration(
        color: CustomerColors.cream,
        shape: BoxShape.circle,
      ),
      child: Icon(icon, size: 44, color: CustomerColors.coffee),
    ),
  );
}

class _PasswordRequirement extends StatelessWidget {
  const _PasswordRequirement({required this.met, required this.label});

  final bool met;
  final String label;

  @override
  Widget build(BuildContext context) => Row(
    children: <Widget>[
      Icon(
        met ? Icons.check_circle_rounded : Icons.circle_outlined,
        size: 18,
        color: met ? CustomerColors.success : CustomerColors.textMuted,
      ),
      const SizedBox(width: 8),
      Text(
        label,
        style: Theme.of(context).textTheme.bodySmall?.copyWith(
          color: met ? CustomerColors.success : CustomerColors.textMuted,
        ),
      ),
    ],
  );
}

class _ErrorConfig {
  const _ErrorConfig({
    required this.icon,
    required this.title,
    required this.message,
    required this.action,
    this.destructive = false,
  });

  final IconData icon;
  final String title;
  final String message;
  final String action;
  final bool destructive;
}

_ErrorConfig _config(CustomerErrorStateType type) => switch (type) {
  CustomerErrorStateType.offline => const _ErrorConfig(
    icon: Icons.wifi_off_rounded,
    title: 'offline_title',
    message: 'offline_message',
    action: 'retry',
  ),
  CustomerErrorStateType.sessionExpired => const _ErrorConfig(
    icon: Icons.lock_clock_outlined,
    title: 'session_expired_title',
    message: 'session_expired_message',
    action: 'sign_in',
  ),
  CustomerErrorStateType.branchClosed => const _ErrorConfig(
    icon: Icons.storefront_outlined,
    title: 'branch_closed_title',
    message: 'branch_closed_message',
    action: 'choose_another_branch',
  ),
  CustomerErrorStateType.serviceUnavailable => const _ErrorConfig(
    icon: Icons.content_cut_rounded,
    title: 'service_unavailable_title',
    message: 'service_unavailable_message',
    action: 'browse_services_action',
  ),
  CustomerErrorStateType.staffUnavailable => const _ErrorConfig(
    icon: Icons.person_off_outlined,
    title: 'staff_unavailable_title',
    message: 'staff_unavailable_message',
    action: 'choose_another_stylist',
  ),
  CustomerErrorStateType.invalidCoupon => const _ErrorConfig(
    icon: Icons.local_offer_outlined,
    title: 'invalid_coupon_title',
    message: 'invalid_coupon_message',
    action: 'try_another_code',
    destructive: true,
  ),
  CustomerErrorStateType.noSlots => const _ErrorConfig(
    icon: Icons.event_busy_outlined,
    title: 'no_slots_title',
    message: 'no_slots_message',
    action: 'choose_another_date',
  ),
  CustomerErrorStateType.paymentFailed => const _ErrorConfig(
    icon: Icons.credit_card_off_outlined,
    title: 'payment_failed_title',
    message: 'payment_failed_message',
    action: 'retry_payment',
    destructive: true,
  ),
  CustomerErrorStateType.paymentTimeout => const _ErrorConfig(
    icon: Icons.timer_off_outlined,
    title: 'payment_timeout_title',
    message: 'payment_timeout_message',
    action: 'retry_payment',
    destructive: true,
  ),
};
