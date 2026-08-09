import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/owner_branding_controller.dart';
import '../../../app/owner_theme.dart';
import 'owner_session_controller.dart';

class OwnerLoginPage extends GetView<OwnerSessionController> {
  const OwnerLoginPage({super.key});

  @override
  Widget build(BuildContext context) {
    final branding =
        Get.isRegistered<OwnerBrandingController>()
            ? Get.find<OwnerBrandingController>()
            : null;
    return Scaffold(
      body: DecoratedBox(
        decoration: const BoxDecoration(
          gradient: LinearGradient(
            begin: Alignment.topLeft,
            end: Alignment.bottomRight,
            colors: <Color>[Color(0xFFEFF3FF), OwnerColors.canvas],
          ),
        ),
        child: SafeArea(
          child: Center(
            child: SingleChildScrollView(
              padding: const EdgeInsets.all(24),
              child: ConstrainedBox(
                constraints: const BoxConstraints(maxWidth: 440),
                child: Card(
                  child: Padding(
                    padding: const EdgeInsets.all(28),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: <Widget>[
                        Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: <Widget>[
                            branding == null
                                ? const _OwnerBrandLogo(
                                  salonName: 'Salon',
                                  logoUrl: null,
                                )
                                : Obx(
                                  () => _OwnerBrandLogo(
                                    salonName: branding.salonName.value,
                                    logoUrl: branding.logoUrl.value,
                                  ),
                                ),
                            PopupMenuButton<String>(
                              tooltip: 'language'.tr,
                              onSelected: controller.changeLanguage,
                              itemBuilder:
                                  (context) => <PopupMenuEntry<String>>[
                                    PopupMenuItem(
                                      value: 'en',
                                      child: Text('english'.tr),
                                    ),
                                    PopupMenuItem(
                                      value: 'ar',
                                      child: Text('arabic'.tr),
                                    ),
                                  ],
                              icon: const Icon(Icons.language_rounded),
                            ),
                          ],
                        ),
                        const SizedBox(height: 24),
                        branding == null
                            ? Text(
                              'Salon',
                              style: Theme.of(
                                context,
                              ).textTheme.bodyMedium?.copyWith(
                                color: OwnerColors.royal,
                                fontWeight: FontWeight.w700,
                              ),
                            )
                            : Obx(
                              () => Text(
                                branding.salonName.value,
                                style: Theme.of(
                                  context,
                                ).textTheme.bodyMedium?.copyWith(
                                  color: OwnerColors.royal,
                                  fontWeight: FontWeight.w700,
                                ),
                              ),
                            ),
                        const SizedBox(height: 6),
                        Text(
                          'owner_login'.tr,
                          style: Theme.of(context).textTheme.headlineMedium
                              ?.copyWith(fontWeight: FontWeight.w700),
                        ),
                        const SizedBox(height: 8),
                        Text(
                          'owner_access_required'.tr,
                          style: Theme.of(context).textTheme.bodyMedium
                              ?.copyWith(color: OwnerColors.muted),
                        ),
                        const SizedBox(height: 24),
                        TextField(
                          controller: controller.loginController,
                          keyboardType: TextInputType.emailAddress,
                          textInputAction: TextInputAction.next,
                          decoration: InputDecoration(
                            labelText: 'login_hint'.tr,
                            prefixIcon: const Icon(
                              Icons.person_outline_rounded,
                            ),
                          ),
                        ),
                        const SizedBox(height: 14),
                        TextField(
                          controller: controller.passwordController,
                          obscureText: true,
                          onSubmitted: (_) => controller.login(),
                          decoration: InputDecoration(
                            labelText: 'password'.tr,
                            prefixIcon: const Icon(Icons.lock_outline_rounded),
                          ),
                        ),
                        const SizedBox(height: 16),
                        Obx(() {
                          final error = controller.errorMessage.value;
                          if (error == null || error.isEmpty) {
                            return const SizedBox.shrink();
                          }
                          return Padding(
                            padding: const EdgeInsets.only(bottom: 12),
                            child: Text(
                              error,
                              style: TextStyle(
                                color: Theme.of(context).colorScheme.error,
                              ),
                            ),
                          );
                        }),
                        Obx(
                          () => FilledButton.icon(
                            onPressed:
                                controller.isSubmitting.value
                                    ? null
                                    : controller.login,
                            icon:
                                controller.isSubmitting.value
                                    ? const SizedBox.square(
                                      dimension: 18,
                                      child: CircularProgressIndicator(
                                        strokeWidth: 2,
                                      ),
                                    )
                                    : const Icon(Icons.login_rounded),
                            label: Text('sign_in'.tr),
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
}

class _OwnerBrandLogo extends StatelessWidget {
  const _OwnerBrandLogo({required this.salonName, required this.logoUrl});

  final String salonName;
  final String? logoUrl;

  @override
  Widget build(BuildContext context) {
    final normalizedName = salonName.trim();
    final initial =
        normalizedName.isEmpty
            ? 'K'
            : normalizedName.substring(0, 1).toUpperCase();
    return Container(
      width: 58,
      height: 58,
      alignment: Alignment.center,
      clipBehavior: Clip.antiAlias,
      decoration: BoxDecoration(
        gradient: const LinearGradient(
          colors: <Color>[OwnerColors.navy, OwnerColors.royal],
        ),
        borderRadius: BorderRadius.circular(18),
        boxShadow: const <BoxShadow>[
          BoxShadow(
            color: Color(0x332962FF),
            blurRadius: 20,
            offset: Offset(0, 8),
          ),
        ],
      ),
      child:
          logoUrl == null
              ? Text(
                initial,
                style: Theme.of(
                  context,
                ).textTheme.headlineSmall?.copyWith(color: Colors.white),
              )
              : Image.network(
                logoUrl!,
                width: 58,
                height: 58,
                fit: BoxFit.cover,
                errorBuilder:
                    (_, _, _) => Text(
                      initial,
                      style: Theme.of(
                        context,
                      ).textTheme.headlineSmall?.copyWith(color: Colors.white),
                    ),
              ),
    );
  }
}
