import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/customer_components.dart';
import '../../../app/customer_theme.dart';
import '../../catalog/domain/customer_catalog.dart';
import '../../catalog/presentation/customer_catalog_controller.dart';
import '../../catalog/presentation/customer_service_details_page.dart';
import '../../session/presentation/customer_recovery_pages.dart';
import '../../session/presentation/customer_session_controller.dart';
import '../../profile/domain/customer_profile.dart';
import '../../profile/presentation/customer_profile_controller.dart';

class CustomerHomePage extends StatelessWidget {
  const CustomerHomePage({super.key});

  @override
  Widget build(BuildContext context) {
    final session = Get.find<CustomerSessionController>();
    final catalogController = Get.find<CustomerCatalogController>();
    final profileController = Get.find<CustomerProfileController>();
    return Scaffold(
      appBar: AppBar(
        title: Text('app_title'.tr),
        actions: <Widget>[
          IconButton(
            tooltip: 'refresh'.tr,
            onPressed: catalogController.load,
            icon: const Icon(Icons.refresh_rounded),
          ),
          PopupMenuButton<String>(
            tooltip: 'language'.tr,
            onSelected: session.changeLanguage,
            itemBuilder:
                (_) => <PopupMenuEntry<String>>[
                  PopupMenuItem(value: 'en', child: Text('english'.tr)),
                  PopupMenuItem(value: 'ar', child: Text('arabic'.tr)),
                ],
            icon: const Icon(Icons.language_rounded),
          ),
        ],
      ),
      body: SafeArea(
        child: Obx(() {
          if (session.isInitializing.value ||
              (catalogController.isLoading.value &&
                  catalogController.catalog.value == null)) {
            return const Center(child: CircularProgressIndicator());
          }
          final catalog = catalogController.catalog.value;
          final error = catalogController.errorMessage.value;
          if (catalog == null) {
            return _CatalogError(
              message: error,
              onRetry: catalogController.load,
            );
          }
          return RefreshIndicator(
            onRefresh:
                () =>
                    catalogController.load(branchId: catalog.selectedBranchId),
            child: ListView(
              padding: const EdgeInsets.all(20),
              children: <Widget>[
                _SalonHero(salonName: catalog.salonName),
                const SizedBox(height: 20),
                if (session.hasAuthenticatedSession.value)
                  _ProfileCard(
                    controller: profileController,
                    onEdit:
                        (profile) => _showProfileDialog(
                          context,
                          profileController,
                          profile,
                        ),
                    onSignOut: session.clearSession,
                  )
                else
                  LayoutBuilder(
                    builder: (context, constraints) {
                      final signIn = FilledButton.icon(
                        onPressed:
                            () => _showAuthenticationDialog(
                              context,
                              session,
                              activate: false,
                            ),
                        icon: const Icon(Icons.login_rounded),
                        label: Text('sign_in'.tr),
                      );
                      final activate = OutlinedButton.icon(
                        onPressed:
                            () => _showAuthenticationDialog(
                              context,
                              session,
                              activate: true,
                            ),
                        icon: const Icon(Icons.key_rounded),
                        label: Text(
                          'activate_account'.tr,
                          maxLines: 1,
                          overflow: TextOverflow.fade,
                        ),
                      );
                      if (constraints.maxWidth < 420) {
                        return Column(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: <Widget>[
                            signIn,
                            const SizedBox(height: 10),
                            activate,
                          ],
                        );
                      }
                      return Row(
                        children: <Widget>[
                          Expanded(child: signIn),
                          const SizedBox(width: 10),
                          Expanded(child: activate),
                        ],
                      );
                    },
                  ),
                const SizedBox(height: 24),
                DropdownButtonFormField<String>(
                  initialValue: catalog.selectedBranchId,
                  decoration: InputDecoration(
                    labelText: 'branch'.tr,
                    prefixIcon: const Icon(Icons.storefront_rounded),
                    border: const OutlineInputBorder(),
                  ),
                  items: catalog.branches
                      .map(
                        (branch) => DropdownMenuItem<String>(
                          value: branch.id,
                          child: Text(branch.name),
                        ),
                      )
                      .toList(growable: false),
                  onChanged:
                      catalogController.isLoading.value
                          ? null
                          : (value) {
                            if (value != null &&
                                value != catalog.selectedBranchId) {
                              catalogController.load(branchId: value);
                            }
                          },
                ),
                if (error != null) ...<Widget>[
                  const SizedBox(height: 12),
                  Text(
                    error,
                    style: TextStyle(
                      color: Theme.of(context).colorScheme.error,
                    ),
                  ),
                ],
                const SizedBox(height: 20),
                if (catalog.categories.isEmpty)
                  Padding(
                    padding: const EdgeInsets.symmetric(vertical: 48),
                    child: Center(child: Text('no_services'.tr)),
                  )
                else
                  ...catalog.categories.map(
                    (category) =>
                        _CategorySection(category: category, catalog: catalog),
                  ),
              ],
            ),
          );
        }),
      ),
    );
  }

