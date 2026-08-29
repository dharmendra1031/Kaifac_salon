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

class _CustomerSplashPageState extends State<CustomerSplashPage>
    with SingleTickerProviderStateMixin {
  bool _navigationScheduled = false;
  late final AnimationController _pulseController;
  late final Animation<double> _pulse;

  @override
  void initState() {
    super.initState();
    _pulseController = AnimationController(
      vsync: this,
      duration: const Duration(milliseconds: 1700),
    )..repeat(reverse: true);
    _pulse = CurvedAnimation(
      parent: _pulseController,
      curve: Curves.easeInOutCubic,
    );
  }

  @override
  void dispose() {
    _pulseController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final startup = Get.find<CustomerStartupController>();
    final branding = Get.find<CustomerBrandingController>();

    return Scaffold(
      backgroundColor: const Color(0xFFF6F9FF),
      body: Stack(
        fit: StackFit.expand,
        children: <Widget>[
          const _SplashBackground(),
          SafeArea(
            child: Padding(
              padding: const EdgeInsets.fromLTRB(24, 20, 24, 20),
              child: Column(
                children: <Widget>[
                  Expanded(
                    child: Center(
                      child: SingleChildScrollView(
                        physics: const NeverScrollableScrollPhysics(),
                        child: ConstrainedBox(
                          constraints: const BoxConstraints(maxWidth: 460),
                          child: Obx(() {
                            final status = startup.status.value;
                            if (status == CustomerStartupStatus.ready) {
                              _openApplication();
                            }

                            return Column(
                              mainAxisSize: MainAxisSize.min,
                              children: <Widget>[
                                _SplashBrand(
                                  salonName: branding.salonName.value,
                                  pulse: _pulse,
                                ),
                                const SizedBox(height: 44),
                                AnimatedSwitcher(
                                  duration: const Duration(milliseconds: 320),
                                  switchInCurve: Curves.easeOutCubic,
                                  switchOutCurve: Curves.easeInCubic,
                                  child: status == CustomerStartupStatus.failed
                                      ? _SplashFailure(
                                          message: startup.failureMessage.value,
                                          onRetry: startup.retry,
                                        )
                                      : const _SplashLoading(),
                                ),
                              ],
                            );
                          }),
                        ),
                      ),
                    ),
                  ),
                  const SizedBox(height: 16),
                  const _SplashFooter(),
                ],
              ),
            ),
          ),
        ],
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
          pageBuilder: (_, animation, secondaryAnimation) =>
              const CustomerShellPage(),
          transitionDuration: const Duration(milliseconds: 360),
          transitionsBuilder: (_, animation, secondaryAnimation, child) {
            final curved = CurvedAnimation(
              parent: animation,
              curve: Curves.easeOutCubic,
            );
            return FadeTransition(
              opacity: curved,
              child: ScaleTransition(
                scale: Tween<double>(begin: .985, end: 1).animate(curved),
                child: child,
              ),
            );
          },
        ),
      );
    });
  }
}

class _SplashBackground extends StatelessWidget {
  const _SplashBackground();

  @override
  Widget build(BuildContext context) => Stack(
    fit: StackFit.expand,
    children: <Widget>[
      const DecoratedBox(
        decoration: BoxDecoration(
          gradient: LinearGradient(
            begin: Alignment.topLeft,
            end: Alignment.bottomRight,
            colors: <Color>[
              Color(0xFFF1F6FF),
              Color(0xFFFFFFFF),
              Color(0xFFF8F4FF),
            ],
            stops: <double>[0, .56, 1],
          ),
        ),
      ),
      Positioned(
        top: -110,
        right: -80,
        child: Container(
          width: 290,
          height: 290,
          decoration: const BoxDecoration(
            shape: BoxShape.circle,
            gradient: RadialGradient(
              colors: <Color>[Color(0x2A6E95FF), Color(0x006E95FF)],
            ),
          ),
        ),
      ),
      Positioned(
        bottom: -130,
        left: -90,
        child: Container(
          width: 310,
          height: 310,
          decoration: const BoxDecoration(
            shape: BoxShape.circle,
            gradient: RadialGradient(
              colors: <Color>[Color(0x20A45CC5), Color(0x00A45CC5)],
            ),
          ),
        ),
      ),
    ],
  );
}

