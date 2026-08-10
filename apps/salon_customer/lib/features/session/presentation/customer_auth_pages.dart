import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/customer_branding_controller.dart';
import '../../../app/customer_theme.dart';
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
  late Future<CustomerSignupOptions?> _options;

  CustomerSessionController get _session => Get.find<CustomerSessionController>();

  @override
  void initState() {
    super.initState();
    _reload();
  }

  void _reload() {
    _session.clearAuthenticationError();
    final salonCode = Get.isRegistered<CustomerBrandingController>()
        ? Get.find<CustomerBrandingController>().salonCode.value
        : 'SALON';
    _options = _session.loadSignupOptions(salonCode);
  }

  @override
  Widget build(BuildContext context) {
    final branding = Get.find<CustomerBrandingController>();
    return _AuthShell(
      appBarTitle: 'Sign up',
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: <Widget>[
          _AuthHero(
            icon: Icons.person_add_alt_1_rounded,
            eyebrow: 'CUSTOMER ACCOUNT',
            title: 'Join ${branding.salonName.value}',
            subtitle:
                'Choose a secure verification method to create your account and start booking services.',
          ),
          const SizedBox(height: 28),
          FutureBuilder<CustomerSignupOptions?>(
            future: _options,
            builder: (context, snapshot) {
              if (snapshot.connectionState != ConnectionState.done) {
                return const _SignupOptionsLoading();
              }

              final options = snapshot.data;
              if (options == null) {
                return Obx(
                  () => _AuthFailureCard(
                    message: _session.authenticationError.value ?? 'request_failed'.tr,
                    onRetry: () => setState(_reload),
                  ),
                );
              }

              return Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: <Widget>[
                  if (options.mobileOtpEnabled)
                    _SignupMethodCard(
                      icon: Icons.sms_outlined,
                      title: 'Continue with mobile OTP',
                      subtitle:
                          'Verify your mobile with a 6-digit code, set a password and sign in automatically.',
                      badge: 'RECOMMENDED',
                      onTap: () => Get.to<void>(
                        () => const CustomerMobileSignupPage(),
                      ),
                    ),
                  if (options.mobileOtpEnabled && options.activationCodeEnabled)
                    const SizedBox(height: 14),
                  if (options.activationCodeEnabled)
                    _SignupMethodCard(
                      icon: Icons.key_outlined,
                      title: 'Use salon activation code',
                      subtitle:
                          'Already received an activation code from reception? Use it to activate your account.',
                      onTap: () => Get.to<void>(
                        () => const _CustomerAuthPage(
                          mode: _CustomerAuthMode.signUp,
                        ),
                      ),
                    ),
                  if (!options.mobileOtpEnabled && !options.activationCodeEnabled)
                    const _AuthFailureCard(
                      message: 'Customer signup is currently disabled for this salon.',
                    ),
                ],
              );
            },
          ),
          const SizedBox(height: 24),
          Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: <Widget>[
              Text(
                'Already have an account?',
                style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                  color: CustomerColors.textMuted,
                ),
              ),
              TextButton(
                onPressed: () => Navigator.of(context).pushReplacement(
                  MaterialPageRoute<void>(
                    builder: (_) => const CustomerSignInPage(),
                  ),
                ),
                child: const Text('Sign in'),
              ),
            ],
          ),
        ],
      ),
    );
  }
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

  CustomerSessionController get _session => Get.find<CustomerSessionController>();

  @override
  void initState() {
    super.initState();
    _session.clearAuthenticationError();
  }

  @override
  void dispose() {
    _identityController.dispose();
    _passwordController.dispose();
    _confirmationController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => _AuthShell(
    appBarTitle: _isSignUp ? 'Activation code' : 'Sign in',
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: <Widget>[
        _AuthHero(
          icon: _isSignUp ? Icons.key_rounded : Icons.lock_open_rounded,
          eyebrow: _isSignUp ? 'ACCOUNT ACTIVATION' : 'WELCOME BACK',
          title: _isSignUp ? 'Activate your account' : 'Sign in securely',
          subtitle: _isSignUp
              ? 'Use the activation code issued by salon reception and create your password.'
              : 'Access your bookings, rewards, offers and profile with your registered mobile number.',
        ),
        const SizedBox(height: 28),
        _AuthCard(
          child: Form(
            key: _formKey,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: <Widget>[
                TextFormField(
                  key: ValueKey<String>(
                    _isSignUp ? 'activation-code-field' : 'login-field',
                  ),
                  controller: _identityController,
                  autofocus: true,
                  textInputAction: TextInputAction.next,
                  textCapitalization: _isSignUp
                      ? TextCapitalization.characters
                      : TextCapitalization.none,
                  keyboardType:
                      _isSignUp ? TextInputType.text : TextInputType.phone,
                  autofillHints: _isSignUp
                      ? null
                      : const <String>[AutofillHints.telephoneNumber],
                  decoration: InputDecoration(
                    labelText: _isSignUp ? 'Activation code' : 'Mobile number',
                    hintText: _isSignUp ? 'Enter activation code' : '+965 5000 0000',
                    prefixIcon: Icon(
                      _isSignUp ? Icons.key_outlined : Icons.phone_outlined,
                    ),
                  ),
                  validator: (value) => value == null || value.trim().isEmpty
                      ? 'required_field'.tr
                      : null,
                  onChanged: (_) => _session.clearAuthenticationError(),
                ),
                const SizedBox(height: 14),
                _PasswordInput(
                  key: const ValueKey<String>('password-field'),
                  controller: _passwordController,
                  label: 'Password',
                  obscureText: _obscurePassword,
                  onToggleVisibility: () => setState(
                    () => _obscurePassword = !_obscurePassword,
                  ),
                ),
                if (_isSignUp) ...<Widget>[
                  const SizedBox(height: 14),
                  _PasswordInput(
                    key: const ValueKey<String>('confirm-password-field'),
                    controller: _confirmationController,
                    label: 'Confirm password',
                    obscureText: _obscureConfirmation,
                    onToggleVisibility: () => setState(
                      () => _obscureConfirmation = !_obscureConfirmation,
                    ),
                    validator: (value) => value != _passwordController.text
                        ? 'Passwords do not match'
                        : null,
                  ),
                ] else ...<Widget>[
                  const SizedBox(height: 4),
                  Align(
                    alignment: AlignmentDirectional.centerEnd,
                    child: TextButton(
                      onPressed: () => Get.to<void>(
                        () => const CustomerForgotPasswordPage(),
                      ),
                      child: const Text('Forgot password?'),
                    ),
                  ),
                ],
                Obx(() {
                  final error = _session.authenticationError.value;
                  return error == null || error.isEmpty
                      ? const SizedBox.shrink()
                      : Padding(
                          padding: const EdgeInsets.only(top: 4),
                          child: _AuthInlineError(message: error),
                        );
                }),
                const SizedBox(height: 18),
                Obx(
                  () => FilledButton(
                    onPressed: _session.isSubmitting.value
                        ? null
                        : () => _submit(_session),
                    child: _AuthButtonContent(
                      loading: _session.isSubmitting.value,
                      label: _isSignUp ? 'Activate account' : 'Sign in',
                    ),
                  ),
                ),
                if (_isSignUp) ...<Widget>[
                  const SizedBox(height: 12),
                  Text(
                    'Your activation code can only be used for the customer account issued by the salon.',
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
        const SizedBox(height: 20),
        Row(
          mainAxisAlignment: MainAxisAlignment.center,
          children: <Widget>[
            Text(
              _isSignUp ? 'Already have an account?' : 'New to the salon?',
              style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                color: CustomerColors.textMuted,
              ),
            ),
            TextButton(
              onPressed: () => Navigator.of(context).pushReplacement(
                MaterialPageRoute<void>(
                  builder: (_) => _isSignUp
                      ? const CustomerSignInPage()
                      : const CustomerSignUpPage(),
                ),
              ),
              child: Text(_isSignUp ? 'Sign in' : 'Sign up'),
            ),
          ],
        ),
      ],
    ),
  );

  Future<void> _submit(CustomerSessionController session) async {
    FocusManager.instance.primaryFocus?.unfocus();
    if (!(_formKey.currentState?.validate() ?? false)) return;

    final success = _isSignUp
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

class _AuthShell extends StatelessWidget {
  const _AuthShell({required this.appBarTitle, required this.child});

  final String appBarTitle;
  final Widget child;

  @override
  Widget build(BuildContext context) => Scaffold(
    backgroundColor: const Color(0xFFF7F9FD),
    appBar: AppBar(
      title: Text(appBarTitle),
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

class _AuthHero extends StatelessWidget {
  const _AuthHero({
    required this.icon,
    required this.eyebrow,
    required this.title,
    required this.subtitle,
  });

  final IconData icon;
  final String eyebrow;
  final String title;
  final String subtitle;

  @override
  Widget build(BuildContext context) => Column(
    children: <Widget>[
      Container(
        width: 72,
        height: 72,
        decoration: BoxDecoration(
          gradient: const LinearGradient(
            begin: Alignment.topLeft,
            end: Alignment.bottomRight,
            colors: <Color>[CustomerColors.espresso, CustomerColors.coffee],
          ),
          borderRadius: BorderRadius.circular(24),
          boxShadow: const <BoxShadow>[
            BoxShadow(
              color: Color(0x302962FF),
              blurRadius: 24,
              offset: Offset(0, 11),
            ),
          ],
        ),
        child: Icon(icon, color: Colors.white, size: 34),
      ),
      const SizedBox(height: 20),
      Text(
        eyebrow,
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

class _AuthCard extends StatelessWidget {
  const _AuthCard({required this.child});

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

class _SignupMethodCard extends StatelessWidget {
  const _SignupMethodCard({
    required this.icon,
    required this.title,
    required this.subtitle,
    required this.onTap,
    this.badge,
  });

  final IconData icon;
  final String title;
  final String subtitle;
  final VoidCallback onTap;
  final String? badge;

  @override
  Widget build(BuildContext context) => Material(
    color: Colors.white,
    borderRadius: BorderRadius.circular(20),
    child: InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(20),
      child: Ink(
        padding: const EdgeInsets.all(18),
        decoration: BoxDecoration(
          borderRadius: BorderRadius.circular(20),
          border: Border.all(color: CustomerColors.border),
        ),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.center,
          children: <Widget>[
            Container(
              width: 50,
              height: 50,
              decoration: BoxDecoration(
                color: CustomerColors.cream,
                borderRadius: BorderRadius.circular(15),
              ),
              child: Icon(icon, color: CustomerColors.coffee, size: 25),
            ),
            const SizedBox(width: 14),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: <Widget>[
                  if (badge != null) ...<Widget>[
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                      decoration: BoxDecoration(
                        color: const Color(0xFFECF8F2),
                        borderRadius: BorderRadius.circular(999),
                      ),
                      child: Text(
                        badge!,
                        style: const TextStyle(
                          color: CustomerColors.success,
                          fontSize: 9,
                          fontWeight: FontWeight.w900,
                          letterSpacing: .7,
                        ),
                      ),
                    ),
                    const SizedBox(height: 7),
                  ],
                  Text(
                    title,
                    style: Theme.of(context).textTheme.titleMedium?.copyWith(
                      color: CustomerColors.espresso,
                      fontWeight: FontWeight.w800,
                    ),
                  ),
                  const SizedBox(height: 4),
                  Text(
                    subtitle,
                    style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: CustomerColors.textMuted,
                      height: 1.45,
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(width: 8),
            const Icon(Icons.arrow_forward_ios_rounded, size: 17, color: CustomerColors.coffee),
          ],
        ),
      ),
    ),
  );
}

class _SignupOptionsLoading extends StatelessWidget {
  const _SignupOptionsLoading();

  @override
  Widget build(BuildContext context) => _AuthCard(
    child: Column(
      children: <Widget>[
        const SizedBox.square(
          dimension: 28,
          child: CircularProgressIndicator(strokeWidth: 2.4),
        ),
        const SizedBox(height: 14),
        Text(
          'Checking available signup methods…',
          style: Theme.of(context).textTheme.bodyMedium?.copyWith(
            color: CustomerColors.textMuted,
          ),
        ),
      ],
    ),
  );
}

class _AuthFailureCard extends StatelessWidget {
  const _AuthFailureCard({required this.message, this.onRetry});

  final String message;
  final VoidCallback? onRetry;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.all(18),
    decoration: BoxDecoration(
      color: const Color(0xFFFFF1F0),
      borderRadius: BorderRadius.circular(18),
      border: Border.all(color: const Color(0xFFF7B5AF)),
    ),
    child: Column(
      children: <Widget>[
        const Icon(Icons.cloud_off_outlined, color: CustomerColors.error, size: 32),
        const SizedBox(height: 10),
        Text(
          message,
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.bodyMedium?.copyWith(
            color: CustomerColors.error,
            fontWeight: FontWeight.w600,
          ),
        ),
        if (onRetry != null) ...<Widget>[
          const SizedBox(height: 12),
          OutlinedButton.icon(
            onPressed: onRetry,
            icon: const Icon(Icons.refresh_rounded),
            label: const Text('Retry'),
          ),
        ],
      ],
    ),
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
        tooltip: obscureText ? 'Show password' : 'Hide password',
        icon: Icon(
          obscureText
              ? Icons.visibility_outlined
              : Icons.visibility_off_outlined,
        ),
      ),
    ),
    validator: validator ??
        (value) => value == null || value.length < 8
            ? 'Password must contain at least 8 characters'
            : null,
  );
}

class _AuthInlineError extends StatelessWidget {
  const _AuthInlineError({required this.message});

  final String message;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.all(12),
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
}

class _AuthButtonContent extends StatelessWidget {
  const _AuthButtonContent({required this.loading, required this.label});

  final bool loading;
  final String label;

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
          const Icon(Icons.arrow_forward_rounded, size: 19),
        const SizedBox(width: 9),
        Text(label),
      ],
    ),
  );
}
