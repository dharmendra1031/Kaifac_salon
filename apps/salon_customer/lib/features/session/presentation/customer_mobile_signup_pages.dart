import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:get/get.dart';

import '../../../app/customer_branding_controller.dart';
import '../../../app/customer_theme.dart';
import '../domain/customer_session_repository.dart';
import 'customer_session_controller.dart';

class CustomerMobileSignupPage extends StatefulWidget {
  const CustomerMobileSignupPage({super.key});

  @override
  State<CustomerMobileSignupPage> createState() => _CustomerMobileSignupPageState();
}

class _CustomerMobileSignupPageState extends State<CustomerMobileSignupPage> {
  final _formKey = GlobalKey<FormState>();
  final _mobile = TextEditingController();
  bool _submitting = false;

  CustomerSessionController get _session => Get.find<CustomerSessionController>();

  @override
  void initState() {
    super.initState();
    _session.clearAuthenticationError();
  }

  @override
  void dispose() {
    _mobile.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => _SignupPageShell(
    title: 'Create account',
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: <Widget>[
        const _SignupHero(
          step: 'STEP 1 OF 3',
          icon: Icons.phone_iphone_rounded,
          title: 'Verify your mobile',
          subtitle:
              'Enter the mobile number you want to use for your salon account. We will send a secure 6-digit OTP.',
        ),
        const SizedBox(height: 28),
        _SignupCard(
          child: Form(
            key: _formKey,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: <Widget>[
                Text(
                  'Mobile number',
                  style: Theme.of(context).textTheme.titleMedium,
                ),
                const SizedBox(height: 6),
                Text(
                  'Use your local number or include the country code.',
                  style: Theme.of(context).textTheme.bodySmall?.copyWith(
                    color: CustomerColors.textMuted,
                  ),
                ),
                const SizedBox(height: 14),
                TextFormField(
                  key: const ValueKey<String>('signup-mobile'),
                  controller: _mobile,
                  keyboardType: TextInputType.phone,
                  textInputAction: TextInputAction.done,
                  autofillHints: const <String>[AutofillHints.telephoneNumber],
                  inputFormatters: <TextInputFormatter>[
                    FilteringTextInputFormatter.allow(RegExp(r'[0-9+()\-\s]')),
                  ],
                  decoration: const InputDecoration(
                    hintText: '+965 5000 0000',
                    prefixIcon: Icon(Icons.phone_outlined),
                  ),
                  validator: (value) {
                    final digits = (value ?? '').replaceAll(RegExp(r'\D'), '');
                    if (digits.length < 8) return 'Enter a valid mobile number';
                    return null;
                  },
                  onChanged: (_) => _session.clearAuthenticationError(),
                  onFieldSubmitted: (_) => _submitting ? null : _send(),
                ),
                const SizedBox(height: 14),
                const _SignupInfoRow(
                  icon: Icons.lock_clock_outlined,
                  text: 'OTP is valid for 10 minutes and can be resent after 30 seconds.',
                ),
                const SizedBox(height: 18),
                _SignupError(controller: _session),
                const SizedBox(height: 16),
                FilledButton(
                  onPressed: _submitting ? null : _send,
                  child: _ButtonContent(
                    loading: _submitting,
                    label: 'Send OTP',
                    icon: Icons.arrow_forward_rounded,
                  ),
                ),
              ],
            ),
          ),
        ),
        const SizedBox(height: 18),
        Text(
          'By continuing, you confirm that this mobile number belongs to you and can receive verification messages.',
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.bodySmall?.copyWith(
            color: CustomerColors.textMuted,
            height: 1.5,
          ),
        ),
      ],
    ),
  );

  Future<void> _send() async {
    if (_submitting || !(_formKey.currentState?.validate() ?? false)) return;
    FocusManager.instance.primaryFocus?.unfocus();
    setState(() => _submitting = true);
    try {
      final branding = Get.find<CustomerBrandingController>();
      final salonCode = branding.salonCode.value.trim();
      if (salonCode.isEmpty) {
        _session.authenticationError.value =
            'Salon configuration is unavailable. Please restart the app.';
        return;
      }

      final challenge = await _session.requestSignupOtp(salonCode, _mobile.text);
      if (!mounted || challenge == null) return;
      Get.to<void>(
        () => CustomerSignupOtpPage(
          salonCode: salonCode,
          mobile: _mobile.text.trim(),
          challenge: challenge,
        ),
      );
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }
}