class _SplashBrand extends StatelessWidget {
  const _SplashBrand({required this.salonName, required this.pulse});

  final String salonName;
  final Animation<double> pulse;

  @override
  Widget build(BuildContext context) => Column(
    children: <Widget>[
      AnimatedBuilder(
        animation: pulse,
        builder: (context, child) {
          final value = pulse.value;
          return Transform.scale(
            scale: .985 + (.025 * value),
            child: Stack(
              alignment: Alignment.center,
              children: <Widget>[
                Container(
                  width: 132 + (10 * value),
                  height: 132 + (10 * value),
                  decoration: BoxDecoration(
                    shape: BoxShape.circle,
                    color: CustomerColors.coffee.withValues(
                      alpha: .055 + (.025 * value),
                    ),
                  ),
                ),
                child!,
              ],
            ),
          );
        },
        child: Container(
          width: 112,
          height: 112,
          padding: const EdgeInsets.all(8),
          decoration: BoxDecoration(
            color: Colors.white,
            borderRadius: BorderRadius.circular(34),
            border: Border.all(color: const Color(0xFFDCE6FA)),
            boxShadow: const <BoxShadow>[
              BoxShadow(
                color: Color(0x20122F69),
                blurRadius: 34,
                offset: Offset(0, 16),
              ),
            ],
          ),
          child: Container(
            decoration: BoxDecoration(
              gradient: const LinearGradient(
                begin: Alignment.topLeft,
                end: Alignment.bottomRight,
                colors: <Color>[
                  CustomerColors.espresso,
                  CustomerColors.coffee,
                ],
              ),
              borderRadius: BorderRadius.circular(27),
            ),
            child: const Icon(
              Icons.content_cut_rounded,
              size: 42,
              color: Colors.white,
            ),
          ),
        ),
      ),
      const SizedBox(height: 26),
      Container(
        padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
        decoration: BoxDecoration(
          color: Colors.white.withValues(alpha: .78),
          borderRadius: BorderRadius.circular(999),
          border: Border.all(color: const Color(0xFFE1E8F6)),
        ),
        child: const Text(
          'CUSTOMER APP',
          style: TextStyle(
            color: CustomerColors.coffee,
            fontSize: 10,
            fontWeight: FontWeight.w900,
            letterSpacing: 1.3,
          ),
        ),
      ),
      const SizedBox(height: 13),
      Text(
        salonName,
        maxLines: 2,
        overflow: TextOverflow.ellipsis,
        textAlign: TextAlign.center,
        style: Theme.of(context).textTheme.headlineMedium?.copyWith(
          color: CustomerColors.espresso,
          fontWeight: FontWeight.w900,
          letterSpacing: -.7,
        ),
      ),
      const SizedBox(height: 8),
      Text(
        'splash_tagline'.tr,
        textAlign: TextAlign.center,
        style: Theme.of(context).textTheme.bodyMedium?.copyWith(
          color: CustomerColors.textMuted,
          height: 1.5,
        ),
      ),
    ],
  );
}

class _SplashLoading extends StatelessWidget {
  const _SplashLoading();

