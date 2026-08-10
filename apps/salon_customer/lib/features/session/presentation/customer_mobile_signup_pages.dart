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
  bool _busy = false;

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
  Widget build(BuildContext context) => _SignupShell(
    title: 'Create account',
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: <Widget>[
        const _SignupHero(
          step: 'STEP 1 OF 3',
          icon: Icons.phone_iphone_rounded,
          title: 'Verify your mobile',
          subtitle:
              'Enter the mobile number you want to use for your salon account.',
        ),
        const SizedBox(height: 26),
        _SignupCard(
          child: Form(
            key: _formKey,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: <Widget>[
                Text(
                  'Mobile number',
                  style: Theme.of(context).textTheme.titleMedium?.copyWith(
                    color: CustomerColors.espresso,
                    fontWeight: FontWeight.w800,
                  ),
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
                    return digits.length < 8 ? 'Enter a valid mobile number' : null;
                  },
                  onChanged: (_) => _session.clearAuthenticationError(),
                  onFieldSubmitted: (_) {
                    if (!_busy) _sendOtp();
                  },
                ),
                const SizedBox(height: 14),
                const _InfoBox(
                  icon: Icons.shield_outlined,
                  text:
                      'We use this number only to verify and secure your customer account.',
                ),
                const SizedBox(height: 16),
                _SignupError(session: _session),
                const SizedBox(height: 16),
                FilledButton(
                  onPressed: _busy ? null : _sendOtp,
                  child: _ButtonLabel(
                    busy: _busy,
                    icon: Icons.arrow_forward_rounded,
                    text: 'Send OTP',
                  ),
                ),
              ],
            ),
          ),
        ),
      ],
    ),
  );

  Future<void> _sendOtp() async {
    if (_busy || !(_formKey.currentState?.validate() ?? false)) return;
    FocusManager.instance.primaryFocus?.unfocus();
    setState(() => _busy = true);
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
      if (mounted) setState(() => _busy = false);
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
  bool _busy = false;

  CustomerSessionController get _session => Get.find<CustomerSessionController>();

  @override
  void initState() {
    super.initState();
    _session.clearAuthenticationError();
    _challenge = widget.challenge;
    _fillTestCode();
    _startTimer();
  }

  @override
  void dispose() {
    _timer?.cancel();
    _code.dispose();
    super.dispose();
  }

  void _fillTestCode() {
    final code = _challenge.testCode?.trim();
    if (code != null && code.length == 6) {
      _code.text = code;
      _code.selection = TextSelection.collapsed(offset: code.length);
    }
  }

  void _startTimer() {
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

  String get _expiryText {
    final minutes = _expirySeconds ~/ 60;
    final seconds = _expirySeconds % 60;
    return '$minutes:${seconds.toString().padLeft(2, '0')}';
  }

  @override
  Widget build(BuildContext context) => _SignupShell(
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
        const SizedBox(height: 26),
        _SignupCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: <Widget>[
              Row(
                children: <Widget>[
                  Expanded(
                    child: Text(
                      'One-time password',
                      style: Theme.of(context).textTheme.titleMedium?.copyWith(
                        color: CustomerColors.espresso,
                        fontWeight: FontWeight.w800,
                      ),
                    ),
                  ),
                  _TimeBadge(
                    text: _expirySeconds > 0 ? _expiryText : 'Expired',
                    expired: _expirySeconds <= 0,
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
                inputFormatters: const <TextInputFormatter>[],
                style: const TextStyle(
                  color: CustomerColors.espresso,
                  fontSize: 27,
                  fontWeight: FontWeight.w900,
                  letterSpacing: 9,
                ),
                decoration: const InputDecoration(
                  counterText: '',
                  hintText: '••••••',
                  contentPadding: EdgeInsets.symmetric(vertical: 18),
                ),
                onChanged: (_) {
                  _session.clearAuthenticationError();
                  setState(() {});
                },
                onSubmitted: (_) {
                  if (_code.text.length == 6 && !_busy) _verify();
                },
              ),
              if (_challenge.testCode?.isNotEmpty == true) ...<Widget>[
                const SizedBox(height: 12),
                _TestOtpBanner(
                  code: _challenge.testCode!,
                  onUse: () {
                    _code.text = _challenge.testCode!;
                    _code.selection = TextSelection.collapsed(
                      offset: _code.text.length,
                    );
                    setState(() {});
                  },
                ),
              ],
              const SizedBox(height: 14),
              _SignupError(session: _session),
              const SizedBox(height: 16),
              FilledButton(
                onPressed: _busy ||
                        _code.text.length != 6 ||
                        _expirySeconds <= 0
                    ? null
                    : _verify,
                child: _ButtonLabel(
                  busy: _busy,
                  icon: Icons.verified_outlined,
                  text: 'Verify & continue',
                ),
              ),
              const SizedBox(height: 8),
              TextButton(
                onPressed: _busy || _resendSeconds > 0 ? null : _resend,
                child: Text(
                  _resendSeconds > 0
                      ? 'Resend OTP in ${_resendSeconds}s'
                      : 'Resend OTP',
                ),
              ),
            ],
          ),
        ),
        const SizedBox(height: 10),
        TextButton.icon(
          onPressed: _busy ? null : () => Get.back<void>(),
          icon: const Icon(Icons.edit_outlined, size: 18),
          label: const Text('Change mobile number'),
        ),
      ],
    ),
  );

  Future<void> _resend() async {
    if (_busy) return;
    setState(() => _busy = true);
    try {
      final next = await _session.requestSignupOtp(widget.salonCode, widget.mobile);
      if (!mounted || next == null) return;
      _challenge = next;
      _code.clear();
      _fillTestCode();
      _startTimer();
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _verify() async {
    if (_busy || _code.text.length != 6) return;
    FocusManager.instance.primaryFocus?.unfocus();
    setState(() => _busy = true);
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
      if (mounted) setState(() => _busy = false);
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

  bool _busy = false;
  bool _showPassword = false;
  bool _showConfirm = false;
  bool _showOptional = false;
  String? _gender;
  DateTime? _dob;

  CustomerSessionController get _session => Get.find<CustomerSessionController>();

  @override
  void initState() {
    super.initState();
    _session.clearAuthenticationError();
  }

  @override
  void dispose() {
    _password.dispose();
    _confirm.dispose();
    _name.dispose();
    _whatsApp.dispose();
    _email.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => _SignupShell(
    title: 'Complete account',
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: <Widget>[
        const _SignupHero(
          step: 'STEP 3 OF 3',
          icon: Icons.person_add_alt_1_rounded,
          title: 'Secure your account',
          subtitle:
              'Create your password. Profile details can be added now or later.',
        ),
        const SizedBox(height: 26),
        _SignupCard(
          child: Form(
            key: _formKey,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: <Widget>[
                _VerifiedMobile(mobile: widget.mobile),
                const SizedBox(height: 20),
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
                      onPressed: () =>
                          setState(() => _showPassword = !_showPassword),
                      icon: Icon(
                        _showPassword
                            ? Icons.visibility_off_outlined
                            : Icons.visibility_outlined,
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
                  key: const ValueKey<String>('signup-confirm-password'),
                  controller: _confirm,
                  obscureText: !_showConfirm,
                  textInputAction: TextInputAction.done,
                  autofillHints: const <String>[AutofillHints.newPassword],
                  decoration: InputDecoration(
                    labelText: 'Confirm password',
                    prefixIcon: const Icon(Icons.lock_reset_rounded),
                    suffixIcon: IconButton(
                      onPressed: () =>
                          setState(() => _showConfirm = !_showConfirm),
                      icon: Icon(
                        _showConfirm
                            ? Icons.visibility_off_outlined
                            : Icons.visibility_outlined,
                      ),
                    ),
                  ),
                  validator: (value) => value != _password.text
                      ? 'Passwords do not match'
                      : null,
                ),
                const SizedBox(height: 16),
                OutlinedButton.icon(
                  onPressed: () => setState(() => _showOptional = !_showOptional),
                  icon: Icon(
                    _showOptional
                        ? Icons.keyboard_arrow_up_rounded
                        : Icons.badge_outlined,
                  ),
                  label: Text(
                    _showOptional
                        ? 'Hide optional profile details'
                        : 'Add optional profile details',
                  ),
                ),
                AnimatedCrossFade(
                  duration: const Duration(milliseconds: 220),
                  crossFadeState: _showOptional
                      ? CrossFadeState.showSecond
                      : CrossFadeState.showFirst,
                  firstChild: const SizedBox.shrink(),
                  secondChild: Padding(
                    padding: const EdgeInsets.only(top: 14),
                    child: Column(
                      children: <Widget>[
                        TextFormField(
                          controller: _name,
                          textCapitalization: TextCapitalization.words,
                          decoration: const InputDecoration(
                            labelText: 'Full name',
                            prefixIcon: Icon(Icons.person_outline_rounded),
                          ),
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
                            return RegExp(r'^[^@\s]+@[^@\s]+\.[^@\s]+$')
                                    .hasMatch(text)
                                ? null
                                : 'Enter a valid email address';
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
                            DropdownMenuItem(
                              value: 'FEMALE',
                              child: Text('Female'),
                            ),
                            DropdownMenuItem(value: 'OTHER', child: Text('Other')),
                            DropdownMenuItem(
                              value: 'PREFER_NOT_TO_SAY',
                              child: Text('Prefer not to say'),
                            ),
                          ],
                          onChanged: (value) => setState(() => _gender = value),
                        ),
                        const SizedBox(height: 12),
                        SizedBox(
                          width: double.infinity,
                          child: OutlinedButton.icon(
                            onPressed: _selectDob,
                            icon: const Icon(Icons.cake_outlined),
                            label: Text(
                              _dob == null
                                  ? 'Add date of birth'
                                  : MaterialLocalizations.of(context)
                                      .formatMediumDate(_dob!),
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 16),
                _SignupError(session: _session),
                const SizedBox(height: 16),
                Obx(
                  () => FilledButton(
                    onPressed: _busy || _session.isSubmitting.value
                        ? null
                        : _complete,
                    child: _ButtonLabel(
                      busy: _busy || _session.isSubmitting.value,
                      icon: Icons.login_rounded,
                      text: 'Create account & sign in',
                    ),
                  ),
                ),
              ],
            ),
          ),
        ),
      ],
    ),
  );

  Future<void> _selectDob() async {
    final now = DateTime.now();
    final result = await showDatePicker(
      context: context,
      firstDate: DateTime(1900),
      lastDate: now,
      initialDate: _dob ?? DateTime(now.year - 25, now.month, now.day),
    );
    if (result != null && mounted) setState(() => _dob = result);
  }

  Future<void> _complete() async {
    if (_busy || !(_formKey.currentState?.validate() ?? false)) return;
    FocusManager.instance.primaryFocus?.unfocus();
    setState(() => _busy = true);
    try {
      final success = await _session.completeMobileSignup(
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
      if (!mounted || !success) return;
      Get.until((route) => route.isFirst);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }
}

class _SignupShell extends StatelessWidget {
  const _SignupShell({required this.title, required this.child});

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
        child: Align(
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
        width: 66,
        height: 66,
        decoration: BoxDecoration(
          gradient: const LinearGradient(
            begin: Alignment.topLeft,
            end: Alignment.bottomRight,
            colors: <Color>[CustomerColors.espresso, CustomerColors.coffee],
          ),
          borderRadius: BorderRadius.circular(21),
          boxShadow: const <BoxShadow>[
            BoxShadow(
              color: Color(0x2A2962FF),
              blurRadius: 22,
              offset: Offset(0, 10),
            ),
          ],
        ),
        child: Icon(icon, color: Colors.white, size: 31),
      ),
      const SizedBox(height: 17),
      Text(
        step,
        style: Theme.of(context).textTheme.labelMedium?.copyWith(
          color: CustomerColors.coffee,
          fontWeight: FontWeight.w900,
          letterSpacing: 1.15,
        ),
      ),
      const SizedBox(height: 7),
      Text(
        title,
        textAlign: TextAlign.center,
        style: Theme.of(context).textTheme.headlineSmall?.copyWith(
          color: CustomerColors.espresso,
          fontWeight: FontWeight.w900,
        ),
      ),
      const SizedBox(height: 8),
      Text(
        subtitle,
        textAlign: TextAlign.center,
        style: Theme.of(context).textTheme.bodyMedium?.copyWith(
          color: CustomerColors.textMuted,
          height: 1.5,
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
  const _SignupError({required this.session});

  final CustomerSessionController session;

  @override
  Widget build(BuildContext context) => Obx(() {
    final message = session.authenticationError.value?.trim();
    if (message == null || message.isEmpty) return const SizedBox.shrink();

    return Container(
      width: double.infinity,
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: const Color(0xFFFFF1F0),
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: const Color(0xFFF7B5AF)),
      ),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: <Widget>[
          const Icon(
            Icons.error_outline_rounded,
            size: 20,
            color: CustomerColors.error,
          ),
          const SizedBox(width: 9),
          Expanded(
            child: Text(
              message,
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

class _InfoBox extends StatelessWidget {
  const _InfoBox({required this.icon, required this.text});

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

class _ButtonLabel extends StatelessWidget {
  const _ButtonLabel({
    required this.busy,
    required this.icon,
    required this.text,
  });

  final bool busy;
  final IconData icon;
  final String text;

  @override
  Widget build(BuildContext context) => SizedBox(
    height: 22,
    child: Row(
      mainAxisAlignment: MainAxisAlignment.center,
      children: <Widget>[
        if (busy)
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
        Text(text),
      ],
    ),
  );
}

class _TimeBadge extends StatelessWidget {
  const _TimeBadge({required this.text, required this.expired});

  final String text;
  final bool expired;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
    decoration: BoxDecoration(
      color: expired ? const Color(0xFFFFF1F0) : CustomerColors.cream,
      borderRadius: BorderRadius.circular(999),
    ),
    child: Text(
      text,
      style: Theme.of(context).textTheme.labelMedium?.copyWith(
        color: expired ? CustomerColors.error : CustomerColors.espresso,
        fontWeight: FontWeight.w800,
      ),
    ),
  );
}

class _TestOtpBanner extends StatelessWidget {
  const _TestOtpBanner({required this.code, required this.onUse});

  final String code;
  final VoidCallback onUse;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.fromLTRB(13, 10, 8, 10),
    decoration: BoxDecoration(
      color: const Color(0xFFFFF8E8),
      borderRadius: BorderRadius.circular(12),
      border: Border.all(color: const Color(0xFFE8CF94)),
    ),
    child: Row(
      children: <Widget>[
        const Icon(Icons.science_outlined, color: Color(0xFF8B6218)),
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

class _VerifiedMobile extends StatelessWidget {
  const _VerifiedMobile({required this.mobile});

  final String mobile;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.all(12),
    decoration: BoxDecoration(
      color: const Color(0xFFECF8F2),
      borderRadius: BorderRadius.circular(12),
      border: Border.all(color: const Color(0xFFB6DFC9)),
    ),
    child: Row(
      children: <Widget>[
        const Icon(
          Icons.verified_rounded,
          color: CustomerColors.success,
          size: 22,
        ),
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