class CustomerSignupOtpPage extends StatefulWidget {
  const CustomerSignupOtpPage({
    required this.salonCode,
    required this.mobile,
    required this.challenge,
    super.key,
  });

  final String salonCode;
  final String mobile;
  final CustomerSignupOtpChallenge challenge;

  @override
  State<CustomerSignupOtpPage> createState() => _CustomerSignupOtpPageState();
}

class _CustomerSignupOtpPageState extends State<CustomerSignupOtpPage> {
  final _code = TextEditingController();
  late CustomerSignupOtpChallenge _challenge;
  Timer? _timer;
  int _resendSeconds = 0;
  int _expirySeconds = 0;
  bool _submitting = false;

  CustomerSessionController get _session => Get.find<CustomerSessionController>();

  @override
  void initState() {
    super.initState();
    _session.clearAuthenticationError();
    _challenge = widget.challenge;
    _applyLocalTestCode();
    _startCountdowns();
  }

  @override
  void dispose() {
    _timer?.cancel();
    _code.dispose();
    super.dispose();
  }

  void _applyLocalTestCode() {
    final testCode = _challenge.testCode?.trim();
    if (testCode != null && testCode.length == 6) {
      _code.text = testCode;
      _code.selection = TextSelection.collapsed(offset: testCode.length);
    }
  }

  void _startCountdowns() {
    _timer?.cancel();

    void refresh() {
      if (!mounted) return;
      final now = DateTime.now().toUtc();
      final resend = _challenge.resendAvailableAtUtc.difference(now).inSeconds;
      final expiry = _challenge.expiresAtUtc.difference(now).inSeconds;
      setState(() {
        _resendSeconds = resend > 0 ? resend + 1 : 0;
        _expirySeconds = expiry > 0 ? expiry + 1 : 0;
      });
      if (resend <= 0 && expiry <= 0) _timer?.cancel();
    }

    refresh();
    _timer = Timer.periodic(const Duration(seconds: 1), (_) => refresh());
  }

  String get _expiryLabel {
    final minutes = _expirySeconds ~/ 60;
    final seconds = _expirySeconds % 60;
    return '$minutes:${seconds.toString().padLeft(2, '0')}';
  }

