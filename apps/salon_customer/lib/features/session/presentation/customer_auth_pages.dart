import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/customer_theme.dart';
import '../../../app/customer_branding_controller.dart';
import '../domain/customer_session_repository.dart';
import 'customer_mobile_signup_pages.dart';
import 'customer_recovery_pages.dart';
import 'customer_session_controller.dart';

class CustomerSignInPage extends StatelessWidget {
  const CustomerSignInPage({super.key});

  @override
  Widget build(BuildContext context) =>
      const _CustomerAuthPage(mode: _CustomerAuthMode.signIn);
}

class CustomerSignUpPage extends StatelessWidget {
  const CustomerSignUpPage({super.key});

  @override
  Widget build(BuildContext context) => const _CustomerSignupChoicePage();
}

class _CustomerSignupChoicePage extends StatefulWidget {
  const _CustomerSignupChoicePage();
  @override
  State<_CustomerSignupChoicePage> createState() => _CustomerSignupChoicePageState();
}

class _CustomerSignupChoicePageState extends State<_CustomerSignupChoicePage> {
  late final Future<CustomerSignupOptions?> _options = Get.find<CustomerSessionController>()
      .loadSignupOptions(Get.isRegistered<CustomerBrandingController>()
          ? Get.find<CustomerBrandingController>().salonCode.value : 'SALON');

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(),
    body: SafeArea(child: FutureBuilder<CustomerSignupOptions?>(
      future: _options,
      builder: (context, snapshot) {
        if (snapshot.connectionState != ConnectionState.done) {
          return const Center(child: CircularProgressIndicator());
        }
        final options = snapshot.data;
        if (options == null) return Center(child: Text('request_failed'.tr));
        return ListView(padding: const EdgeInsets.all(24), children: <Widget>[
          const Icon(Icons.person_add_alt_1_rounded, size: 64, color: CustomerColors.coffee),
          const SizedBox(height: 20),
          Text('Create your account', textAlign: TextAlign.center, style: Theme.of(context).textTheme.headlineMedium),
          const SizedBox(height: 8),
          Text('Choose how you want to verify your salon account.', textAlign: TextAlign.center, style: Theme.of(context).textTheme.bodyLarge?.copyWith(color: CustomerColors.textMuted)),
          const SizedBox(height: 32),
          if (options.mobileOtpEnabled) Card(child: ListTile(
            leading: const Icon(Icons.sms_outlined), title: const Text('Continue with mobile OTP'),
            subtitle: const Text('Enter your number and verify the code sent by SMS.'),
            trailing: const Icon(Icons.chevron_right),
            onTap: () => Get.to<void>(() => const CustomerMobileSignupPage()),
          )),
          if (options.activationCodeEnabled) Card(child: ListTile(
            leading: const Icon(Icons.key_outlined), title: const Text('Use salon activation code'),
            subtitle: const Text('Use the code issued by salon reception.'),
            trailing: const Icon(Icons.chevron_right),
            onTap: () => Get.to<void>(() => const _CustomerAuthPage(mode: _CustomerAuthMode.signUp)),
          )),
          if (!options.mobileOtpEnabled && !options.activationCodeEnabled)
            const Text('Customer signup is currently disabled.', textAlign: TextAlign.center),
        ]);
      },
    )),
  );
}

enum _CustomerAuthMode { signIn, signUp }

class _CustomerAuthPage extends StatefulWidget {
  const _CustomerAuthPage({required this.mode});

  final _CustomerAuthMode mode;

  @override
  State<_CustomerAuthPage> createState() => _CustomerAuthPageState();
}

class _CustomerAuthPageState extends State<_CustomerAuthPage> {
  final _formKey = GlobalKey<FormState>();
  final _identityController = TextEditingController();
  final _passwordController = TextEditingController();
  final _confirmationController = TextEditingController();
  bool _obscurePassword = true;
  bool _obscureConfirmation = true;

  bool get _isSignUp => widget.mode == _CustomerAuthMode.signUp;

  @override
  void initState() {
    super.initState();
    Get.find<CustomerSessionController>().authenticationError.value = null;
  }

