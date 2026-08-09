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
  @override State<CustomerMobileSignupPage> createState() => _CustomerMobileSignupPageState();
}

class _CustomerMobileSignupPageState extends State<CustomerMobileSignupPage> {
  final _formKey = GlobalKey<FormState>();
  final _mobile = TextEditingController();
  bool _submitting = false;
  @override void dispose() { _mobile.dispose(); super.dispose(); }
  @override Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: const Text('Mobile signup')),
    body: SafeArea(child: Form(key: _formKey, child: ListView(padding: const EdgeInsets.all(24), children: <Widget>[
      const Icon(Icons.phone_android_rounded, size: 64, color: CustomerColors.coffee),
      const SizedBox(height: 20),
      Text('Enter your mobile number', textAlign: TextAlign.center, style: Theme.of(context).textTheme.headlineSmall),
      const SizedBox(height: 8),
      const Text('We will send a 6-digit verification code by SMS. You can enter a local number or an international number with +country code.', textAlign: TextAlign.center),
      const SizedBox(height: 28),
      TextFormField(key: const ValueKey('signup-mobile'), controller: _mobile, keyboardType: TextInputType.phone,
        autofillHints: const <String>[AutofillHints.telephoneNumber],
        decoration: const InputDecoration(labelText: 'Mobile number', hintText: '+965 5000 0000', prefixIcon: Icon(Icons.phone_outlined)),
        validator: (value) => (value ?? '').replaceAll(RegExp(r'\D'), '').length < 8 ? 'Enter a valid mobile number' : null),
      const SizedBox(height: 24),
      FilledButton(onPressed: _submitting ? null : _send, child: Text(_submitting ? 'Sending…' : 'Send OTP')),
    ]))),
  );
  Future<void> _send() async {
    if (!(_formKey.currentState?.validate() ?? false)) return;
    setState(() => _submitting = true);
    final salonCode = Get.find<CustomerBrandingController>().salonCode.value;
    final challenge = await Get.find<CustomerSessionController>().requestSignupOtp(salonCode, _mobile.text);
    if (mounted) setState(() => _submitting = false);
    if (challenge != null) {
      Get.to<void>(() => CustomerSignupOtpPage(
        salonCode: salonCode,
        mobile: _mobile.text,
        challenge: challenge,
      ));
    }
  }
}

class CustomerSignupOtpPage extends StatefulWidget {
  const CustomerSignupOtpPage({required this.salonCode, required this.mobile, required this.challenge, super.key});
  final String salonCode;
  final String mobile;
  final CustomerSignupOtpChallenge challenge;
  @override State<CustomerSignupOtpPage> createState() => _CustomerSignupOtpPageState();
}

class _CustomerSignupOtpPageState extends State<CustomerSignupOtpPage> {
  final _code = TextEditingController();
  late CustomerSignupOtpChallenge _challenge;
  Timer? _resendTimer;
  int _resendSeconds = 0;
  bool _submitting = false;

  @override
  void initState() {
    super.initState();
    _challenge = widget.challenge;
    _startResendCountdown();
  }

  @override
  void dispose() {
    _resendTimer?.cancel();
    _code.dispose();
    super.dispose();
  }

  void _startResendCountdown() {
    _resendTimer?.cancel();
    void refresh() {
      final remaining = _challenge.resendAvailableAtUtc.difference(DateTime.now().toUtc()).inSeconds;
      if (!mounted) return;
      setState(() => _resendSeconds = remaining > 0 ? remaining + 1 : 0);
      if (remaining <= 0) _resendTimer?.cancel();
    }
    refresh();
    if (_resendSeconds > 0) {
      _resendTimer = Timer.periodic(const Duration(seconds: 1), (_) => refresh());
    }
  }

  @override Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: const Text('Verify mobile')),
    body: SafeArea(child: ListView(padding: const EdgeInsets.all(24), children: <Widget>[
      const Icon(Icons.sms_outlined, size: 64, color: CustomerColors.coffee), const SizedBox(height: 20),
      Text('Enter the code sent to ${widget.mobile}', textAlign: TextAlign.center),
      if (_challenge.testCode?.isNotEmpty == true) Padding(padding: const EdgeInsets.only(top: 12), child: Text('Test OTP: ${_challenge.testCode}', textAlign: TextAlign.center, style: const TextStyle(fontWeight: FontWeight.bold))),
      const SizedBox(height: 28),
      TextField(key: const ValueKey('signup-otp'), controller: _code, keyboardType: TextInputType.number,
        maxLength: 6, inputFormatters: <TextInputFormatter>[FilteringTextInputFormatter.digitsOnly],
        onChanged: (_) => setState(() {}),
        decoration: const InputDecoration(labelText: '6-digit OTP', prefixIcon: Icon(Icons.password_outlined))),
      const SizedBox(height: 16),
      FilledButton(onPressed: _submitting || _code.text.length != 6 ? null : _verify, child: Text(_submitting ? 'Verifying…' : 'Verify & continue')),
      const SizedBox(height: 8),
      TextButton(
        onPressed: _submitting || _resendSeconds > 0 ? null : _resend,
        child: Text(_resendSeconds > 0 ? 'Resend OTP in ${_resendSeconds}s' : 'Resend OTP'),
      ),
    ])),
  );

  Future<void> _resend() async {
    setState(() => _submitting = true);
    final next = await Get.find<CustomerSessionController>().requestSignupOtp(widget.salonCode, widget.mobile);
    if (!mounted) return;
    setState(() {
      _submitting = false;
      if (next != null) {
        _challenge = next;
        _code.clear();
      }
    });
    if (next != null) _startResendCountdown();
  }

  Future<void> _verify() async {
    setState(() => _submitting = true);
    final token = await Get.find<CustomerSessionController>().verifySignupOtp(_challenge.challengeId, _code.text);
    if (mounted) setState(() => _submitting = false);
    if (token != null) Get.to<void>(() => CustomerSignupProfilePage(challengeId: _challenge.challengeId, registrationToken: token, mobile: widget.mobile));
  }
}

