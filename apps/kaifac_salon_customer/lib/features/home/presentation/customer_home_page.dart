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
import '../../booking/presentation/customer_booking_flow_pages.dart';
import '../../booking/presentation/customer_booking_management_pages.dart';
import '../../benefits/presentation/customer_benefits_page.dart';
import '../../engagement/presentation/customer_engagement_pages.dart';
import '../../loyalty/presentation/customer_loyalty_controller.dart';
import '../../offers/presentation/customer_offer_controller.dart';

class CustomerHomePage extends StatefulWidget {
  const CustomerHomePage({super.key});

  @override
  State<CustomerHomePage> createState() => _CustomerHomePageState();
}

class _CustomerHomePageState extends State<CustomerHomePage> {
  final _searchController = TextEditingController();
  String _query = '';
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
          final bookingController = Get.find<CustomerBookingController>();
          final loyaltyController = Get.find<CustomerLoyaltyController>();
          final offerController = Get.find<CustomerOfferController>();
          final isAuthenticated = session.hasAuthenticatedSession.value;
          if (isAuthenticated && _loadedBranchId != catalog.selectedBranchId) {
            _loadedBranchId = catalog.selectedBranchId;
            WidgetsBinding.instance.addPostFrameCallback((_) {
              profileController.load();
              bookingController.loadBookings(upcoming: true);
              loyaltyController.load();
              offerController.load(catalog.selectedBranchId);
            });
          }
          final services = catalog.categories
              .expand((category) => category.services)
              .where((service) {
                final query = _query.trim().toLowerCase();
                return query.isEmpty ||
                    service.nameEnglish.toLowerCase().contains(query) ||
                    service.nameArabic.toLowerCase().contains(query);
              })
              .toList(growable: false);
          return RefreshIndicator(
            onRefresh: () async {
              await catalogController.load(branchId: catalog.selectedBranchId);
              if (isAuthenticated) {
                await Future.wait(<Future<void>>[
                  profileController.load(),
                  bookingController.loadBookings(upcoming: true),
                  loyaltyController.load(),
                  offerController.load(catalog.selectedBranchId),
                ]);
              }
            },
            child: ListView(
              padding: const EdgeInsets.fromLTRB(20, 14, 20, 28),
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
                const SizedBox(height: 18),
                _BranchPicker(
                  catalog: catalog,
                  enabled: !catalogController.isLoading.value,
                  onChanged: (value) => catalogController.load(branchId: value),
                ),
                const SizedBox(height: 14),
                TextField(
                  controller: _searchController,
                  onChanged: (value) => setState(() => _query = value),
                  decoration: InputDecoration(
                    hintText: 'search_services'.tr,
                    prefixIcon: const Icon(Icons.search_rounded),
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
                  ),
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
                const SizedBox(height: 18),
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
                const SizedBox(height: 20),
                _CategoryShortcuts(categories: catalog.categories),
                const SizedBox(height: 22),
                if (isAuthenticated) ...<Widget>[
                  _UpcomingBookingCard(controller: bookingController),
                  const SizedBox(height: 16),
                  _HomeBenefitsRow(
                    loyaltyController: loyaltyController,
                    onBenefits:
                        () => Get.to<void>(() => const CustomerBenefitsPage()),
                  ),
                  const SizedBox(height: 22),
                  _HomeOffers(controller: offerController),
                  const SizedBox(height: 22),
                ],
                _HomeSectionTitle(title: 'popular_services'.tr),
                const SizedBox(height: 12),
                if (services.isEmpty)
                  Padding(
                    padding: const EdgeInsets.symmetric(vertical: 48),
                    child: Center(child: Text('no_services'.tr)),
                  )
                else
                  SizedBox(
                    height: 228,
                    child: ListView.separated(
                      scrollDirection: Axis.horizontal,
                      itemCount: services.take(6).length,
                      separatorBuilder: (_, _) => const SizedBox(width: 12),
                      itemBuilder:
                          (context, index) => _PopularServiceCard(
                            service: services[index],
                            catalog: catalog,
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
            width: 56,
            height: 56,
            decoration: const BoxDecoration(
              color: Color(0xFF063E49),
              shape: BoxShape.circle,
            ),
            alignment: Alignment.center,
            child: Text(
              salonName.isEmpty
                  ? 'K'
                  : salonName.characters.first.toUpperCase(),
              style: const TextStyle(
                color: Colors.white,
                fontSize: 24,
                fontWeight: FontWeight.w700,
              ),
            ),
          ),
        ),
        const SizedBox(width: 14),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: <Widget>[
              Text(
                authenticated
                    ? '${'good_morning'.tr}, ${firstName ?? 'customer'.tr}'
                    : 'welcome_to_salon'.tr,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: Theme.of(context).textTheme.titleLarge,
              ),
              if (!authenticated)
                InkWell(
                  onTap: onSignIn,
                  child: Padding(
                    padding: const EdgeInsets.only(top: 3),
                    child: Text(
                      'sign_in_to_view_account'.tr,
                      style: Theme.of(context).textTheme.bodySmall?.copyWith(
                        color: const Color(0xFF006273),
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                  ),
                ),
            ],
          ),
        ),
        IconButton.filledTonal(
          onPressed: authenticated ? onNotifications : onSignIn,
          tooltip: authenticated ? 'notifications'.tr : 'sign_in'.tr,
          icon: Icon(
            authenticated
                ? Icons.notifications_none_rounded
                : Icons.person_outline_rounded,
          ),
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
  Widget build(BuildContext context) => DropdownButtonFormField<String>(
    initialValue: catalog.selectedBranchId,
    decoration: InputDecoration(
      prefixIcon: const Icon(Icons.location_on_outlined),
      contentPadding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
    ),
    items: catalog.branches
        .map(
          (branch) => DropdownMenuItem<String>(
            value: branch.id,
            child: Text(branch.name, overflow: TextOverflow.ellipsis),
          ),
        )
        .toList(growable: false),
    onChanged:
        enabled ? (value) => value == null ? null : onChanged(value) : null,
  );
}

class _BookingHero extends StatelessWidget {
  const _BookingHero({required this.onBook});

  final VoidCallback? onBook;

  @override
  Widget build(BuildContext context) => ClipRRect(
    borderRadius: BorderRadius.circular(20),
    child: SizedBox(
      height: 190,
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
            padding: const EdgeInsets.all(22),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisAlignment: MainAxisAlignment.center,
              children: <Widget>[
                SizedBox(
                  width: 230,
                  child: Text(
                    'ready_for_next_visit'.tr,
                    style: Theme.of(context).textTheme.headlineMedium?.copyWith(
                      color: Colors.white,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                ),
                const SizedBox(height: 18),
                FilledButton(
                  onPressed: onBook,
                  style: FilledButton.styleFrom(
                    backgroundColor: const Color(0xFF006273),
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

class _CategoryShortcuts extends StatelessWidget {
  const _CategoryShortcuts({required this.categories});

  final List<CustomerCatalogCategory> categories;

  static const _icons = <IconData>[
    Icons.content_cut_rounded,
    Icons.back_hand_outlined,
    Icons.face_retouching_natural_outlined,
    Icons.spa_outlined,
  ];

  @override
  Widget build(BuildContext context) {
    final visible = categories.take(4).toList(growable: false);
    return Row(
      children: List<Widget>.generate(visible.length, (index) {
        final category = visible[index];
        final isArabic = Get.locale?.languageCode == 'ar';
        final name = isArabic ? category.nameArabic : category.nameEnglish;
        return Expanded(
          child: Padding(
            padding: EdgeInsetsDirectional.only(
              end: index == visible.length - 1 ? 0 : 10,
            ),
            child: Container(
              height: 92,
              decoration: BoxDecoration(
                color: Colors.white,
                border: Border.all(color: const Color(0xFFE3DED8)),
                borderRadius: BorderRadius.circular(16),
                boxShadow: const <BoxShadow>[
                  BoxShadow(
                    color: Color(0x10000000),
                    blurRadius: 14,
                    offset: Offset(0, 5),
                  ),
                ],
              ),
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: <Widget>[
                  Icon(_icons[index], color: const Color(0xFF006273), size: 28),
                  const SizedBox(height: 8),
                  Text(name, maxLines: 1, overflow: TextOverflow.ellipsis),
                ],
              ),
            ),
          ),
        );
      }),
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
        child: Center(child: CircularProgressIndicator()),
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
                      color: Color(0xFF006273),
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
                              ?.copyWith(color: const Color(0xFF006273)),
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
              color: const Color(0xFF006273),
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
                  color: Color(0xFF006273),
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
                    color: Color(0xFF006273),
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
  const _HomeSectionTitle({required this.title, this.action, this.onAction});

  final String title;
  final String? action;
  final VoidCallback? onAction;

  @override
  Widget build(BuildContext context) => Row(
    children: <Widget>[
      Expanded(
        child: Text(title, style: Theme.of(context).textTheme.titleLarge),
      ),
      if (action != null) TextButton(onPressed: onAction, child: Text(action!)),
    ],
  );
}

class _PopularServiceCard extends StatelessWidget {
  const _PopularServiceCard({required this.service, required this.catalog});

  final CustomerCatalogService service;
  final CustomerCatalog catalog;

  @override
  Widget build(BuildContext context) {
    final isArabic = Get.locale?.languageCode == 'ar';
    final name =
        isArabic && service.nameArabic.isNotEmpty
            ? service.nameArabic
            : service.nameEnglish;
    return SizedBox(
      width: 176,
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
                height: 94,
                width: double.infinity,
                child:
                    service.imageUrl == null || service.imageUrl!.isEmpty
                        ? Image.asset(
                          'assets/salon-home-hero.png',
                          fit: BoxFit.cover,
                        )
                        : Image.network(
                          service.imageUrl!,
                          fit: BoxFit.cover,
                          errorBuilder:
                              (_, _, _) => Image.asset(
                                'assets/salon-home-hero.png',
                                fit: BoxFit.cover,
                              ),
                        ),
              ),
              Padding(
                padding: const EdgeInsets.all(12),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: <Widget>[
                    Text(
                      name,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: Theme.of(context).textTheme.titleMedium,
                    ),
                    const SizedBox(height: 4),
                    Text(
                      '${service.durationMinutes} ${'minutes'.tr}',
                      style: Theme.of(context).textTheme.bodySmall?.copyWith(
                        color: CustomerColors.textMuted,
                      ),
                    ),
                    const SizedBox(height: 8),
                    Row(
                      children: <Widget>[
                        Expanded(
                          child: Text(
                            '${catalog.currencySymbol} ${service.price.toStringAsFixed(catalog.currencyDecimalDigits)}',
                            style: Theme.of(context).textTheme.labelLarge,
                          ),
                        ),
                        FilledButton.tonal(
                          onPressed:
                              () => Get.to<void>(
                                () => CustomerStaffSelectionPage(
                                  service: service,
                                  catalog: catalog,
                                ),
                              ),
                          style: FilledButton.styleFrom(
                            minimumSize: const Size(54, 36),
                            padding: const EdgeInsets.symmetric(horizontal: 12),
                          ),
                          child: Text('book'.tr),
                        ),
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
}

// ignore: unused_element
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

// ignore: unused_element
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

// ignore: unused_element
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