  @override
  void dispose() {
    _identityController.dispose();
    _passwordController.dispose();
    _confirmationController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final session = Get.find<CustomerSessionController>();
    return Scaffold(
      appBar: AppBar(),
      body: SafeArea(
        top: false,
        child: Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.fromLTRB(24, 8, 24, 32),
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 460),
              child: Form(
                key: _formKey,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: <Widget>[
                    _AuthHeader(isSignUp: _isSignUp),
                    const SizedBox(height: 32),
                    TextFormField(
                      key: ValueKey<String>(
                        _isSignUp ? 'activation-code-field' : 'login-field',
                      ),
                      controller: _identityController,
                      autofocus: true,
                      textInputAction: TextInputAction.next,
                      textCapitalization:
                          _isSignUp
                              ? TextCapitalization.characters
                              : TextCapitalization.none,
                      keyboardType:
                          _isSignUp ? TextInputType.text : TextInputType.phone,
                      autofillHints:
                          _isSignUp
                              ? null
                              : const <String>[AutofillHints.telephoneNumber],
                      decoration: InputDecoration(
                        labelText: (_isSignUp ? 'activation_code' : 'phone').tr,
                        hintText:
                            (_isSignUp ? 'activation_code_hint' : 'phone_hint')
                                .tr,
                        prefixIcon: Icon(
                          _isSignUp ? Icons.key_outlined : Icons.phone_outlined,
                        ),
                      ),
                      validator:
                          (value) =>
                              value == null || value.trim().isEmpty
                                  ? 'required_field'.tr
                                  : null,
                    ),
                    const SizedBox(height: 16),
                    _PasswordInput(
                      key: const ValueKey<String>('password-field'),
                      controller: _passwordController,
                      label: 'password'.tr,
                      obscureText: _obscurePassword,
                      onToggleVisibility:
                          () => setState(
                            () => _obscurePassword = !_obscurePassword,
                          ),
                    ),
                    if (_isSignUp) ...<Widget>[
                      const SizedBox(height: 16),
                      _PasswordInput(
                        key: const ValueKey<String>('confirm-password-field'),
                        controller: _confirmationController,
                        label: 'confirm_password'.tr,
                        obscureText: _obscureConfirmation,
                        onToggleVisibility:
                            () => setState(
                              () =>
                                  _obscureConfirmation = !_obscureConfirmation,
                            ),
                        validator:
                            (value) =>
                                value != _passwordController.text
                                    ? 'passwords_do_not_match'.tr
                                    : null,
                      ),
                    ] else
                      Align(
                        alignment: AlignmentDirectional.centerEnd,
                        child: TextButton(
                          onPressed:
                              () => Get.to<void>(
                                () => const CustomerForgotPasswordPage(),
                              ),
                          child: Text('forgot_password'.tr),
                        ),
                      ),
                    Obx(() {
                      final error = session.authenticationError.value;
                      return error == null || error.isEmpty
                          ? const SizedBox(height: 12)
                          : _AuthError(message: error);
                    }),
                    const SizedBox(height: 12),
                    Obx(
                      () => FilledButton(
                        onPressed:
                            session.isSubmitting.value
                                ? null
                                : () => _submit(session),
                        child:
                            session.isSubmitting.value
                                ? const SizedBox.square(
                                  dimension: 20,
                                  child: CircularProgressIndicator(
                                    strokeWidth: 2,
                                    color: Colors.white,
                                  ),
                                )
                                : Text(
                                  (_isSignUp ? 'create_account' : 'sign_in').tr,
                                ),
                      ),
                    ),
                    const SizedBox(height: 20),
                    Row(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: <Widget>[
                        Flexible(
                          child: Text(
                            (_isSignUp
                                    ? 'already_have_account'
                                    : 'new_to_salon')
                                .tr,
                            style: Theme.of(context).textTheme.bodyMedium
                                ?.copyWith(color: CustomerColors.textMuted),
                          ),
                        ),
                        TextButton(
                          onPressed:
                              () => Navigator.of(context).pushReplacement(
                                MaterialPageRoute<void>(
                                  builder:
                                      (_) =>
                                          _isSignUp
                                              ? const CustomerSignInPage()
                                              : const CustomerSignUpPage(),
                                ),
                              ),
                          child: Text((_isSignUp ? 'sign_in' : 'sign_up').tr),
                        ),
                      ],
                    ),
                    if (_isSignUp)
                      Padding(
                        padding: const EdgeInsets.only(top: 8),
                        child: Text(
                          'activation_help'.tr,
                          textAlign: TextAlign.center,
                          style: Theme.of(context).textTheme.bodySmall
                              ?.copyWith(color: CustomerColors.textMuted),
                        ),
                      ),
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }

  Future<void> _submit(CustomerSessionController session) async {
    FocusManager.instance.primaryFocus?.unfocus();
    if (!(_formKey.currentState?.validate() ?? false)) return;

    final success =
        _isSignUp
            ? await session.activate(
              _identityController.text,
              _passwordController.text,
            )
            : await session.signIn(
              _identityController.text,
              _passwordController.text,
            );
    if (success && mounted) Get.back<void>();
  }
}

class _AuthHeader extends StatelessWidget {
  const _AuthHeader({required this.isSignUp});

  final bool isSignUp;

  @override
  Widget build(BuildContext context) => Column(
    children: <Widget>[
      Container(
        width: 72,
        height: 72,
        decoration: const BoxDecoration(
          color: CustomerColors.cream,
          shape: BoxShape.circle,
        ),
        child: Icon(
          isSignUp ? Icons.person_add_alt_1_rounded : Icons.lock_open_rounded,
          size: 34,
          color: CustomerColors.coffee,
        ),
      ),
      const SizedBox(height: 20),
      Text(
        (isSignUp ? 'create_your_account' : 'welcome_back').tr,
        textAlign: TextAlign.center,
        style: Theme.of(context).textTheme.headlineMedium,
      ),
      const SizedBox(height: 8),
      Text(
        (isSignUp ? 'sign_up_subtitle' : 'sign_in_subtitle').tr,
        textAlign: TextAlign.center,
        style: Theme.of(
          context,
        ).textTheme.bodyLarge?.copyWith(color: CustomerColors.textMuted),
      ),
    ],
  );
}

class _PasswordInput extends StatelessWidget {
  const _PasswordInput({
    super.key,
    required this.controller,
    required this.label,
    required this.obscureText,
    required this.onToggleVisibility,
    this.validator,
  });

  final TextEditingController controller;
  final String label;
  final bool obscureText;
  final VoidCallback onToggleVisibility;
  final FormFieldValidator<String>? validator;

  @override
  Widget build(BuildContext context) => TextFormField(
    controller: controller,
    obscureText: obscureText,
    textInputAction: TextInputAction.done,
    autofillHints: const <String>[AutofillHints.password],
    decoration: InputDecoration(
      labelText: label,
      prefixIcon: const Icon(Icons.lock_outline_rounded),
      suffixIcon: IconButton(
        onPressed: onToggleVisibility,
        tooltip: (obscureText ? 'show_password' : 'hide_password').tr,
        icon: Icon(
          obscureText
              ? Icons.visibility_outlined
              : Icons.visibility_off_outlined,
        ),
      ),
    ),
    validator:
        validator ??
        (value) =>
            value == null || value.length < 8 ? 'password_minimum'.tr : null,
  );
}

class _AuthError extends StatelessWidget {
  const _AuthError({required this.message});

  final String message;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.all(12),
    decoration: BoxDecoration(
      color: Theme.of(context).colorScheme.errorContainer,
      borderRadius: BorderRadius.circular(12),
    ),
    child: Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: <Widget>[
        Icon(
          Icons.error_outline_rounded,
          color: Theme.of(context).colorScheme.onErrorContainer,
        ),
        const SizedBox(width: 10),
        Expanded(
          child: Text(
            message,
            style: TextStyle(
              color: Theme.of(context).colorScheme.onErrorContainer,
            ),
          ),
        ),
      ],
    ),
  );
}
