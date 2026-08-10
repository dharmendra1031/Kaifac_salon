import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/customer_branding_controller.dart';
import '../../../app/customer_shell_page.dart';
import '../../../app/customer_theme.dart';
import 'customer_startup_controller.dart';

class CustomerSplashPage extends StatefulWidget {
  const CustomerSplashPage({super.key});

  @override
  State<CustomerSplashPage> createState() => _CustomerSplashPageState();
}

class _CustomerSplashPageState extends State<CustomerSplashPage> {
  bool _navigationScheduled = false;

  @override
  Widget build(BuildContext context) {
    final startup = Get.find<CustomerStartupController>();
    final branding = Get.find<CustomerBrandingController>();
    return Scaffold(
      body: DecoratedBox(
        decoration: const BoxDecoration(
          gradient: LinearGradient(
            begin: Alignment.topCenter,
            end: Alignment.bottomCenter,
            colors: <Color>[Color(0xFFF5F8FF), Colors.white],
          ),
        ),
        child: SafeArea(
          child: Obx(() {
            if (startup.status.value == CustomerStartupStatus.ready) {
              _openApplication();
            }
            return Padding(
              padding: const EdgeInsets.symmetric(horizontal: 28),
              child: Column(
                children: <Widget>[
                  const Spacer(flex: 3),
                  _SplashBrand(salonName: branding.salonName.value),
                  const Spacer(flex: 2),
                  AnimatedSwitcher(
                    duration: const Duration(milliseconds: 250),
                    child: startup.status.value == CustomerStartupStatus.failed
                        ? _SplashFailure(
                            message: startup.failureMessage.value,
                            onRetry: startup.retry,
                          )
                        : const _SplashLoading(),
                  ),
                  const Spacer(),
                  Text(
                    'splash_footer'.tr,
                    textAlign: TextAlign.center,
                    style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: CustomerColors.textMuted,
                      letterSpacing: 0.2,
                    ),
                  ),
                  const SizedBox(height: 24),
                ],
              ),
            );
          }),
        ),
      ),
    );
  }

  void _openApplication() {
    if (_navigationScheduled) return;
    _navigationScheduled = true;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      Navigator.of(context).pushReplacement(
        PageRouteBuilder<void>(
          pageBuilder: (_, animation, secondaryAnimation) => const CustomerShellPage(),
          transitionDuration: const Duration(milliseconds: 320),
          transitionsBuilder: (_, animation, secondaryAnimation, child) =>
              FadeTransition(opacity: animation, child: child),
        ),
      );
    });
  }
}

class _SplashBrand extends StatelessWidget {
  const _SplashBrand({required this.salonName});

  final String salonName;

  @override
  Widget build(BuildContext context) => Column(
    children: <Widget>[
      Container(
        width: 112,
        height: 112,
        padding: const EdgeInsets.all(24),
        decoration: BoxDecoration(
          color: Colors.white,
          shape: BoxShape.circle,
          border: Border.all(color: CustomerColors.border),
          boxShadow: const <BoxShadow>[
            BoxShadow(
              color: Color(0x24122F69),
              blurRadius: 28,
              offset: Offset(0, 12),
            ),
          ],
        ),
        child: Image.asset(
          'assets/icons/flaticon/salon.png',
          semanticLabel: 'salon_logo'.tr,
        ),
      ),
      const SizedBox(height: 24),
      Text(
        salonName,
        maxLines: 2,
        overflow: TextOverflow.ellipsis,
        textAlign: TextAlign.center,
        style: Theme.of(context).textTheme.headlineMedium?.copyWith(
          color: CustomerColors.espresso,
          fontWeight: FontWeight.w800,
        ),
      ),
      const SizedBox(height: 8),
      Text(
        'splash_tagline'.tr,
        textAlign: TextAlign.center,
        style: Theme.of(context).textTheme.bodyLarge?.copyWith(
          color: CustomerColors.textMuted,
        ),
      ),
    ],
  );
}

class _SplashLoading extends StatelessWidget {
  const _SplashLoading();

  @override
  Widget build(BuildContext context) => Column(
    key: const ValueKey<String>('splash-loading'),
    children: <Widget>[
      const SizedBox(
        width: 28,
        height: 28,
        child: CircularProgressIndicator(strokeWidth: 2.5),
      ),
      const SizedBox(height: 16),
      Text(
        'splash_loading'.tr,
        style: Theme.of(context).textTheme.bodyMedium?.copyWith(
          color: CustomerColors.textMuted,
        ),
      ),
    ],
  );
}

class _SplashFailure extends StatelessWidget {
  const _SplashFailure({required this.onRetry, this.message});

  final Future<void> Function() onRetry;
  final String? message;

  @override
  Widget build(BuildContext context) => Container(
    key: const ValueKey<String>('splash-failure'),
    width: double.infinity,
    constraints: const BoxConstraints(maxWidth: 480),
    padding: const EdgeInsets.all(20),
    decoration: BoxDecoration(
      color: Colors.white,
      borderRadius: BorderRadius.circular(20),
      border: Border.all(color: CustomerColors.border),
      boxShadow: const <BoxShadow>[
        BoxShadow(
          color: Color(0x10122F69),
          blurRadius: 24,
          offset: Offset(0, 10),
        ),
      ],
    ),
    child: Column(
      children: <Widget>[
        Container(
          width: 52,
          height: 52,
          decoration: BoxDecoration(
            color: const Color(0xFFFFF1F0),
            borderRadius: BorderRadius.circular(16),
          ),
          child: const Icon(
            Icons.cloud_off_outlined,
            color: CustomerColors.error,
            size: 28,
          ),
        ),
        const SizedBox(height: 14),
        Text(
          'Unable to start the app',
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.titleMedium?.copyWith(
            color: CustomerColors.espresso,
            fontWeight: FontWeight.w800,
          ),
        ),
        const SizedBox(height: 7),
        Text(
          (message?.trim().isNotEmpty ?? false) ? message!.trim() : 'splash_error'.tr,
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.bodySmall?.copyWith(
            color: CustomerColors.textMuted,
            height: 1.5,
          ),
        ),
        const SizedBox(height: 16),
        FilledButton.icon(
          onPressed: onRetry,
          icon: const Icon(Icons.refresh_rounded),
          label: Text('retry'.tr),
        ),
        const SizedBox(height: 10),
        Text(
          'Check that the API is running and this phone is connected to the same network.',
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.bodySmall?.copyWith(
            color: CustomerColors.textMuted,
          ),
        ),
      ],
    ),
  );
}