  @override
  Widget build(BuildContext context) => _SignupPageShell(
    title: 'Verify mobile',
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: <Widget>[
        _SignupHero(
          step: 'STEP 2 OF 3',
          icon: Icons.mark_email_read_outlined,
          title: 'Enter verification code',
          subtitle: 'We sent a 6-digit OTP to ${widget.mobile}.',
        ),
        const SizedBox(height: 28),
        _SignupCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: <Widget>[
              Row(
                children: <Widget>[
                  Expanded(
                    child: Text(
                      'One-time password',
                      style: Theme.of(context).textTheme.titleMedium,
                    ),
                  ),
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                    decoration: BoxDecoration(
                      color: _expirySeconds > 0
                          ? CustomerColors.cream
                          : const Color(0xFFFDECEC),
                      borderRadius: BorderRadius.circular(999),
                    ),
                    child: Text(
                      _expirySeconds > 0 ? 'Expires in $_expiryLabel' : 'Expired',
                      style: Theme.of(context).textTheme.labelMedium?.copyWith(
                        color: _expirySeconds > 0
                            ? CustomerColors.espresso
                            : CustomerColors.error,
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 16),
              TextField(
                key: const ValueKey<String>('signup-otp'),
                controller: _code,
                autofocus: _challenge.testCode?.isEmpty ?? true,
                keyboardType: TextInputType.number,
                textInputAction: TextInputAction.done,
                maxLength: 6,
                textAlign: TextAlign.center,
                style: const TextStyle(
                  fontSize: 28,
                  fontWeight: FontWeight.w800,
                  letterSpacing: 10,
                  color: CustomerColors.espresso,
                ),
                inputFormatters: <TextInputFormatter>[
                  FilteringTextInputFormatter.digitsOnly,
                  LengthLimitingTextInputFormatter(6),
                ],
                autofillHints: const <String>[AutofillHints.oneTimeCode],
                decoration: const InputDecoration(
                  counterText: '',
                  hintText: '••••••',
                  contentPadding: EdgeInsets.symmetric(horizontal: 20, vertical: 18),
                ),
                onChanged: (_) {
                  _session.clearAuthenticationError();
                  setState(() {});
                },
                onSubmitted: (_) {
                  if (_code.text.length == 6 && !_submitting) _verify();
                },
              ),
              if (_challenge.testCode?.isNotEmpty == true) ...<Widget>[
                const SizedBox(height: 14),
                _LocalOtpBanner(
                  code: _challenge.testCode!,
                  onUse: () {
                    _code.text = _challenge.testCode!;
                    _code.selection = TextSelection.collapsed(offset: _code.text.length);
                    setState(() {});
                  },
                ),
              ],
              const SizedBox(height: 16),
              _SignupError(controller: _session),
              const SizedBox(height: 16),
              FilledButton(
                onPressed: _submitting || _code.text.length != 6 || _expirySeconds <= 0
                    ? null
                    : _verify,
                child: _ButtonContent(
                  loading: _submitting,
                  label: 'Verify & continue',
                  icon: Icons.verified_outlined,
                ),
              ),
              const SizedBox(height: 8),
              TextButton(
                onPressed: _submitting || _resendSeconds > 0 ? null : _resend,
                child: Text(
                  _resendSeconds > 0
                      ? 'Resend OTP in ${_resendSeconds}s'
                      : 'Resend OTP',
                ),
              ),
            ],
          ),
        ),
        const SizedBox(height: 16),
        TextButton.icon(
          onPressed: _submitting ? null : () => Get.back<void>(),
          icon: const Icon(Icons.edit_outlined, size: 18),
          label: const Text('Change mobile number'),
        ),
      ],
    ),
  );