  Future<void> _showAuthenticationDialog(
    BuildContext context,
    CustomerSessionController session, {
    required bool activate,
  }) async {
    session.authenticationError.value = null;
    final identityController = TextEditingController();
    final passwordController = TextEditingController();
    final formKey = GlobalKey<FormState>();
    await showDialog<void>(
      context: context,
      builder:
          (dialogContext) => AlertDialog(
            title: Text((activate ? 'activate_account' : 'sign_in').tr),
            content: Form(
              key: formKey,
              child: Obx(
                () => Column(
                  mainAxisSize: MainAxisSize.min,
                  children: <Widget>[
                    TextFormField(
                      controller: identityController,
                      textCapitalization:
                          activate
                              ? TextCapitalization.characters
                              : TextCapitalization.none,
                      keyboardType:
                          activate ? TextInputType.text : TextInputType.phone,
                      decoration: InputDecoration(
                        labelText: (activate ? 'activation_code' : 'phone').tr,
                        border: const OutlineInputBorder(),
                      ),
                      validator:
                          (value) =>
                              value == null || value.trim().isEmpty
                                  ? 'required_field'.tr
                                  : null,
                    ),
                    const SizedBox(height: 12),
                    TextFormField(
                      controller: passwordController,
                      obscureText: true,
                      decoration: InputDecoration(
                        labelText: 'password'.tr,
                        border: const OutlineInputBorder(),
                      ),
                      validator:
                          (value) =>
                              value == null || value.length < 8
                                  ? 'password_minimum'.tr
                                  : null,
                    ),
                    if (!activate)
                      Align(
                        alignment: AlignmentDirectional.centerEnd,
                        child: TextButton(
                          onPressed: () {
                            Navigator.pop(dialogContext);
                            Get.to<void>(
                              () => const CustomerForgotPasswordPage(),
                            );
                          },
                          child: Text('forgot_password'.tr),
                        ),
                      ),
                    if (session.authenticationError.value
                        case final error?) ...<Widget>[
                      const SizedBox(height: 12),
                      Text(
                        error,
                        style: TextStyle(
                          color: Theme.of(context).colorScheme.error,
                        ),
                      ),
                    ],
                  ],
                ),
              ),
            ),
            actions: <Widget>[
              TextButton(
                onPressed:
                    session.isSubmitting.value
                        ? null
                        : () => Navigator.pop(dialogContext),
                child: Text('cancel'.tr),
              ),
              Obx(
                () => FilledButton(
                  onPressed:
                      session.isSubmitting.value
                          ? null
                          : () async {
                            if (!(formKey.currentState?.validate() ?? false)) {
                              return;
                            }
                            final success =
                                activate
                                    ? await session.activate(
                                      identityController.text,
                                      passwordController.text,
                                    )
                                    : await session.signIn(
                                      identityController.text,
                                      passwordController.text,
                                    );
                            if (success && dialogContext.mounted) {
                              Navigator.pop(dialogContext);
                            }
                          },
                  child:
                      session.isSubmitting.value
                          ? const SizedBox.square(
                            dimension: 18,
                            child: CircularProgressIndicator(strokeWidth: 2),
                          )
                          : Text((activate ? 'activate' : 'sign_in').tr),
                ),
              ),
            ],
          ),
    );
    identityController.dispose();
    passwordController.dispose();
  }