class CustomerSignupProfilePage extends StatefulWidget {
  const CustomerSignupProfilePage({required this.challengeId, required this.registrationToken, required this.mobile, super.key});
  final String challengeId;
  final String registrationToken;
  final String mobile;
  @override State<CustomerSignupProfilePage> createState() => _CustomerSignupProfilePageState();
}

class _CustomerSignupProfilePageState extends State<CustomerSignupProfilePage> {
  final _formKey = GlobalKey<FormState>();
  final _password = TextEditingController(); final _confirm = TextEditingController();
  final _name = TextEditingController(); final _whatsApp = TextEditingController(); final _email = TextEditingController();
  String? _gender; DateTime? _dob; bool _submitting = false;
  @override void dispose() { for (final c in <TextEditingController>[_password,_confirm,_name,_whatsApp,_email]) { c.dispose(); } super.dispose(); }
  @override Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: const Text('Complete profile')),
    body: SafeArea(child: Form(key: _formKey, child: ListView(padding: const EdgeInsets.all(24), children: <Widget>[
      Text('Set your password', style: Theme.of(context).textTheme.headlineSmall),
      const Text('Profile details below are optional and can be skipped.'), const SizedBox(height: 20),
      TextFormField(key: const ValueKey('signup-password'), controller: _password, obscureText: true, decoration: const InputDecoration(labelText: 'Password *'), validator: (v) => (v ?? '').length < 8 ? 'Minimum 8 characters' : null),
      const SizedBox(height: 12),
      TextFormField(controller: _confirm, obscureText: true, decoration: const InputDecoration(labelText: 'Confirm password *'), validator: (v) => v != _password.text ? 'Passwords do not match' : null),
      const SizedBox(height: 24),
      Text('Optional details', style: Theme.of(context).textTheme.titleMedium), const SizedBox(height: 12),
      TextFormField(controller: _name, decoration: const InputDecoration(labelText: 'Full name')),
      const SizedBox(height: 12), TextFormField(controller: _whatsApp, keyboardType: TextInputType.phone, decoration: const InputDecoration(labelText: 'WhatsApp number')),
      const SizedBox(height: 12), TextFormField(controller: _email, keyboardType: TextInputType.emailAddress, decoration: const InputDecoration(labelText: 'Email')),
      const SizedBox(height: 12), DropdownButtonFormField<String>(initialValue: _gender, decoration: const InputDecoration(labelText: 'Gender'), items: const <DropdownMenuItem<String>>[
        DropdownMenuItem(value: 'MALE', child: Text('Male')), DropdownMenuItem(value: 'FEMALE', child: Text('Female')), DropdownMenuItem(value: 'OTHER', child: Text('Other')), DropdownMenuItem(value: 'PREFER_NOT_TO_SAY', child: Text('Prefer not to say'))], onChanged: (value) => setState(() => _gender = value)),
      const SizedBox(height: 12), OutlinedButton(onPressed: () async { final value = await showDatePicker(context: context, firstDate: DateTime(1900), lastDate: DateTime.now(), initialDate: DateTime(2000)); if (value != null) setState(() => _dob = value); }, child: Text(_dob == null ? 'Add date of birth / age' : MaterialLocalizations.of(context).formatMediumDate(_dob!))),
      const SizedBox(height: 24), FilledButton(onPressed: _submitting ? null : _complete, child: Text(_submitting ? 'Creating account…' : 'Create account')),
      TextButton(onPressed: _submitting ? null : _complete, child: const Text('Skip optional details')),
    ]))),
  );
  Future<void> _complete() async {
    if (!(_formKey.currentState?.validate() ?? false)) return;
    setState(() => _submitting = true);
    final ok = await Get.find<CustomerSessionController>().completeMobileSignup(CustomerMobileSignupDraft(
      challengeId: widget.challengeId, registrationToken: widget.registrationToken, password: _password.text,
      fullName: _name.text, whatsApp: _whatsApp.text, email: _email.text, gender: _gender, dateOfBirth: _dob));
    if (mounted) setState(() => _submitting = false);
    if (ok) Get.until((route) => route.isFirst);
  }
}
