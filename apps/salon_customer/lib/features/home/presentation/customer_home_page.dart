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
import '../../booking/presentation/customer_booking_controller.dart';
import '../../booking/domain/customer_booking_models.dart';
import '../../booking/presentation/customer_booking_flow_pages.dart';
import '../../booking/presentation/customer_booking_management_pages.dart';
import '../../benefits/presentation/customer_benefits_page.dart';
import '../../engagement/presentation/customer_engagement_pages.dart';
import '../../loyalty/presentation/customer_loyalty_controller.dart';
import '../../offers/presentation/customer_offer_controller.dart';
import '../../preferences/presentation/customer_preference_controller.dart';

class CustomerHomePage extends StatefulWidget {
  const CustomerHomePage({super.key});

  @override
  State<CustomerHomePage> createState() => _CustomerHomePageState();
}

class _CustomerHomePageState extends State<CustomerHomePage> {
  final _searchController = TextEditingController();
  String _query = '';
  String? _selectedCategoryId;
  String? _loadedBranchId;

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final session = Get.find<CustomerSessionController>();
    final catalogController = Get.find<CustomerCatalogController>();
    final profileController = Get.find<CustomerProfileController>();
    return Scaffold(
      body: SafeArea(
        child: Obx(() {
          if (session.isInitializing.value ||
              (catalogController.isLoading.value &&
                  catalogController.catalog.value == null)) {
            return const CustomerLoadingState(
              label: 'Preparing your salon experience…',
            );
          }
          final catalog = catalogController.catalog.value;
          final hasCatalogRefreshError =
              catalogController.errorMessage.value != null;
          if (catalog == null) {
            return _CatalogError(onRetry: catalogController.load);
          }
          final bookingController = Get.find<CustomerBookingController>();
          final loyaltyController = Get.find<CustomerLoyaltyController>();
          final offerController = Get.find<CustomerOfferController>();
          final preferenceController = Get.find<CustomerPreferenceController>();
          final isAuthenticated = session.hasAuthenticatedSession.value;
          if (isAuthenticated && _loadedBranchId != catalog.selectedBranchId) {
            _loadedBranchId = catalog.selectedBranchId;
            WidgetsBinding.instance.addPostFrameCallback((_) {
              profileController.load();
              bookingController.loadHomeData(
                branchId: catalog.selectedBranchId,
                serviceIds: catalog.categories
                    .expand((category) => category.services)
                    .where((service) => service.isBookable)
                    .map((service) => service.id),
              );
              loyaltyController.load();
              offerController.load(catalog.selectedBranchId);
              preferenceController.load('SERVICE');
            });
          }
          final serviceCategories =
              _selectedCategoryId == null
                  ? catalog.categories
                  : catalog.categories
                      .where((category) => category.id == _selectedCategoryId)
                      .toList(growable: false);
          final services = serviceCategories
              .expand((category) => category.services)
              .where((service) {
                final query = _query.trim().toLowerCase();
                return query.isEmpty ||
                    service.nameEnglish.toLowerCase().contains(query) ||
                    service.nameArabic.toLowerCase().contains(query);
              })
              .toList(growable: false);
          final bookedServiceNames =
              bookingController.bookingHistory
                  .expand((booking) => booking.serviceNames)
                  .map((name) => name.trim().toLowerCase())
                  .where((name) => name.isNotEmpty)
                  .toSet();
          final favouriteServiceIds =
              preferenceController.serviceFavourites
                  .map((favourite) => favourite.targetId)
                  .toSet();
          final reviewCandidate =
              bookingController.bookingHistory
                  .where(
                    (booking) =>
                        booking.status.toUpperCase() == 'COMPLETED' &&
                        !booking.hasReview,
                  )
                  .firstOrNull;
          final hasPersonalizedServices = services.any(
            (service) =>
                favouriteServiceIds.contains(service.id) ||
                bookedServiceNames.contains(service.nameEnglish.toLowerCase()),
          );
          if (hasPersonalizedServices && _query.trim().isEmpty) {
            services.sort((left, right) {
              final leftFavourite = favouriteServiceIds.contains(left.id);
              final rightFavourite = favouriteServiceIds.contains(right.id);
              if (leftFavourite != rightFavourite) {
                return leftFavourite ? -1 : 1;
              }
              final leftBooked = bookedServiceNames.contains(
                left.nameEnglish.toLowerCase(),
              );
              final rightBooked = bookedServiceNames.contains(
                right.nameEnglish.toLowerCase(),
              );
              if (leftBooked == rightBooked) return 0;
              return leftBooked ? -1 : 1;
            });
          }
          final screenWidth = MediaQuery.sizeOf(context).width;
          final textScale = MediaQuery.textScalerOf(context).scale(1);
          final serviceCardWidth = ((screenWidth - 32) * 0.46).clamp(
            156.0,
            190.0,
          );
          final serviceListHeight =
              224.0 + ((textScale - 1).clamp(0.0, 0.6) * 72);
          return RefreshIndicator(
            onRefresh: () async {
              await catalogController.load(branchId: catalog.selectedBranchId);
              if (isAuthenticated) {
                await Future.wait(<Future<void>>[
                  profileController.load(),
                  bookingController.loadHomeData(
                    branchId: catalog.selectedBranchId,
                    serviceIds: catalog.categories
                        .expand((category) => category.services)
                        .where((service) => service.isBookable)
                        .map((service) => service.id),
                  ),
                  loyaltyController.load(),
                  offerController.load(catalog.selectedBranchId),
                  preferenceController.load('SERVICE'),
                ]);
              }
            },
            child: ListView(
              padding: const EdgeInsets.fromLTRB(16, 10, 16, 24),
              children: <Widget>[
                _HomeHeader(
                  salonName: catalog.salonName,
                  customerName: profileController.profile.value?.fullName,
                  authenticated: isAuthenticated,
                  onSignIn:
                      () => _showAuthenticationDialog(
                        context,
                        session,
                        activate: false,
                      ),
                  onNotifications:
                      () =>
                          Get.to<void>(() => const CustomerNotificationsPage()),
                  onProfile:
                      profileController.profile.value == null
                          ? null
                          : () => _showProfileDialog(
                            context,
                            profileController,
                            profileController.profile.value!,
                          ),
                ),
                const SizedBox(height: 14),
                _BranchPicker(
                  catalog: catalog,
                  enabled: !catalogController.isLoading.value,
                  onChanged: (value) => catalogController.load(branchId: value),
                ),
                const SizedBox(height: 10),
                SizedBox(
                  height: 48 + ((textScale - 1).clamp(0.0, 0.6) * 24),
                  child: TextField(
                    controller: _searchController,
                    onChanged:
                        (value) => setState(() {
                          _query = value;
                          if (value.isNotEmpty) _selectedCategoryId = null;
                        }),
                    decoration: InputDecoration(
                      hintText: 'search_services'.tr,
                      prefixIcon: const Icon(Icons.search_rounded, size: 21),
                      suffixIcon:
                          _query.isEmpty
                              ? null
                              : IconButton(
                                onPressed: () {
                                  _searchController.clear();
                                  setState(() => _query = '');
                                },
                                icon: const Icon(Icons.close_rounded),
                              ),
                      contentPadding: const EdgeInsets.symmetric(vertical: 10),
                      border: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(14),
                      ),
                    ),
                  ),
                ),
                if (hasCatalogRefreshError) ...<Widget>[
                  const SizedBox(height: 12),
                  const Text(
                    "Some salon information couldn't refresh. Showing the last available details.",
                    style: TextStyle(color: CustomerColors.error),
                  ),
                ],
                const SizedBox(height: 14),
                _BookingHero(
                  onBook:
                      services.isEmpty
                          ? null
                          : () => Get.to<void>(
                            () => CustomerStaffSelectionPage(
                              service: services.first,
                              catalog: catalog,
                            ),
                          ),
                ),
                const SizedBox(height: 12),
                const _BookingTrustRow(),
                const SizedBox(height: 16),
                _CategoryShortcuts(
                  categories: catalog.categories,
                  selectedCategoryId: _selectedCategoryId,
                  onSelected:
                      (categoryId) => setState(
                        () =>
                            _selectedCategoryId =
                                _selectedCategoryId == categoryId
                                    ? null
                                    : categoryId,
                      ),
                ),
                const SizedBox(height: 18),
                if (isAuthenticated) ...<Widget>[
                  _UpcomingBookingCard(controller: bookingController),
                  const SizedBox(height: 16),
                  if (reviewCandidate != null) ...<Widget>[
                    _ReviewPromptCard(
                      booking: reviewCandidate,
                      catalog: catalog,
                    ),
                    const SizedBox(height: 16),
                  ],
                  _HomeBenefitsRow(
                    loyaltyController: loyaltyController,
                    onBenefits:
                        () => Get.to<void>(() => const CustomerBenefitsPage()),
                  ),
                  const SizedBox(height: 22),
                  _HomeOffers(controller: offerController),
                  const SizedBox(height: 22),
                ],
                _HomeSectionTitle(
                  title:
                      hasPersonalizedServices
                          ? 'recommended_for_you'.tr
                          : 'popular_services'.tr,
                  subtitle:
                      hasPersonalizedServices
                          ? 'based_on_your_bookings'.tr
                          : 'top_picks_selected_salon'.tr,
                ),
                const SizedBox(height: 12),
                if (services.isEmpty)
                  Padding(
                    padding: const EdgeInsets.symmetric(vertical: 48),
                    child: Center(child: Text('no_services'.tr)),
                  )
                else
                  SizedBox(
                    height: serviceListHeight,
                    child: ListView.separated(
                      scrollDirection: Axis.horizontal,
                      itemCount: services.take(6).length,
                      separatorBuilder: (_, _) => const SizedBox(width: 12),
                      itemBuilder:
                          (context, index) => CustomerHomeServiceCard(
                            service: services[index],
                            catalog: catalog,
                            width: serviceCardWidth,
                            nextSlot:
                                bookingController.nextSlots[services[index].id],
                            recommended:
                                hasPersonalizedServices &&
                                (favouriteServiceIds.contains(
                                      services[index].id,
                                    ) ||
                                    bookedServiceNames.contains(
                                      services[index].nameEnglish.toLowerCase(),
                                    )),
                            recommendationLabel:
                                favouriteServiceIds.contains(services[index].id)
                                    ? 'saved'.tr
                                    : null,
                          ),
                    ),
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
                                        child: const Text(
                                          'Profile changes were not saved. Check your connection and try again.',
                                          style: TextStyle(
                                            color: CustomerColors.error,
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

class _HomeHeader extends StatelessWidget {
  const _HomeHeader({
    required this.salonName,
    required this.customerName,
    required this.authenticated,
    required this.onSignIn,
    required this.onNotifications,
    required this.onProfile,
  });

  final String salonName;
  final String? customerName;
  final bool authenticated;
  final VoidCallback onSignIn;
  final VoidCallback onNotifications;
  final VoidCallback? onProfile;

  @override
  Widget build(BuildContext context) {
    final firstName = customerName?.trim().split(RegExp(r'\s+')).firstOrNull;
    return Row(
      children: <Widget>[
        InkWell(
          onTap: onProfile,
          customBorder: const CircleBorder(),
          child: Container(
            width: 44,
            height: 44,
            decoration: const BoxDecoration(
              color: CustomerColors.espresso,
              shape: BoxShape.circle,
            ),
            alignment: Alignment.center,
            child: Text(
              salonName.isEmpty
                  ? 'K'
                  : salonName.characters.first.toUpperCase(),
              style: const TextStyle(
                color: Colors.white,
                fontSize: 19,
                fontWeight: FontWeight.w700,
              ),
            ),
          ),
        ),
        const SizedBox(width: 12),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: <Widget>[
              Text(
                authenticated
                    ? '${'good_morning'.tr}, ${firstName ?? 'customer'.tr}'
                    : 'Welcome',
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: Theme.of(
                  context,
                ).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.w700),
              ),
              const SizedBox(height: 1),
              Text(
                authenticated ? salonName : 'Find your next salon visit',
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: Theme.of(context).textTheme.bodySmall?.copyWith(
                  color: CustomerColors.textMuted,
                ),
              ),
            ],
          ),
        ),
        if (authenticated)
          IconButton(
            onPressed: onNotifications,
            tooltip: 'notifications'.tr,
            icon: const Icon(Icons.notifications_none_rounded),
          )
        else
          TextButton.icon(
            onPressed: onSignIn,
            icon: const Icon(Icons.person_outline_rounded, size: 19),
            label: Text('sign_in'.tr),
          ),
      ],
    );
  }
}

class _BranchPicker extends StatelessWidget {
  const _BranchPicker({
    required this.catalog,
    required this.enabled,
    required this.onChanged,
  });

  final CustomerCatalog catalog;
  final bool enabled;
  final ValueChanged<String> onChanged;

  @override
  Widget build(BuildContext context) {
    final selected =
        catalog.branches
            .where((branch) => branch.id == catalog.selectedBranchId)
            .firstOrNull;
    final textScale = MediaQuery.textScalerOf(context).scale(1);
    return PopupMenuButton<String>(
      enabled: enabled,
      onSelected: onChanged,
      itemBuilder:
          (context) => catalog.branches
              .map(
                (branch) => PopupMenuItem<String>(
                  value: branch.id,
                  child: Row(
                    children: <Widget>[
                      if (branch.id == catalog.selectedBranchId)
                        const Padding(
                          padding: EdgeInsetsDirectional.only(end: 10),
                          child: Icon(
                            Icons.check_rounded,
                            color: CustomerColors.success,
                          ),
                        ),
                      Expanded(child: Text(branch.name)),
                    ],
                  ),
                ),
              )
              .toList(growable: false),
      child: Container(
        height: 54 + ((textScale - 1).clamp(0.0, 0.6) * 34),
        padding: const EdgeInsets.symmetric(horizontal: 13),
        decoration: BoxDecoration(
          color: CustomerColors.cream,
          borderRadius: BorderRadius.circular(14),
        ),
        child: Row(
          children: <Widget>[
            const Icon(
              Icons.location_on_outlined,
              size: 21,
              color: CustomerColors.coffee,
            ),
            const SizedBox(width: 10),
            Expanded(
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                crossAxisAlignment: CrossAxisAlignment.start,
                children: <Widget>[
                  Text(
                    selected?.name ?? catalog.salonName,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: Theme.of(context).textTheme.labelLarge,
                  ),
                  const SizedBox(height: 1),
                  Text(
                    'online_booking_available'.tr,
                    style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: CustomerColors.success,
                      fontSize: 11,
                    ),
                  ),
                ],
              ),
            ),
            const Icon(Icons.keyboard_arrow_down_rounded),
          ],
        ),
      ),
    );
  }
}

class _BookingHero extends StatelessWidget {
  const _BookingHero({required this.onBook});

  final VoidCallback? onBook;

  @override
  Widget build(BuildContext context) {
    final textScale = MediaQuery.textScalerOf(context).scale(1);
    return ClipRRect(
      borderRadius: BorderRadius.circular(20),
      child: SizedBox(
        height: 160 + ((textScale - 1).clamp(0.0, 0.6) * 88),
        child: Stack(
          fit: StackFit.expand,
          children: <Widget>[
            Image.asset('assets/salon-home-hero.png', fit: BoxFit.cover),
            const DecoratedBox(
              decoration: BoxDecoration(
                gradient: LinearGradient(
                  colors: <Color>[Color(0xE8140B07), Color(0x22000000)],
                ),
              ),
            ),
            Padding(
              padding: const EdgeInsets.all(18),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                mainAxisAlignment: MainAxisAlignment.center,
                children: <Widget>[
                  SizedBox(
                    width: 210,
                    child: Text(
                      'ready_for_next_visit'.tr,
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      style: Theme.of(
                        context,
                      ).textTheme.headlineSmall?.copyWith(
                        color: Colors.white,
                        fontWeight: FontWeight.w700,
                        height: 1.08,
                      ),
                    ),
                  ),
                  const SizedBox(height: 8),
                  FilledButton(
                    onPressed: onBook,
                    style: FilledButton.styleFrom(
                      backgroundColor: CustomerColors.coffee,
                      minimumSize: const Size(48, 42),
                      padding: const EdgeInsets.symmetric(horizontal: 16),
                    ),
                    child: Text('book_appointment'.tr),
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _BookingTrustRow extends StatelessWidget {
  const _BookingTrustRow();

  @override
  Widget build(BuildContext context) => LayoutBuilder(
    builder: (context, constraints) {
      const gap = 10.0;
      final itemWidth =
          constraints.maxWidth < 370
              ? constraints.maxWidth
              : (constraints.maxWidth - gap) / 2;
      return Wrap(
        spacing: gap,
        runSpacing: 8,
        children: <Widget>[
          SizedBox(
            width: itemWidth,
            child: _TrustItem(
              icon: Icons.verified_user_outlined,
              color: CustomerColors.success,
              label: 'verified_professionals'.tr,
            ),
          ),
          SizedBox(
            width: itemWidth,
            child: _TrustItem(
              icon: Icons.event_available_outlined,
              color: CustomerColors.coffee,
              label: 'easy_rescheduling'.tr,
            ),
          ),
        ],
      );
    },
  );
}

class _TrustItem extends StatelessWidget {
  const _TrustItem({
    required this.icon,
    required this.color,
    required this.label,
  });

  final IconData icon;
  final Color color;
  final String label;

  @override
  Widget build(BuildContext context) => Row(
    children: <Widget>[
      Icon(icon, size: 17, color: color),
      const SizedBox(width: 6),
      Expanded(
        child: Text(label, style: Theme.of(context).textTheme.labelMedium),
      ),
    ],
  );
}

class _CategoryShortcuts extends StatelessWidget {
  const _CategoryShortcuts({
    required this.categories,
    required this.selectedCategoryId,
    required this.onSelected,
  });

  final List<CustomerCatalogCategory> categories;
  final String? selectedCategoryId;
  final ValueChanged<String> onSelected;

  static const _icons = <IconData>[
    Icons.content_cut_rounded,
    Icons.back_hand_outlined,
    Icons.face_retouching_natural_outlined,
    Icons.spa_outlined,
  ];

  @override
  Widget build(BuildContext context) {
    final visible = categories.take(4).toList(growable: false);
    final textScale = MediaQuery.textScalerOf(context).scale(1);
    return SizedBox(
      height: 72 + ((textScale - 1).clamp(0.0, 0.6) * 34),
      child: ListView.separated(
        scrollDirection: Axis.horizontal,
        itemCount: visible.length,
        separatorBuilder: (_, _) => const SizedBox(width: 8),
        itemBuilder: (context, index) {
          final category = visible[index];
          final isArabic = Get.locale?.languageCode == 'ar';
          final name = isArabic ? category.nameArabic : category.nameEnglish;
          final selected = selectedCategoryId == category.id;
          return InkWell(
            onTap: () => onSelected(category.id),
            borderRadius: BorderRadius.circular(14),
            child: AnimatedContainer(
              duration: const Duration(milliseconds: 160),
              width: 116,
              padding: const EdgeInsets.symmetric(horizontal: 12),
              decoration: BoxDecoration(
                color: selected ? CustomerColors.espresso : Colors.white,
                border: Border.all(color: CustomerColors.border),
                borderRadius: BorderRadius.circular(14),
              ),
              child: Row(
                children: <Widget>[
                  Icon(
                    _icons[index],
                    color: selected ? Colors.white : CustomerColors.coffee,
                    size: 22,
                  ),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Text(
                      name,
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      style: Theme.of(context).textTheme.labelMedium?.copyWith(
                        color: selected ? Colors.white : CustomerColors.text,
                      ),
                    ),
                  ),
                ],
              ),
            ),
          );
        },
      ),
    );
  }
}

class _UpcomingBookingCard extends StatelessWidget {
  const _UpcomingBookingCard({required this.controller});

  final CustomerBookingController controller;

  @override
  Widget build(BuildContext context) => Obx(() {
    if (controller.isLoading.value && controller.bookings.isEmpty) {
      return const SizedBox(
        height: 118,
        child: CustomerLoadingState(label: 'Loading your next visit…'),
      );
    }
    final booking = controller.bookings.firstOrNull;
    if (booking == null) return const SizedBox.shrink();
    final service = booking.serviceNames.firstOrNull ?? 'appointment'.tr;
    final employee =
        booking.employeeNames.firstOrNull ?? 'any_available_stylist'.tr;
    final date = MaterialLocalizations.of(
      context,
    ).formatMediumDate(booking.date);
    return Card(
      child: InkWell(
        borderRadius: BorderRadius.circular(16),
        onTap:
            () => Get.to<void>(
              () => CustomerBookingDetailsPage(
                booking: CustomerBookingPreview(
                  id: booking.number,
                  serviceName: service,
                  stylistName: employee,
                  date: booking.date,
                  time: booking.startTime,
                  priceLabel: booking.totalPrice.toStringAsFixed(3),
                  isUpcoming: booking.isUpcoming,
                  appointmentId: booking.id,
                  versionNumber: booking.versionNumber,
                ),
              ),
            ),
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: <Widget>[
              _HomeSectionTitle(title: 'upcoming_appointment'.tr),
              const SizedBox(height: 14),
              Row(
                children: <Widget>[
                  Container(
                    width: 58,
                    height: 58,
                    decoration: BoxDecoration(
                      color: const Color(0xFFE3F3F4),
                      borderRadius: BorderRadius.circular(14),
                    ),
                    child: const Icon(
                      Icons.calendar_month_rounded,
                      color: CustomerColors.coffee,
                    ),
                  ),
                  const SizedBox(width: 14),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: <Widget>[
                        Text(
                          '$date · ${booking.startTime}',
                          style: Theme.of(context).textTheme.labelLarge
                              ?.copyWith(color: CustomerColors.coffee),
                        ),
                        const SizedBox(height: 4),
                        Text(
                          service,
                          style: Theme.of(context).textTheme.titleMedium,
                        ),
                        Text(
                          '$employee · ${booking.branchName}',
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: Theme.of(context).textTheme.bodySmall
                              ?.copyWith(color: CustomerColors.textMuted),
                        ),
                      ],
                    ),
                  ),
                  const Icon(Icons.chevron_right_rounded),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  });
}

class _ReviewPromptCard extends StatelessWidget {
  const _ReviewPromptCard({required this.booking, required this.catalog});

  final CustomerBookingSummary booking;
  final CustomerCatalog catalog;

  @override
  Widget build(BuildContext context) => Card(
    color: CustomerColors.cream,
    child: InkWell(
      borderRadius: BorderRadius.circular(16),
      onTap:
          () => Get.to<void>(
            () => CustomerBookingReviewPage(
              booking: CustomerBookingPreview(
                id: booking.number,
                serviceName: booking.serviceNames.join(', '),
                stylistName:
                    booking.employeeNames.firstOrNull ??
                    'any_available_stylist'.tr,
                date: booking.date,
                time: booking.startTime,
                priceLabel:
                    '${catalog.currencySymbol} '
                    '${booking.totalPrice.toStringAsFixed(catalog.currencyDecimalDigits)}',
                isUpcoming: false,
                appointmentId: booking.id,
                versionNumber: booking.versionNumber,
              ),
            ),
          ),
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Row(
          children: <Widget>[
            const CircleAvatar(
              backgroundColor: Color(0xFFFFE6AF),
              foregroundColor: Color(0xFF9B6500),
              child: Icon(Icons.star_outline_rounded),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: <Widget>[
                  Text(
                    'review_title'.tr,
                    style: Theme.of(context).textTheme.titleSmall?.copyWith(
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                  const SizedBox(height: 2),
                  Text(
                    '${booking.serviceNames.join(', ')} · ${'share_feedback'.tr}',
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                    style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: CustomerColors.textMuted,
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(width: 8),
            const Icon(Icons.chevron_right_rounded),
          ],
        ),
      ),
    ),
  );
}

class _HomeBenefitsRow extends StatelessWidget {
  const _HomeBenefitsRow({
    required this.loyaltyController,
    required this.onBenefits,
  });

  final CustomerLoyaltyController loyaltyController;
  final VoidCallback onBenefits;

  @override
  Widget build(BuildContext context) => Row(
    children: <Widget>[
      Expanded(
        child: InkWell(
          onTap: () => Get.to<void>(() => const CustomerLoyaltyPage()),
          borderRadius: BorderRadius.circular(16),
          child: Container(
            height: 104,
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: CustomerColors.coffee,
              borderRadius: BorderRadius.circular(16),
            ),
            child: Obx(
              () => Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                mainAxisAlignment: MainAxisAlignment.center,
                children: <Widget>[
                  Text(
                    '${loyaltyController.summary.value.currentPoints}',
                    style: Theme.of(
                      context,
                    ).textTheme.headlineSmall?.copyWith(color: Colors.white),
                  ),
                  Text(
                    'loyalty_points'.tr,
                    style: const TextStyle(color: Colors.white70),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
      const SizedBox(width: 12),
      Expanded(
        child: InkWell(
          onTap: onBenefits,
          borderRadius: BorderRadius.circular(16),
          child: Container(
            height: 104,
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: const Color(0xFFE3F3F4),
              borderRadius: BorderRadius.circular(16),
            ),
            child: Row(
              children: <Widget>[
                const Icon(
                  Icons.card_giftcard_rounded,
                  color: CustomerColors.coffee,
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: Text(
                    'my_benefits'.tr,
                    style: Theme.of(context).textTheme.titleMedium,
                  ),
                ),
                const Icon(Icons.chevron_right_rounded),
              ],
            ),
          ),
        ),
      ),
    ],
  );
}

class _HomeOffers extends StatelessWidget {
  const _HomeOffers({required this.controller});

  final CustomerOfferController controller;

  @override
  Widget build(BuildContext context) => Obx(() {
    final offer = controller.offers.firstOrNull;
    if (offer == null) return const SizedBox.shrink();
    final value = offer.discountValue.toStringAsFixed(
      offer.discountValue % 1 == 0 ? 0 : 1,
    );
    final label =
        offer.discountType == 'PERCENTAGE' ? '$value% OFF' : '$value OFF';
    return Column(
      children: <Widget>[
        _HomeSectionTitle(
          title: 'offers_for_you'.tr,
          action: 'view_all'.tr,
          onAction: () => Get.to<void>(() => const CustomerOffersPage()),
        ),
        const SizedBox(height: 12),
        Card(
          child: InkWell(
            onTap: () => Get.to<void>(() => const CustomerOffersPage()),
            borderRadius: BorderRadius.circular(16),
            child: Row(
              children: <Widget>[
                Container(
                  width: 108,
                  height: 92,
                  alignment: Alignment.center,
                  decoration: const BoxDecoration(
                    color: CustomerColors.coffee,
                    borderRadius: BorderRadiusDirectional.horizontal(
                      start: Radius.circular(16),
                    ),
                  ),
                  child: Text(
                    label,
                    textAlign: TextAlign.center,
                    style: Theme.of(
                      context,
                    ).textTheme.titleLarge?.copyWith(color: Colors.white),
                  ),
                ),
                const SizedBox(width: 14),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: <Widget>[
                      Text(
                        offer.nameEnglish,
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: Theme.of(context).textTheme.titleMedium,
                      ),
                      const SizedBox(height: 4),
                      Text(
                        offer.code,
                        style: Theme.of(context).textTheme.bodySmall?.copyWith(
                          color: CustomerColors.textMuted,
                        ),
                      ),
                    ],
                  ),
                ),
                const Padding(
                  padding: EdgeInsets.all(12),
                  child: Icon(Icons.chevron_right_rounded),
                ),
              ],
            ),
          ),
        ),
      ],
    );
  });
}

class _HomeSectionTitle extends StatelessWidget {
  const _HomeSectionTitle({
    required this.title,
    this.subtitle,
    this.action,
    this.onAction,
  });

  final String title;
  final String? subtitle;
  final String? action;
  final VoidCallback? onAction;

  @override
  Widget build(BuildContext context) => Row(
    crossAxisAlignment: CrossAxisAlignment.end,
    children: <Widget>[
      Expanded(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: <Widget>[
            Text(title, style: Theme.of(context).textTheme.titleLarge),
            if (subtitle != null) ...<Widget>[
              const SizedBox(height: 2),
              Text(
                subtitle!,
                style: Theme.of(context).textTheme.bodySmall?.copyWith(
                  color: CustomerColors.textMuted,
                ),
              ),
            ],
          ],
        ),
      ),
      if (action != null) TextButton(onPressed: onAction, child: Text(action!)),
    ],
  );
}

class CustomerHomeServiceCard extends StatelessWidget {
  const CustomerHomeServiceCard({
    required this.service,
    required this.catalog,
    this.recommended = false,
    this.width = 172,
    this.nextSlot,
    this.recommendationLabel,
    super.key,
  });

  final CustomerCatalogService service;
  final CustomerCatalog catalog;
  final bool recommended;
  final double width;
  final CustomerBookingSlot? nextSlot;
  final String? recommendationLabel;

  @override
  Widget build(BuildContext context) {
    final isArabic = Get.locale?.languageCode == 'ar';
    final name =
        isArabic && service.nameArabic.isNotEmpty
            ? service.nameArabic
            : service.nameEnglish;
    final compactText = MediaQuery.textScalerOf(context).scale(1) > 1.15;
    return SizedBox(
      width: width,
      child: Card(
        clipBehavior: Clip.antiAlias,
        child: InkWell(
          onTap:
              () => Get.to<void>(
                () => CustomerServiceDetailsPage(
                  service: service,
                  catalog: catalog,
                ),
              ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: <Widget>[
              SizedBox(
                height: 92,
                width: double.infinity,
                child: Stack(
                  fit: StackFit.expand,
                  children: <Widget>[
                    _ServiceArtwork(service: service),
                    if (recommended)
                      PositionedDirectional(
                        start: 8,
                        top: 8,
                        child: _ServiceBadge(
                          label: recommendationLabel ?? 'in_your_bookings'.tr,
                        ),
                      ),
                    PositionedDirectional(
                      end: 8,
                      bottom: 8,
                      child: _ServiceBadge(
                        label:
                            nextSlot != null
                                ? _nextSlotLabel(context, nextSlot!)
                                : service.isBookable
                                ? 'online_booking'.tr
                                : 'unavailable'.tr,
                        backgroundColor:
                            service.isBookable
                                ? CustomerColors.success
                                : CustomerColors.textMuted,
                      ),
                    ),
                  ],
                ),
              ),
              Padding(
                padding: const EdgeInsets.all(10),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: <Widget>[
                    Text(
                      name,
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      style: Theme.of(context).textTheme.titleSmall?.copyWith(
                        fontWeight: FontWeight.w700,
                        height: 1.12,
                      ),
                    ),
                    const SizedBox(height: 4),
                    Row(
                      children: <Widget>[
                        if (service.averageRating != null &&
                            service.reviewCount > 0) ...<Widget>[
                          const Icon(
                            Icons.star_rounded,
                            size: 15,
                            color: Color(0xFFD69222),
                          ),
                          const SizedBox(width: 2),
                          Semantics(
                            label:
                                '${service.averageRating!.toStringAsFixed(1)}, '
                                '${service.reviewCount} reviews',
                            child: Text(
                              compactText
                                  ? service.averageRating!.toStringAsFixed(1)
                                  : '${service.averageRating!.toStringAsFixed(1)} '
                                      '(${service.reviewCount})',
                              style: Theme.of(context).textTheme.labelSmall,
                            ),
                          ),
                          const SizedBox(width: 7),
                        ],
                        Expanded(
                          child: Text(
                            '${service.durationMinutes} ${'minutes'.tr}',
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(context).textTheme.bodySmall
                                ?.copyWith(color: CustomerColors.textMuted),
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 7),
                    Row(
                      children: <Widget>[
                        Expanded(
                          child: FittedBox(
                            fit: BoxFit.scaleDown,
                            alignment: AlignmentDirectional.centerStart,
                            child: Text(
                              '${catalog.currencySymbol} ${service.price.toStringAsFixed(catalog.currencyDecimalDigits)}',
                              maxLines: 1,
                              style: Theme.of(context).textTheme.labelLarge,
                            ),
                          ),
                        ),
                        if (service.isBookable) ...<Widget>[
                          const SizedBox(width: 6),
                          FilledButton.tonal(
                            onPressed:
                                () => Get.to<void>(
                                  () => CustomerStaffSelectionPage(
                                    service: service,
                                    catalog: catalog,
                                  ),
                                ),
                            style: FilledButton.styleFrom(
                              minimumSize: const Size(48, 32),
                              padding: const EdgeInsets.symmetric(
                                horizontal: 12,
                              ),
                              tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                            ),
                            child: Text('book'.tr),
                          ),
                        ],
                      ],
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  String _nextSlotLabel(BuildContext context, CustomerBookingSlot slot) {
    final today = DateUtils.dateOnly(DateTime.now());
    final date = DateUtils.dateOnly(slot.date);
    final dayLabel =
        date == today
            ? 'today'.tr
            : date == today.add(const Duration(days: 1))
            ? 'tomorrow'.tr
            : '${date.day}/${date.month}';
    final parts = slot.startTime.split(':');
    final time =
        parts.length >= 2
            ? MaterialLocalizations.of(context).formatTimeOfDay(
              TimeOfDay(
                hour: int.tryParse(parts[0]) ?? 0,
                minute: int.tryParse(parts[1]) ?? 0,
              ),
            )
            : slot.startTime;
    return '$dayLabel, $time';
  }
}

class _ServiceBadge extends StatelessWidget {
  const _ServiceBadge({
    required this.label,
    this.backgroundColor = CustomerColors.espresso,
  });

  final String label;
  final Color backgroundColor;

  @override
  Widget build(BuildContext context) => DecoratedBox(
    decoration: BoxDecoration(
      color: backgroundColor.withValues(alpha: 0.92),
      borderRadius: BorderRadius.circular(20),
    ),
    child: Padding(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
      child: Text(
        label,
        style: Theme.of(context).textTheme.labelSmall?.copyWith(
          color: Colors.white,
          fontWeight: FontWeight.w700,
        ),
      ),
    ),
  );
}

class _ServiceArtwork extends StatelessWidget {
  const _ServiceArtwork({required this.service});

  final CustomerCatalogService service;

  @override
  Widget build(BuildContext context) {
    if (service.imageUrl != null && service.imageUrl!.isNotEmpty) {
      return Image.network(
        service.imageUrl!,
        fit: BoxFit.cover,
        errorBuilder: (_, _, _) => _fallback(context),
      );
    }
    return _fallback(context);
  }

  Widget _fallback(BuildContext context) {
    final name = service.nameEnglish.toLowerCase();
    final asset = switch (name) {
      _ when name.contains('spa') && name.contains('hair') =>
        'assets/service-hair-spa.jpg',
      _ when name.contains('facial') || name.contains('face') =>
        'assets/service-facial.jpg',
      _
          when name.contains('nail') ||
              name.contains('manicure') ||
              name.contains('pedicure') =>
        'assets/service-manicure.jpg',
      _ when name.contains('beard') || name.contains('groom') =>
        'assets/service-grooming.jpg',
      _ => 'assets/service-haircut.jpg',
    };
    return Image.asset(asset, fit: BoxFit.cover);
  }
}

class _CatalogError extends StatelessWidget {
  const _CatalogError({required this.onRetry});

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
          const Text(
            "We couldn't load the salon right now. Check your connection and try again.",
            textAlign: TextAlign.center,
          ),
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