  Future<void> _showProfileDialog(
    BuildContext context,
    CustomerProfileController controller,
    CustomerProfile profile,
  ) async {
    final name = TextEditingController(text: profile.fullName);
    final email = TextEditingController(text: profile.email ?? '');
    final address = TextEditingController(text: profile.addressLine1 ?? '');
    final locality = TextEditingController(text: profile.locality ?? '');
    final postalCode = TextEditingController(text: profile.postalCode ?? '');
    final formKey = GlobalKey<FormState>();
    var gender = profile.gender ?? '';
    var dateOfBirth = profile.dateOfBirth;
    await showDialog<void>(
      context: context,
      builder:
          (dialogContext) => StatefulBuilder(
            builder:
                (context, setState) => AlertDialog(
                  title: Text('edit_profile'.tr),
                  content: SizedBox(
                    width: 480,
                    child: Form(
                      key: formKey,
                      child: SingleChildScrollView(
                        child: Column(
                          mainAxisSize: MainAxisSize.min,
                          children: <Widget>[
                            TextFormField(
                              controller: name,
                              decoration: InputDecoration(
                                labelText: 'full_name'.tr,
                                border: const OutlineInputBorder(),
                              ),
                              validator:
                                  (value) =>
                                      value == null || value.trim().isEmpty
                                          ? 'required_field'.tr
                                          : null,
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: email,
                              keyboardType: TextInputType.emailAddress,
                              decoration: InputDecoration(
                                labelText: 'email'.tr,
                                border: const OutlineInputBorder(),
                              ),
                            ),
                            const SizedBox(height: 12),
                            DropdownButtonFormField<String>(
                              initialValue: gender,
                              decoration: InputDecoration(
                                labelText: 'gender'.tr,
                                border: const OutlineInputBorder(),
                              ),
                              items: <String>[
                                    '',
                                    'MALE',
                                    'FEMALE',
                                    'OTHER',
                                    'PREFER_NOT_TO_SAY',
                                  ]
                                  .map(
                                    (value) => DropdownMenuItem<String>(
                                      value: value,
                                      child: Text(
                                        value.isEmpty
                                            ? 'not_specified'.tr
                                            : value.toLowerCase().tr,
                                      ),
                                    ),
                                  )
                                  .toList(growable: false),
                              onChanged:
                                  (value) =>
                                      setState(() => gender = value ?? ''),
                            ),
                            const SizedBox(height: 12),
                            ListTile(
                              shape: RoundedRectangleBorder(
                                side: BorderSide(
                                  color: Theme.of(context).colorScheme.outline,
                                ),
                                borderRadius: BorderRadius.circular(4),
                              ),
                              title: Text('date_of_birth'.tr),
                              subtitle: Text(
                                dateOfBirth == null
                                    ? 'not_specified'.tr
                                    : MaterialLocalizations.of(
                                      context,
                                    ).formatMediumDate(dateOfBirth!),
                              ),
                              trailing: const Icon(
                                Icons.calendar_month_rounded,
                              ),
                              onTap: () async {
                                final selected = await showDatePicker(
                                  context: context,
                                  initialDate: dateOfBirth ?? DateTime(1990),
                                  firstDate: DateTime(1900),
                                  lastDate: DateTime.now(),
                                );
                                if (selected != null) {
                                  setState(() => dateOfBirth = selected);
                                }
                              },
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: address,
                              decoration: InputDecoration(
                                labelText: 'address'.tr,
                                border: const OutlineInputBorder(),
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: locality,
                              decoration: InputDecoration(
                                labelText: 'locality'.tr,
                                border: const OutlineInputBorder(),
                              ),
                            ),
                            const SizedBox(height: 12),
                            TextFormField(
                              controller: postalCode,
                              decoration: InputDecoration(
                                labelText: 'postal_code'.tr,
                                border: const OutlineInputBorder(),
                              ),
                            ),
                            Obx(
                              () =>
                                  controller.errorMessage.value == null
                                      ? const SizedBox.shrink()
                                      : Padding(
                                        padding: const EdgeInsets.only(top: 12),
                                        child: Text(
                                          controller.errorMessage.value!,
                                          style: TextStyle(
                                            color:
                                                Theme.of(
                                                  context,
                                                ).colorScheme.error,
                                          ),
                                        ),
                                      ),
                            ),
                          ],
                        ),
                      ),
                    ),
                  ),
                  actions: <Widget>[
                    TextButton(
                      onPressed:
                          controller.isSaving.value
                              ? null
                              : () => Navigator.pop(dialogContext),
                      child: Text('cancel'.tr),
                    ),
                    Obx(
                      () => FilledButton(
                        onPressed:
                            controller.isSaving.value
                                ? null
                                : () async {
                                  if (!(formKey.currentState?.validate() ??
                                      false)) {
                                    return;
                                  }
                                  final saved = await controller.save(
                                    CustomerProfileDraft(
                                      fullName: name.text,
                                      email: email.text,
                                      gender: gender,
                                      dateOfBirth: dateOfBirth,
                                      preferredLanguageCode:
                                          profile.preferredLanguageCode ?? '',
                                      addressLine1: address.text,
                                      addressLine2: profile.addressLine2 ?? '',
                                      locality: locality.text,
                                      administrativeArea:
                                          profile.administrativeArea ?? '',
                                      postalCode: postalCode.text,
                                      versionNumber: profile.versionNumber,
                                    ),
                                  );
                                  if (saved && dialogContext.mounted) {
                                    Navigator.pop(dialogContext);
                                  }
                                },
                        child:
                            controller.isSaving.value
                                ? const SizedBox.square(
                                  dimension: 18,
                                  child: CircularProgressIndicator(
                                    strokeWidth: 2,
                                  ),
                                )
                                : Text('save'.tr),
                      ),
                    ),
                  ],
                ),
          ),
    );
    name.dispose();
    email.dispose();
    address.dispose();
    locality.dispose();
    postalCode.dispose();
  }
}

class _ProfileCard extends StatelessWidget {
  const _ProfileCard({
    required this.controller,
    required this.onEdit,
    required this.onSignOut,
  });