  Future<void> _resend() async {
    if (_submitting) return;
    setState(() => _submitting = true);
    try {
      final next = await _session.requestSignupOtp(widget.salonCode, widget.mobile);
      if (!mounted || next == null) return;
      setState(() {
        _challenge = next;
        _code.clear();
      });
      _applyLocalTestCode();
      _startCountdowns();
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  Future<void> _verify() async {
    if (_submitting || _code.text.length != 6) return;
    FocusManager.instance.primaryFocus?.unfocus();
    setState(() => _submitting = true);
    try {
      final token = await _session.verifySignupOtp(
        _challenge.challengeId,
        _code.text,
      );
      if (!mounted || token == null) return;
      Get.to<void>(
        () => CustomerSignupProfilePage(
          challengeId: _challenge.challengeId,
          registrationToken: token,
          mobile: widget.mobile,
        ),
      );
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }
}

class CustomerSignupProfilePage extends StatefulWidget {
  const CustomerSignupProfilePage({
    required this.challengeId,
    required this.registrationToken,
    required this.mobile,
    super.key,
  });

  final String challengeId;
  final String registrationToken;
  final String mobile;

  @override
  State<CustomerSignupProfilePage> createState() => _CustomerSignupProfilePageState();
}

class _CustomerSignupProfilePageState extends State<CustomerSignupProfilePage> {
  final _formKey = GlobalKey<FormState>();
  final _password = TextEditingController();
  final _confirm = TextEditingController();
  final _name = TextEditingController();
  final _whatsApp = TextEditingController();
  final _email = TextEditingController();
  String? _gender;
  DateTime? _dob;
  bool _submitting = false;
  bool _showPassword = false;
  bool _showConfirm = false;
  bool _showOptionalDetails = false;

  CustomerSessionController get _session => Get.find<CustomerSessionController>();

  @override
  void initState() {
    super.initState();
    _session.clearAuthenticationError();
  }

  @override
  void dispose() {
    for (final controller in <TextEditingController>[
      _password,
      _confirm,
      _name,
      _whatsApp,
      _email,
    ]) {
      controller.dispose();
    }
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => _SignupPageShell(
    title: 'Complete account',
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: <Widget>[
        const _SignupHero(
          step: 'STEP 3 OF 3',
          icon: Icons.person_add_alt_1_rounded,
          title: 'Secure your account',
          subtitle:
              'Create a password. You can add profile details now or complete them later from your account.',
        ),
        const SizedBox(height: 28),
        _SignupCard(
          child: Form(
            key: _formKey,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: <Widget>[
                _VerifiedMobileBadge(mobile: widget.mobile),
                const SizedBox(height: 22),
                TextFormField(
                  key: const ValueKey<String>('signup-password'),
                  controller: _password,
                  obscureText: !_showPassword,
                  textInputAction: TextInputAction.next,
                  autofillHints: const <String>[AutofillHints.newPassword],
                  decoration: InputDecoration(
                    labelText: 'Password',
                    prefixIcon: const Icon(Icons.lock_outline_rounded),
                    suffixIcon: IconButton(
                      onPressed: () => setState(() => _showPassword = !_showPassword),
                      icon: Icon(
                        _showPassword ? Icons.visibility_off_outlined : Icons.visibility_outlined,
                      ),
                    ),
                  ),
                  validator: (value) => (value ?? '').length < 8
                      ? 'Password must contain at least 8 characters'
                      : null,
                  onChanged: (_) => _session.clearAuthenticationError(),
                ),
                const SizedBox(height: 14),
                TextFormField(
                  controller: _confirm,
                  obscureText: !_showConfirm,
                  textInputAction: TextInputAction.done,
                  autofillHints: const <String>[AutofillHints.newPassword],
                  decoration: InputDecoration(
                    labelText: 'Confirm password',
                    prefixIcon: const Icon(Icons.lock_reset_rounded),
                    suffixIcon: IconButton(
                      onPressed: () => setState(() => _showConfirm = !_showConfirm),
                      icon: Icon(
                        _showConfirm ? Icons.visibility_off_outlined : Icons.visibility_outlined,
                      ),
                    ),
                  ),
                  validator: (value) => value != _password.text
                      ? 'Passwords do not match'
                      : null,
                ),
                const SizedBox(height: 18),
                InkWell(
                  onTap: () => setState(() => _showOptionalDetails = !_showOptionalDetails),
                  borderRadius: BorderRadius.circular(12),
                  child: Container(
                    padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
                    decoration: BoxDecoration(
                      color: CustomerColors.cream,
                      borderRadius: BorderRadius.circular(12),
                      border: Border.all(color: CustomerColors.border),
                    ),
                    child: Row(
                      children: <Widget>[
                        const Icon(Icons.badge_outlined, color: CustomerColors.coffee),
                        const SizedBox(width: 10),
                        const Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: <Widget>[
                              Text(
                                'Optional profile details',
                                style: TextStyle(fontWeight: FontWeight.w700),
                              ),
                              SizedBox(height: 2),
                              Text(
                                'Name, WhatsApp, email, gender and date of birth',
                                style: TextStyle(
                                  color: CustomerColors.textMuted,
                                  fontSize: 12,
                                ),
                              ),
                            ],
                          ),
                        ),
                        Icon(
                          _showOptionalDetails
                              ? Icons.keyboard_arrow_up_rounded
                              : Icons.keyboard_arrow_down_rounded,
                        ),
                      ],
                    ),
                  ),
                ),
                AnimatedCrossFade(
                  duration: const Duration(milliseconds: 220),
                  crossFadeState: _showOptionalDetails
                      ? CrossFadeState.showSecond
                      : CrossFadeState.showFirst,
                  firstChild: const SizedBox.shrink(),
                  secondChild: Padding(
                    padding: const EdgeInsets.only(top: 16),
                    child: Column(
                      children: <Widget>[
                        TextFormField(
                          controller: _name,
                          textCapitalization: TextCapitalization.words,
                          decoration: const InputDecoration(
                            labelText: 'Full name',
                            prefixIcon: Icon(Icons.person_outline_rounded),
                          ),
                          validator: (value) => (value ?? '').trim().length > 160
                              ? 'Name cannot exceed 160 characters'
                              : null,
                        ),
                        const SizedBox(height: 12),
                        TextFormField(
                          controller: _whatsApp,
                          keyboardType: TextInputType.phone,
                          decoration: const InputDecoration(
                            labelText: 'WhatsApp number',
                            prefixIcon: Icon(Icons.chat_outlined),
                          ),
                        ),
                        const SizedBox(height: 12),
                        TextFormField(
                          controller: _email,
                          keyboardType: TextInputType.emailAddress,
                          decoration: const InputDecoration(
                            labelText: 'Email',
                            prefixIcon: Icon(Icons.email_outlined),
                          ),
                          validator: (value) {
                            final text = (value ?? '').trim();
                            if (text.isEmpty) return null;
                            if (!RegExp(r'^[^@\s]+@[^@\s]+\.[^@\s]+$').hasMatch(text)) {
                              return 'Enter a valid email address';
                            }
                            return null;
                          },
                        ),
                        const SizedBox(height: 12),
                        DropdownButtonFormField<String>(
                          initialValue: _gender,
                          decoration: const InputDecoration(
                            labelText: 'Gender',
                            prefixIcon: Icon(Icons.people_outline_rounded),
                          ),
                          items: const <DropdownMenuItem<String>>[
                            DropdownMenuItem(value: 'MALE', child: Text('Male')),
                            DropdownMenuItem(value: 'FEMALE', child: Text('Female')),
                            DropdownMenuItem(value: 'OTHER', child: Text('Other')),
                            DropdownMenuItem(
                              value: 'PREFER_NOT_TO_SAY',
                              child: Text('Prefer not to say'),
                            ),
                          ],
                          onChanged: (value) => setState(() => _gender = value),
                        ),
                        const SizedBox(height: 12),
                        OutlinedButton.icon(
                          onPressed: _selectDateOfBirth,
                          icon: const Icon(Icons.cake_outlined),
                          label: Text(
                            _dob == null
                                ? 'Add date of birth'
                                : MaterialLocalizations.of(context).formatMediumDate(_dob!),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 18),
                _SignupError(controller: _session),
                const SizedBox(height: 16),
                FilledButton(
                  onPressed: _submitting ? null : _complete,
                  child: _ButtonContent(
                    loading: _submitting,
                    label: 'Create account & sign in',
                    icon: Icons.login_rounded,
                  ),
                ),
                if (!_showOptionalDetails) ...<Widget>[
                  const SizedBox(height: 8),
                  Text(
                    'Optional details are skipped. You can add them later from Profile.',
                    textAlign: TextAlign.center,
                    style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: CustomerColors.textMuted,
                    ),
                  ),
                ],
              ],
            ),
          ),
        ),
      ],
    ),
  );

  Future<void> _selectDateOfBirth() async {
    final now = DateTime.now();
    final value = await showDatePicker(
      context: context,
      firstDate: DateTime(1900),
      lastDate: now,
      initialDate: _dob ?? DateTime(now.year - 25, now.month, now.day),
    );
    if (value != null && mounted) setState(() => _dob = value);
  }

  Future<void> _complete() async {
    if (_submitting || !(_formKey.currentState?.validate() ?? false)) return;
    FocusManager.instance.primaryFocus?.unfocus();
    setState(() => _submitting = true);
    try {
      final ok = await _session.completeMobileSignup(
        CustomerMobileSignupDraft(
          challengeId: widget.challengeId,
          registrationToken: widget.registrationToken,
          password: _password.text,
          fullName: _name.text,
          whatsApp: _whatsApp.text,
          email: _email.text,
          gender: _gender,
          dateOfBirth: _dob,
        ),
      );
      if (!mounted || !ok) return;
      Get.until((route) => route.isFirst);
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }
}

class _SignupPageShell extends StatelessWidget {
  const _SignupPageShell({required this.title, required this.child});

  final String title;
  final Widget child;

  @override
  Widget build(BuildContext context) => Scaffold(
    backgroundColor: const Color(0xFFF7F9FD),
    appBar: AppBar(
      title: Text(title),
      backgroundColor: const Color(0xFFF7F9FD),
    ),
    body: SafeArea(
      top: false,
      child: DecoratedBox(
        decoration: const BoxDecoration(
          gradient: LinearGradient(
            begin: Alignment.topCenter,
            end: Alignment.bottomCenter,
            colors: <Color>[Color(0xFFF7F9FD), Colors.white],
          ),
        ),
        child: Center(
          alignment: Alignment.topCenter,
          child: SingleChildScrollView(
            keyboardDismissBehavior: ScrollViewKeyboardDismissBehavior.onDrag,
            padding: const EdgeInsets.fromLTRB(20, 12, 20, 36),
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 540),
              child: child,
            ),
          ),
        ),
      ),
    ),
  );
}

class _SignupHero extends StatelessWidget {
  const _SignupHero({
    required this.step,
    required this.icon,
    required this.title,
    required this.subtitle,
  });

  final String step;
  final IconData icon;
  final String title;
  final String subtitle;

  @override
  Widget build(BuildContext context) => Column(
    children: <Widget>[
      Container(
        width: 68,
        height: 68,
        decoration: BoxDecoration(
          gradient: const LinearGradient(
            begin: Alignment.topLeft,
            end: Alignment.bottomRight,
            colors: <Color>[CustomerColors.espresso, CustomerColors.coffee],
          ),
          borderRadius: BorderRadius.circular(22),
          boxShadow: const <BoxShadow>[
            BoxShadow(
              color: Color(0x302962FF),
              blurRadius: 22,
              offset: Offset(0, 10),
            ),
          ],
        ),
        child: Icon(icon, color: Colors.white, size: 32),
      ),
      const SizedBox(height: 18),
      Text(
        step,
        style: Theme.of(context).textTheme.labelMedium?.copyWith(
          color: CustomerColors.coffee,
          fontWeight: FontWeight.w800,
          letterSpacing: 1.2,
        ),
      ),
      const SizedBox(height: 7),
      Text(
        title,
        textAlign: TextAlign.center,
        style: Theme.of(context).textTheme.headlineSmall?.copyWith(
          color: CustomerColors.espresso,
          fontWeight: FontWeight.w800,
        ),
      ),
      const SizedBox(height: 8),
      Text(
        subtitle,
        textAlign: TextAlign.center,
        style: Theme.of(context).textTheme.bodyMedium?.copyWith(
          color: CustomerColors.textMuted,
          height: 1.55,
        ),
      ),
    ],
  );
}

class _SignupCard extends StatelessWidget {
  const _SignupCard({required this.child});

  final Widget child;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.all(20),
    decoration: BoxDecoration(
      color: Colors.white,
      borderRadius: BorderRadius.circular(20),
      border: Border.all(color: CustomerColors.border),
      boxShadow: const <BoxShadow>[
        BoxShadow(
          color: Color(0x10122F69),
          blurRadius: 28,
          offset: Offset(0, 12),
        ),
      ],
    ),
    child: child,
  );
}

class _SignupError extends StatelessWidget {
  const _SignupError({required this.controller});

  final CustomerSessionController controller;

  @override
  Widget build(BuildContext context) => Obx(() {
    final error = controller.authenticationError.value?.trim();
    if (error == null || error.isEmpty) return const SizedBox.shrink();
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.all(13),
      decoration: BoxDecoration(
        color: const Color(0xFFFFF1F0),
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: const Color(0xFFF7B5AF)),
      ),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: <Widget>[
          const Icon(Icons.error_outline_rounded, color: CustomerColors.error, size: 20),
          const SizedBox(width: 9),
          Expanded(
            child: Text(
              error,
              style: Theme.of(context).textTheme.bodySmall?.copyWith(
                color: CustomerColors.error,
                fontWeight: FontWeight.w600,
              ),
            ),
          ),
        ],
      ),
    );
  });
}