  @override
  Widget build(BuildContext context) => Container(
    key: const ValueKey<String>('splash-loading'),
    width: double.infinity,
    constraints: const BoxConstraints(maxWidth: 320),
    padding: const EdgeInsets.fromLTRB(20, 18, 20, 19),
    decoration: BoxDecoration(
      color: Colors.white.withValues(alpha: .84),
      borderRadius: BorderRadius.circular(20),
      border: Border.all(color: const Color(0xFFE2E9F7)),
      boxShadow: const <BoxShadow>[
        BoxShadow(
          color: Color(0x0E122F69),
          blurRadius: 24,
          offset: Offset(0, 10),
        ),
      ],
    ),
    child: Column(
      children: <Widget>[
        Row(
          mainAxisAlignment: MainAxisAlignment.center,
          children: <Widget>[
            Container(
              width: 8,
              height: 8,
              decoration: const BoxDecoration(
                color: CustomerColors.success,
                shape: BoxShape.circle,
              ),
            ),
            const SizedBox(width: 9),
            Flexible(
              child: Text(
                'splash_loading'.tr,
                textAlign: TextAlign.center,
                style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                  color: CustomerColors.espresso,
                  fontWeight: FontWeight.w700,
                ),
              ),
            ),
          ],
        ),
        const SizedBox(height: 16),
        ClipRRect(
          borderRadius: BorderRadius.circular(999),
          child: const LinearProgressIndicator(
            minHeight: 5,
            backgroundColor: Color(0xFFE9EFFA),
            color: CustomerColors.coffee,
          ),
        ),
        const SizedBox(height: 12),
        Text(
          'Securely connecting to your salon',
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.bodySmall?.copyWith(
            color: CustomerColors.textMuted,
          ),
        ),
      ],
    ),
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
    constraints: const BoxConstraints(maxWidth: 380),
    padding: const EdgeInsets.all(20),
    decoration: BoxDecoration(
      color: Colors.white.withValues(alpha: .94),
      borderRadius: BorderRadius.circular(22),
      border: Border.all(color: const Color(0xFFF0D4D1)),
      boxShadow: const <BoxShadow>[
        BoxShadow(
          color: Color(0x12122F69),
          blurRadius: 28,
          offset: Offset(0, 12),
        ),
      ],
    ),
    child: Column(
      children: <Widget>[
        Container(
          width: 54,
          height: 54,
          decoration: BoxDecoration(
            color: const Color(0xFFFFF1F0),
            borderRadius: BorderRadius.circular(17),
          ),
          child: const Icon(
            Icons.wifi_off_rounded,
            color: CustomerColors.error,
            size: 28,
          ),
        ),
        const SizedBox(height: 14),
        Text(
          'Connection problem',
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.titleMedium?.copyWith(
            color: CustomerColors.espresso,
            fontWeight: FontWeight.w900,
          ),
        ),
        const SizedBox(height: 8),
        Text(
          (message?.trim().isNotEmpty ?? false)
              ? message!.trim()
              : 'splash_error'.tr,
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.bodySmall?.copyWith(
            color: CustomerColors.textMuted,
            height: 1.55,
          ),
        ),
        const SizedBox(height: 18),
        SizedBox(
          width: double.infinity,
          child: FilledButton.icon(
            onPressed: onRetry,
            icon: const Icon(Icons.refresh_rounded),
            label: Text('retry'.tr),
          ),
        ),
        const SizedBox(height: 10),
        Text(
          'Make sure the API is running and your phone is on the same network.',
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.bodySmall?.copyWith(
            color: CustomerColors.textMuted,
          ),
        ),
      ],
    ),
  );
}

class _SplashFooter extends StatelessWidget {
  const _SplashFooter();

  @override
  Widget build(BuildContext context) => Column(
    children: <Widget>[
      Text(
        'splash_footer'.tr,
        textAlign: TextAlign.center,
        style: Theme.of(context).textTheme.bodySmall?.copyWith(
          color: CustomerColors.textMuted,
          fontWeight: FontWeight.w600,
          letterSpacing: .25,
        ),
      ),
      const SizedBox(height: 7),
      const Text(
        'Fast • Secure • Personal',
        textAlign: TextAlign.center,
        style: TextStyle(
          color: Color(0xFF98A2B3),
          fontSize: 10,
          fontWeight: FontWeight.w600,
          letterSpacing: .35,
        ),
      ),
    ],
  );
}