  final CustomerProfileController controller;
  final void Function(CustomerProfile profile) onEdit;
  final Future<void> Function() onSignOut;

  @override
  Widget build(BuildContext context) => Obx(() {
    final profile = controller.profile.value;
    if (controller.isLoading.value && profile == null) {
      return const Card(
        child: Padding(
          padding: EdgeInsets.all(20),
          child: Center(child: CircularProgressIndicator()),
        ),
      );
    }
    if (profile == null) {
      return Card(
        child: ListTile(
          leading: const Icon(Icons.account_circle_outlined),
          title: Text(
            controller.errorMessage.value ?? 'profile_unavailable'.tr,
          ),
          trailing: IconButton(
            onPressed: controller.load,
            icon: const Icon(Icons.refresh_rounded),
          ),
        ),
      );
    }
    return Card(
      child: ListTile(
        leading: const CircleAvatar(child: Icon(Icons.person_rounded)),
        title: Text(profile.fullName),
        subtitle: Text('${profile.mobile}\n${profile.code}'),
        isThreeLine: true,
        onTap: () => onEdit(profile),
        trailing: PopupMenuButton<String>(
          onSelected: (value) {
            if (value == 'edit') onEdit(profile);
            if (value == 'logout') onSignOut();
          },
          itemBuilder:
              (_) => <PopupMenuEntry<String>>[
                PopupMenuItem(value: 'edit', child: Text('edit_profile'.tr)),
                PopupMenuItem(value: 'logout', child: Text('sign_out'.tr)),
              ],
        ),
      ),
    );
  });
}

class _SalonHero extends StatelessWidget {
  const _SalonHero({required this.salonName});

  final String salonName;

  @override
  Widget build(BuildContext context) => Container(
    constraints: const BoxConstraints(minHeight: 148),
    padding: const EdgeInsets.all(18),
    decoration: BoxDecoration(
      borderRadius: BorderRadius.circular(24),
      gradient: const LinearGradient(
        begin: Alignment.topLeft,
        end: Alignment.bottomRight,
        colors: <Color>[
          Color(0xFF0D2454),
          Color(0xFF1E4FD0),
          Color(0xFF2962FF),
        ],
        stops: <double>[0, 0.62, 1],
      ),
      boxShadow: const <BoxShadow>[
        BoxShadow(
          color: Color(0x332962FF),
          blurRadius: 28,
          offset: Offset(0, 14),
        ),
      ],
    ),
    child: Stack(
      children: <Widget>[
        PositionedDirectional(
          top: -36,
          end: -26,
          child: Container(
            width: 128,
            height: 128,
            decoration: BoxDecoration(
              shape: BoxShape.circle,
              border: Border.all(color: const Color(0x33FFFFFF), width: 18),
            ),
          ),
        ),
        PositionedDirectional(
          bottom: -54,
          end: 54,
          child: Container(
            width: 104,
            height: 104,
            decoration: const BoxDecoration(
              shape: BoxShape.circle,
              color: Color(0x1594B0FF),
            ),
          ),
        ),
        Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisAlignment: MainAxisAlignment.center,
          children: <Widget>[
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
              decoration: BoxDecoration(
                color: const Color(0x20FFFFFF),
                borderRadius: BorderRadius.circular(999),
                border: Border.all(color: const Color(0x2EFFFFFF)),
              ),
              child: Text(
                'app_title'.tr.toUpperCase(),
                style: Theme.of(context).textTheme.labelMedium?.copyWith(
                  color: const Color(0xFFDCE6FF),
                  letterSpacing: 1.2,
                ),
              ),
            ),
            const SizedBox(height: 12),
            Text(
              salonName,
              maxLines: 2,
              overflow: TextOverflow.ellipsis,
              style: Theme.of(context).textTheme.headlineSmall?.copyWith(
                color: Colors.white,
                height: 1.12,
              ),
            ),
            const SizedBox(height: 8),
            Text(
              'browse_services'.tr,
              maxLines: 2,
              style: Theme.of(
                context,
              ).textTheme.bodyMedium?.copyWith(color: const Color(0xFFDCE6FF)),
            ),
          ],
        ),
      ],
    ),
  );
}