class _SignupInfoRow extends StatelessWidget {
  const _SignupInfoRow({required this.icon, required this.text});

  final IconData icon;
  final String text;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.all(12),
    decoration: BoxDecoration(
      color: CustomerColors.cream,
      borderRadius: BorderRadius.circular(12),
    ),
    child: Row(
      children: <Widget>[
        Icon(icon, size: 19, color: CustomerColors.coffee),
        const SizedBox(width: 9),
        Expanded(
          child: Text(
            text,
            style: Theme.of(context).textTheme.bodySmall?.copyWith(
              color: CustomerColors.espresso,
              height: 1.45,
            ),
          ),
        ),
      ],
    ),
  );
}

class _ButtonContent extends StatelessWidget {
  const _ButtonContent({
    required this.loading,
    required this.label,
    required this.icon,
  });

  final bool loading;
  final String label;
  final IconData icon;

  @override
  Widget build(BuildContext context) => SizedBox(
    height: 22,
    child: Row(
      mainAxisAlignment: MainAxisAlignment.center,
      children: <Widget>[
        if (loading)
          const SizedBox.square(
            dimension: 19,
            child: CircularProgressIndicator(
              strokeWidth: 2.2,
              color: Colors.white,
            ),
          )
        else
          Icon(icon, size: 19),
        const SizedBox(width: 9),
        Text(label),
      ],
    ),
  );
}

class _LocalOtpBanner extends StatelessWidget {
  const _LocalOtpBanner({required this.code, required this.onUse});

  final String code;
  final VoidCallback onUse;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.fromLTRB(14, 12, 10, 12),
    decoration: BoxDecoration(
      color: const Color(0xFFFFF8E8),
      borderRadius: BorderRadius.circular(12),
      border: Border.all(color: const Color(0xFFE8CF94)),
    ),
    child: Row(
      children: <Widget>[
        const Icon(Icons.science_outlined, color: Color(0xFF9A6A14), size: 20),
        const SizedBox(width: 9),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: <Widget>[
              const Text(
                'Local test OTP',
                style: TextStyle(
                  color: Color(0xFF7B5515),
                  fontSize: 11,
                  fontWeight: FontWeight.w700,
                ),
              ),
              const SizedBox(height: 2),
              Text(
                code,
                style: const TextStyle(
                  color: Color(0xFF5E400F),
                  fontSize: 18,
                  fontWeight: FontWeight.w900,
                  letterSpacing: 3,
                ),
              ),
            ],
          ),
        ),
        TextButton(
          onPressed: () async {
            await Clipboard.setData(ClipboardData(text: code));
            onUse();
          },
          child: const Text('Use code'),
        ),
      ],
    ),
  );
}

class _VerifiedMobileBadge extends StatelessWidget {
  const _VerifiedMobileBadge({required this.mobile});

  final String mobile;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.all(13),
    decoration: BoxDecoration(
      color: const Color(0xFFECF8F2),
      borderRadius: BorderRadius.circular(12),
      border: Border.all(color: const Color(0xFFB6DFC9)),
    ),
    child: Row(
      children: <Widget>[
        const Icon(Icons.verified_rounded, color: CustomerColors.success, size: 22),
        const SizedBox(width: 10),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: <Widget>[
              const Text(
                'Mobile verified',
                style: TextStyle(
                  color: CustomerColors.success,
                  fontSize: 12,
                  fontWeight: FontWeight.w800,
                ),
              ),
              const SizedBox(height: 2),
              Text(
                mobile,
                style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                  fontWeight: FontWeight.w700,
                ),
              ),
            ],
          ),
        ),
      ],
    ),
  );
}