class _CategorySection extends StatelessWidget {
  const _CategorySection({required this.category, required this.catalog});

  final CustomerCatalogCategory category;
  final CustomerCatalog catalog;

  @override
  Widget build(BuildContext context) {
    final isArabic = Get.locale?.languageCode == 'ar';
    final categoryName =
        isArabic && category.nameArabic.isNotEmpty
            ? category.nameArabic
            : category.nameEnglish;
    return Padding(
      padding: const EdgeInsets.only(bottom: 20),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: <Widget>[
          CustomerSectionHeader(title: categoryName),
          const SizedBox(height: 12),
          ...category.services.map(
            (service) => _ServiceCard(
              service: service,
              catalog: catalog,
              isArabic: isArabic,
            ),
          ),
        ],
      ),
    );
  }
}

class _ServiceCard extends StatelessWidget {
  const _ServiceCard({
    required this.service,
    required this.catalog,
    required this.isArabic,
  });

  final CustomerCatalogService service;
  final CustomerCatalog catalog;
  final bool isArabic;

  @override
  Widget build(BuildContext context) {
    final name =
        isArabic && service.nameArabic.isNotEmpty
            ? service.nameArabic
            : service.nameEnglish;
    final description =
        isArabic ? service.descriptionArabic : service.descriptionEnglish;
    final formattedPrice = service.price.toStringAsFixed(
      catalog.currencyDecimalDigits,
    );
    return Card(
      margin: const EdgeInsets.only(bottom: 10),
      child: InkWell(
        borderRadius: BorderRadius.circular(16),
        onTap:
            () => Get.to<void>(
              () => CustomerServiceDetailsPage(
                service: service,
                catalog: catalog,
              ),
            ),
        child: Padding(
          padding: const EdgeInsets.all(14),
          child: Row(
            children: <Widget>[
              CustomerInitialsAvatar(label: name),
              const SizedBox(width: 14),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: <Widget>[
                    Text(name, style: Theme.of(context).textTheme.titleMedium),
                    const SizedBox(height: 4),
                    Text(
                      '${service.durationMinutes} ${'minutes'.tr}',
                      style: Theme.of(context).textTheme.bodySmall?.copyWith(
                        color: CustomerColors.textMuted,
                      ),
                    ),
                    if (description != null &&
                        description.trim().isNotEmpty) ...<Widget>[
                      const SizedBox(height: 4),
                      Text(
                        description.trim(),
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: Theme.of(context).textTheme.bodySmall?.copyWith(
                          color: CustomerColors.textMuted,
                        ),
                      ),
                    ],
                    const SizedBox(height: 6),
                    Text(
                      '${catalog.currencySymbol} $formattedPrice',
                      style: Theme.of(context).textTheme.labelLarge,
                    ),
                  ],
                ),
              ),
              const SizedBox(width: 8),
              const Icon(
                Icons.chevron_right_rounded,
                color: CustomerColors.textMuted,
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _CatalogError extends StatelessWidget {
  const _CatalogError({required this.message, required this.onRetry});

  final String? message;
  final Future<void> Function({String? branchId}) onRetry;

  @override
  Widget build(BuildContext context) => Center(
    child: Padding(
      padding: const EdgeInsets.all(24),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: <Widget>[
          const Icon(Icons.cloud_off_rounded, size: 44),
          const SizedBox(height: 12),
          Text(message ?? 'request_failed'.tr, textAlign: TextAlign.center),
          const SizedBox(height: 16),
          FilledButton.icon(
            onPressed: onRetry,
            icon: const Icon(Icons.refresh_rounded),
            label: Text('retry'.tr),
          ),
        ],
      ),
    ),
  );
}
