import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/customer_components.dart';
import '../../../app/customer_theme.dart';
import '../../session/presentation/customer_session_controller.dart';
import '../../loyalty/presentation/customer_loyalty_controller.dart';
import '../../notifications/domain/customer_notification_models.dart';
import '../../notifications/presentation/customer_notification_controller.dart';
import '../../account/presentation/customer_account_controller.dart';
import '../../preferences/presentation/customer_preference_controller.dart';
import '../../benefits/presentation/customer_benefits_page.dart';
import '../../catalog/presentation/customer_catalog_controller.dart';
import '../../offers/domain/customer_offer_models.dart';
import '../../offers/presentation/customer_offer_controller.dart';

class CustomerMorePage extends StatelessWidget {
  const CustomerMorePage({super.key});

  @override
  Widget build(BuildContext context) {
    final session = Get.find<CustomerSessionController>();
    return Scaffold(
      appBar: AppBar(title: Text('account_more'.tr)),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
          children: <Widget>[
            Text(
              'account_more_title'.tr,
              style: Theme.of(context).textTheme.headlineSmall,
            ),
            const SizedBox(height: 6),
            Text(
              'account_more_subtitle'.tr,
              style: Theme.of(
                context,
              ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
            ),
            const SizedBox(height: 24),
            _MoreSection(
              title: 'rewards_activity'.tr,
              children: <Widget>[
                _MoreTile(
                  icon: Icons.workspace_premium_outlined,
                  title: 'My benefits',
                  onTap: () => Get.to<void>(() => const CustomerBenefitsPage()),
                ),
                _MoreTile(
                  icon: Icons.account_balance_wallet_outlined,
                  title: 'loyalty_wallet'.tr,
                  onTap: () => Get.to<void>(() => const CustomerLoyaltyPage()),
                ),
                _MoreTile(
                  icon: Icons.local_offer_outlined,
                  title: 'offers_coupons'.tr,
                  onTap: () => Get.to<void>(() => const CustomerOffersPage()),
                ),
                _MoreTile(
                  icon: Icons.notifications_none_rounded,
                  title: 'notifications'.tr,
                  onTap:
                      () =>
                          Get.to<void>(() => const CustomerNotificationsPage()),
                ),
              ],
            ),
            const SizedBox(height: 20),
            _MoreSection(
              title: 'favorites'.tr,
              children: <Widget>[
                _MoreTile(
                  icon: Icons.favorite_border_rounded,
                  title: 'favorite_services'.tr,
                  onTap:
                      () => Get.to<void>(
                        () => const CustomerFavoritesPage(staff: false),
                      ),
                ),
                _MoreTile(
                  icon: Icons.people_outline_rounded,
                  title: 'favorite_staff'.tr,
                  onTap:
                      () => Get.to<void>(
                        () => const CustomerFavoritesPage(staff: true),
                      ),
                ),
              ],
            ),
            const SizedBox(height: 20),
            _MoreSection(
              title: 'security'.tr,
              children: <Widget>[
                _MoreTile(
                  icon: Icons.lock_outline_rounded,
                  title: 'change_password'.tr,
                  onTap:
                      () => Get.to<void>(
                        () => const CustomerChangePasswordPage(),
                      ),
                ),
                _MoreTile(
                  icon: Icons.logout_rounded,
                  title: 'sign_out'.tr,
                  onTap: () => _confirmSignOut(context, session),
                ),
                _MoreTile(
                  icon: Icons.delete_outline_rounded,
                  title: 'delete_account'.tr,
                  destructive: true,
                  onTap: () => _confirmDelete(context, session),
                ),
              ],
            ),
            const SizedBox(height: 20),
            _MoreSection(
              title: 'help_legal'.tr,
              children: <Widget>[
                _MoreTile(
                  icon: Icons.help_outline_rounded,
                  title: 'help_support'.tr,
                  onTap: () => Get.to<void>(() => const CustomerHelpPage()),
                ),
                _MoreTile(
                  icon: Icons.storefront_outlined,
                  title: 'contact_salon'.tr,
                  onTap: () => Get.to<void>(() => const CustomerContactPage()),
                ),
                _MoreTile(
                  icon: Icons.description_outlined,
                  title: 'terms_conditions'.tr,
                  onTap:
                      () => Get.to<void>(
                        () => CustomerLegalPage(
                          title: 'terms_conditions'.tr,
                          body: 'terms_body'.tr,
                        ),
                      ),
                ),
                _MoreTile(
                  icon: Icons.privacy_tip_outlined,
                  title: 'privacy_policy'.tr,
                  onTap:
                      () => Get.to<void>(
                        () => CustomerLegalPage(
                          title: 'privacy_policy'.tr,
                          body: 'privacy_body'.tr,
                        ),
                      ),
                ),
              ],
            ),
            const SizedBox(height: 24),
            Text(
              'Icons by Maan Icons and Freepik from Flaticon.com',
              textAlign: TextAlign.center,
              style: Theme.of(
                context,
              ).textTheme.bodySmall?.copyWith(color: CustomerColors.textMuted),
            ),
          ],
        ),
      ),
    );
  }

  Future<void> _confirmSignOut(
    BuildContext context,
    CustomerSessionController session,
  ) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder:
          (dialogContext) => AlertDialog(
            icon: const Icon(Icons.logout_rounded),
            title: Text('sign_out_confirmation'.tr),
            content: Text('sign_out_confirmation_message'.tr),
            actions: <Widget>[
              TextButton(
                onPressed: () => Navigator.pop(dialogContext, false),
                child: Text('cancel'.tr),
              ),
              FilledButton(
                onPressed: () => Navigator.pop(dialogContext, true),
                child: Text('sign_out'.tr),
              ),
            ],
          ),
    );
    if (confirmed == true) {
      await session.clearSession();
      Get.until((route) => route.isFirst);
    }
  }

  Future<void> _confirmDelete(
    BuildContext context,
    CustomerSessionController session,
  ) async {
    final password = TextEditingController();
    final reason = TextEditingController();
    final confirmed = await showDialog<bool>(
      context: context,
      builder:
          (dialogContext) => AlertDialog(
            icon: const Icon(
              Icons.warning_amber_rounded,
              color: CustomerColors.error,
            ),
            title: Text('delete_account_confirmation'.tr),
            content: Column(
              mainAxisSize: MainAxisSize.min,
              children: <Widget>[
                Text('delete_account_confirmation_message'.tr),
                const SizedBox(height: 16),
                TextField(
                  controller: password,
                  obscureText: true,
                  decoration: InputDecoration(labelText: 'current_password'.tr),
                ),
                const SizedBox(height: 12),
                TextField(
                  controller: reason,
                  maxLength: 500,
                  decoration: const InputDecoration(labelText: 'Reason'),
                ),
              ],
            ),
            actions: <Widget>[
              TextButton(
                onPressed: () => Navigator.pop(dialogContext, false),
                child: Text('keep_account'.tr),
              ),
              FilledButton(
                style: FilledButton.styleFrom(
                  backgroundColor: CustomerColors.error,
                ),
                onPressed: () => Navigator.pop(dialogContext, true),
                child: Text('delete_account'.tr),
              ),
            ],
          ),
    );
    if (confirmed == true) {
      final controller =
          Get.isRegistered<CustomerAccountController>()
              ? Get.find<CustomerAccountController>()
              : null;
      if (controller != null &&
          !await controller.deactivate(password.text, reason.text)) {
        Get.snackbar(
          'request_failed'.tr,
          controller.errorMessage.value ?? 'request_failed'.tr,
        );
      } else {
        await session.clearSession();
        Get.until((route) => route.isFirst);
      }
    }
    password.dispose();
    reason.dispose();
  }
}

class CustomerLoyaltyPage extends StatefulWidget {
  const CustomerLoyaltyPage({this.pointsOverride, super.key});

  final int? pointsOverride;

  @override
  State<CustomerLoyaltyPage> createState() => _CustomerLoyaltyPageState();
}

class _CustomerLoyaltyPageState extends State<CustomerLoyaltyPage> {
  CustomerLoyaltyController? get _controller =>
      Get.isRegistered<CustomerLoyaltyController>()
          ? Get.find<CustomerLoyaltyController>()
          : null;

  @override
  void initState() {
    super.initState();
    if (widget.pointsOverride == null) _controller?.load();
  }

  @override
  Widget build(BuildContext context) {
    if (_controller == null || widget.pointsOverride != null) {
      return _buildPage(context);
    }
    return Obx(() => _buildPage(context));
  }

  Widget _buildPage(BuildContext context) {
    final controller = _controller;
    final points =
        widget.pointsOverride ?? controller?.summary.value.currentPoints ?? 0;
    final transactions = controller?.transactions.toList() ?? const [];
    return Scaffold(
      appBar: AppBar(title: Text('loyalty_wallet'.tr)),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
          children: <Widget>[
            Container(
              padding: const EdgeInsets.all(22),
              decoration: BoxDecoration(
                color: CustomerColors.espresso,
                borderRadius: BorderRadius.circular(20),
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: <Widget>[
                  Text(
                    'available_points'.tr,
                    style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                      color: CustomerColors.cream,
                    ),
                  ),
                  const SizedBox(height: 8),
                  Text(
                    points.toString(),
                    style: Theme.of(context).textTheme.displaySmall?.copyWith(
                      color: CustomerColors.surface,
                    ),
                  ),
                  const SizedBox(height: 6),
                  Text(
                    'points_value'.tr,
                    style: Theme.of(
                      context,
                    ).textTheme.bodySmall?.copyWith(color: CustomerColors.gold),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 24),
            CustomerSectionHeader(title: 'points_activity'.tr),
            const SizedBox(height: 12),
            if (controller?.isLoading.value == true)
              const Center(child: CircularProgressIndicator())
            else if (controller?.errorMessage.value != null)
              Text(controller!.errorMessage.value!)
            else
              ...transactions.map(
                (transaction) => Padding(
                  padding: const EdgeInsets.only(bottom: 10),
                  child: _ActivityTile(
                    title: transaction.reason,
                    date: MaterialLocalizations.of(
                      context,
                    ).formatMediumDate(transaction.occurredAt.toLocal()),
                    points:
                        '${transaction.pointsDelta >= 0 ? '+' : ''}${transaction.pointsDelta}',
                    earned: transaction.pointsDelta >= 0,
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

class CustomerOffersPage extends StatefulWidget {
  const CustomerOffersPage({this.offersOverride, super.key});

  final List<CustomerOffer>? offersOverride;

  @override
  State<CustomerOffersPage> createState() => _CustomerOffersPageState();
}

class _CustomerOffersPageState extends State<CustomerOffersPage> {
  CustomerOfferController? get _controller =>
      Get.isRegistered<CustomerOfferController>()
          ? Get.find<CustomerOfferController>()
          : null;

  @override
  void initState() {
    super.initState();
    if (widget.offersOverride == null &&
        Get.isRegistered<CustomerCatalogController>()) {
      final branchId =
          Get.find<CustomerCatalogController>().catalog.value?.selectedBranchId;
      if (branchId != null && branchId.isNotEmpty) {
        _controller?.load(branchId);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_controller == null || widget.offersOverride != null) {
      return _buildPage(context);
    }
    return Obx(() => _buildPage(context));
  }

  Widget _buildPage(BuildContext context) {
    final controller = _controller;
    final offers =
        widget.offersOverride ??
        controller?.offers.toList() ??
        const <CustomerOffer>[];
    return Scaffold(
      appBar: AppBar(toolbarHeight: 24),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
          children: <Widget>[
            CustomerSectionHeader(
              title: 'offers_coupons'.tr,
              subtitle: 'Save on your next salon visit.',
            ),
            const SizedBox(height: 34),
            if (controller?.isLoading.value == true)
              const Center(child: CircularProgressIndicator())
            else if (controller?.errorMessage.value != null)
              Text(controller!.errorMessage.value!)
            else if (offers.isEmpty)
              const Center(child: Text('No offers available.'))
            else
              ...offers.map(
                (offer) => Padding(
                  padding: const EdgeInsets.only(bottom: 16),
                  child: _OfferCard(
                    badge:
                        offer.discountType == 'PERCENTAGE'
                            ? '${offer.discountValue.toStringAsFixed(0)}%'
                            : offer.discountValue.toStringAsFixed(3),
                    title: offer.code,
                    description: offer.descriptionEnglish ?? offer.nameEnglish,
                    code: 'Use',
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

class CustomerNotificationsPage extends StatefulWidget {
  const CustomerNotificationsPage({this.notificationsOverride, super.key});

  final List<CustomerNotification>? notificationsOverride;

  @override
  State<CustomerNotificationsPage> createState() =>
      _CustomerNotificationsPageState();
}

class _CustomerNotificationsPageState extends State<CustomerNotificationsPage> {
  CustomerNotificationController? get _controller =>
      Get.isRegistered<CustomerNotificationController>()
          ? Get.find<CustomerNotificationController>()
          : null;

  @override
  void initState() {
    super.initState();
    if (widget.notificationsOverride == null) _controller?.load();
  }

  @override
  Widget build(BuildContext context) {
    if (_controller == null || widget.notificationsOverride != null) {
      return _buildPage(context);
    }
    return Obx(() => _buildPage(context));
  }

  Widget _buildPage(BuildContext context) {
    final controller = _controller;
    final notifications =
        widget.notificationsOverride ??
        controller?.notifications.toList() ??
        const <CustomerNotification>[];
    return Scaffold(
      appBar: AppBar(toolbarHeight: 24),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
          children: <Widget>[
            CustomerSectionHeader(
              title: 'notifications'.tr,
              subtitle: 'Updates about bookings and offers.',
            ),
            const SizedBox(height: 34),
            if (controller?.isLoading.value == true)
              const Center(child: CircularProgressIndicator())
            else if (controller?.errorMessage.value != null)
              Text(controller!.errorMessage.value!)
            else if (notifications.isEmpty)
              Center(child: Text('No notifications yet'))
            else
              ...notifications.map(
                (notification) => Padding(
                  padding: const EdgeInsets.only(bottom: 10),
                  child: _NotificationTile(
                    icon: _notificationIcon(notification.type),
                    title: notification.title,
                    message: notification.message,
                    time: MaterialLocalizations.of(
                      context,
                    ).formatMediumDate(notification.occurredAt.toLocal()),
                    unread: !notification.isRead,
                    onTap:
                        controller == null
                            ? null
                            : () => controller.markRead(notification),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }

  IconData _notificationIcon(String type) => switch (type.toUpperCase()) {
    'OFFER' => Icons.local_offer_outlined,
    'REMINDER' => Icons.alarm_outlined,
    _ => Icons.event_available_outlined,
  };
}

class CustomerFavoritesPage extends StatefulWidget {
  const CustomerFavoritesPage({
    required this.staff,
    this.itemsOverride,
    super.key,
  });

  final bool staff;
  final List<String>? itemsOverride;

  @override
  State<CustomerFavoritesPage> createState() => _CustomerFavoritesPageState();
}

class _CustomerFavoritesPageState extends State<CustomerFavoritesPage> {
  late final List<String> _overrideItems = List<String>.of(
    widget.itemsOverride ?? const <String>[],
  );
  CustomerPreferenceController? get _controller =>
      Get.isRegistered<CustomerPreferenceController>()
          ? Get.find<CustomerPreferenceController>()
          : null;

  @override
  void initState() {
    super.initState();
    if (widget.itemsOverride == null) {
      _controller?.load(widget.staff ? 'EMPLOYEE' : 'SERVICE');
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_controller == null || widget.itemsOverride != null) {
      return _buildPage(context);
    }
    return Obx(() => _buildPage(context));
  }

  Widget _buildPage(BuildContext context) {
    final controller = _controller;
    final apiItems = controller?.favourites.toList() ?? const [];
    final names =
        widget.itemsOverride != null
            ? _overrideItems
            : apiItems
                .map(
                  (item) =>
                      Get.locale?.languageCode == 'ar' &&
                              item.nameArabic.isNotEmpty
                          ? item.nameArabic
                          : item.nameEnglish,
                )
                .toList(growable: false);
    return Scaffold(
      appBar: AppBar(
        title: Text(
          widget.staff ? 'favorite_staff'.tr : 'favorite_services'.tr,
        ),
      ),
      body: SafeArea(
        child:
            controller?.isLoading.value == true
                ? const Center(child: CircularProgressIndicator())
                : controller?.errorMessage.value != null
                ? Center(child: Text(controller!.errorMessage.value!))
                : names.isEmpty
                ? Center(child: Text('no_favorites'.tr))
                : ListView.separated(
                  padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
                  itemCount: names.length,
                  separatorBuilder: (_, _) => const SizedBox(height: 10),
                  itemBuilder: (context, index) {
                    final item = names[index];
                    return Card(
                      child: ListTile(
                        contentPadding: const EdgeInsets.all(14),
                        leading: CustomerInitialsAvatar(label: item),
                        title: Text(item),
                        subtitle: Text(
                          widget.staff
                              ? 'top_rated_stylist'.tr
                              : 'popular_service'.tr,
                        ),
                        trailing: IconButton(
                          tooltip: 'remove_favorite'.tr,
                          onPressed: () async {
                            if (widget.itemsOverride != null) {
                              setState(() => _overrideItems.removeAt(index));
                            } else if (controller != null) {
                              await controller.remove(apiItems[index]);
                            }
                          },
                          icon: const Icon(
                            Icons.favorite_rounded,
                            color: CustomerColors.error,
                          ),
                        ),
                      ),
                    );
                  },
                ),
      ),
    );
  }
}

class CustomerChangePasswordPage extends StatefulWidget {
  const CustomerChangePasswordPage({super.key});

  @override
  State<CustomerChangePasswordPage> createState() =>
      _CustomerChangePasswordPageState();
}

class _CustomerChangePasswordPageState
    extends State<CustomerChangePasswordPage> {
  final _formKey = GlobalKey<FormState>();
  final _current = TextEditingController();
  final _next = TextEditingController();
  final _confirm = TextEditingController();

  @override
  void dispose() {
    _current.dispose();
    _next.dispose();
    _confirm.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: Text('change_password'.tr)),
    body: SafeArea(
      child: Form(
        key: _formKey,
        child: ListView(
          padding: const EdgeInsets.all(20),
          children: <Widget>[
            Text(
              'change_password_title'.tr,
              style: Theme.of(context).textTheme.headlineSmall,
            ),
            const SizedBox(height: 20),
            _PasswordField(controller: _current, label: 'current_password'.tr),
            const SizedBox(height: 12),
            _PasswordField(controller: _next, label: 'new_password'.tr),
            const SizedBox(height: 12),
            TextFormField(
              controller: _confirm,
              obscureText: true,
              decoration: InputDecoration(labelText: 'confirm_password'.tr),
              validator:
                  (value) =>
                      value != _next.text ? 'passwords_do_not_match'.tr : null,
            ),
            const SizedBox(height: 24),
            FilledButton(
              onPressed: () async {
                if (!(_formKey.currentState?.validate() ?? false)) return;
                final controller =
                    Get.isRegistered<CustomerAccountController>()
                        ? Get.find<CustomerAccountController>()
                        : null;
                if (controller != null &&
                    !await controller.changePassword(
                      _current.text,
                      _next.text,
                    )) {
                  if (mounted) {
                    Get.snackbar(
                      'request_failed'.tr,
                      controller.errorMessage.value ?? 'request_failed'.tr,
                    );
                  }
                  return;
                }
                Get.back<void>();
                Get.snackbar(
                  'password_updated'.tr,
                  'password_updated_message'.tr,
                  snackPosition: SnackPosition.BOTTOM,
                );
              },
              child: Text('update_password'.tr),
            ),
          ],
        ),
      ),
    ),
  );
}

class CustomerHelpPage extends StatelessWidget {
  const CustomerHelpPage({super.key});

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(toolbarHeight: 24),
    body: SafeArea(
      child: ListView(
        padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
        children: <Widget>[
          const CustomerSectionHeader(
            title: 'Help & support',
            subtitle: 'Find answers or contact the salon.',
          ),
          const SizedBox(height: 34),
          const _SupportTopicCard(
            icon: Icons.calendar_month_outlined,
            title: 'Booking help',
            subtitle: 'Manage, reschedule or cancel',
          ),
          const SizedBox(height: 14),
          const _SupportTopicCard(
            icon: Icons.credit_card_outlined,
            title: 'Payments',
            subtitle: 'Payment and refund questions',
          ),
          const SizedBox(height: 14),
          const _SupportTopicCard(
            icon: Icons.person_outline_rounded,
            title: 'Account',
            subtitle: 'Login and profile support',
          ),
          const SizedBox(height: 14),
          const _SupportTopicCard(
            icon: Icons.receipt_long_outlined,
            title: 'Policies',
            subtitle: 'Terms, privacy and cancellation',
          ),
        ],
      ),
    ),
  );
}

class _SupportTopicCard extends StatelessWidget {
  const _SupportTopicCard({
    required this.icon,
    required this.title,
    required this.subtitle,
  });
  final IconData icon;
  final String title;
  final String subtitle;

  @override
  Widget build(BuildContext context) => Card(
    child: ListTile(
      minTileHeight: 88,
      contentPadding: const EdgeInsets.symmetric(horizontal: 20, vertical: 8),
      leading: Icon(icon, color: CustomerColors.coffee),
      title: Text(title, style: Theme.of(context).textTheme.titleMedium),
      subtitle: Text(subtitle),
      trailing: const Icon(
        Icons.chevron_right_rounded,
        color: CustomerColors.coffee,
      ),
    ),
  );
}

class CustomerContactPage extends StatelessWidget {
  const CustomerContactPage({super.key});

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: Text('contact_salon'.tr)),
    body: SafeArea(
      child: ListView(
        padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
        children: <Widget>[
          Text(
            'contact_title'.tr,
            style: Theme.of(context).textTheme.headlineSmall,
          ),
          const SizedBox(height: 20),
          const _ContactCard(
            icon: Icons.phone_outlined,
            title: '+965 5012 4567',
            subtitle: 'Phone',
          ),
          const SizedBox(height: 10),
          const _ContactCard(
            icon: Icons.email_outlined,
            title: 'care@keifac.com',
            subtitle: 'Email',
          ),
          const SizedBox(height: 10),
          const _ContactCard(
            icon: Icons.location_on_outlined,
            title: 'Downtown Branch',
            subtitle: 'Kuwait City',
          ),
        ],
      ),
    ),
  );
}

class CustomerLegalPage extends StatelessWidget {
  const CustomerLegalPage({required this.title, required this.body, super.key});

  final String title;
  final String body;

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: Text(title)),
    body: SafeArea(
      child: ListView(
        padding: const EdgeInsets.all(20),
        children: <Widget>[
          Text(title, style: Theme.of(context).textTheme.headlineSmall),
          const SizedBox(height: 8),
          Text(
            'last_updated'.tr,
            style: Theme.of(
              context,
            ).textTheme.bodySmall?.copyWith(color: CustomerColors.textMuted),
          ),
          const SizedBox(height: 20),
          Text(body, style: Theme.of(context).textTheme.bodyLarge),
        ],
      ),
    ),
  );
}

class _MoreSection extends StatelessWidget {
  const _MoreSection({required this.title, required this.children});

  final String title;
  final List<Widget> children;

  @override
  Widget build(BuildContext context) => Column(
    crossAxisAlignment: CrossAxisAlignment.stretch,
    children: <Widget>[
      Text(title, style: Theme.of(context).textTheme.titleMedium),
      const SizedBox(height: 10),
      Card(child: Column(children: children)),
    ],
  );
}

class _MoreTile extends StatelessWidget {
  const _MoreTile({
    required this.icon,
    required this.title,
    required this.onTap,
    this.destructive = false,
  });

  final IconData icon;
  final String title;
  final VoidCallback onTap;
  final bool destructive;

  @override
  Widget build(BuildContext context) => ListTile(
    minTileHeight: 56,
    leading: Icon(
      icon,
      color: destructive ? CustomerColors.error : CustomerColors.coffee,
    ),
    title: Text(
      title,
      style: TextStyle(color: destructive ? CustomerColors.error : null),
    ),
    trailing: const Icon(Icons.chevron_right_rounded),
    onTap: onTap,
  );
}

class _OfferCard extends StatelessWidget {
  const _OfferCard({
    required this.badge,
    required this.title,
    required this.description,
    required this.code,
  });

  final String badge;
  final String title;
  final String description;
  final String code;

  @override
  Widget build(BuildContext context) => Card(
    child: Padding(
      padding: const EdgeInsets.all(16),
      child: Row(
        children: <Widget>[
          CustomerStatusChip(label: badge, tone: CustomerStatusTone.pending),
          const SizedBox(width: 14),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: <Widget>[
                Text(title, style: Theme.of(context).textTheme.titleMedium),
                const SizedBox(height: 4),
                Text(description),
                const SizedBox(height: 8),
                Text(
                  code,
                  style: Theme.of(context).textTheme.labelLarge?.copyWith(
                    color: CustomerColors.coffee,
                  ),
                ),
              ],
            ),
          ),
        ],
      ),
    ),
  );
}

class _ActivityTile extends StatelessWidget {
  const _ActivityTile({
    required this.title,
    required this.date,
    required this.points,
    required this.earned,
  });

  final String title;
  final String date;
  final String points;
  final bool earned;

  @override
  Widget build(BuildContext context) => Card(
    child: ListTile(
      contentPadding: const EdgeInsets.all(14),
      leading: Icon(
        earned ? Icons.add_circle_outline : Icons.redeem_outlined,
        color: earned ? CustomerColors.success : CustomerColors.gold,
      ),
      title: Text(title),
      subtitle: Text(date),
      trailing: Text(
        points,
        style: Theme.of(context).textTheme.labelLarge?.copyWith(
          color: earned ? CustomerColors.success : CustomerColors.text,
        ),
      ),
    ),
  );
}

class _NotificationTile extends StatelessWidget {
  const _NotificationTile({
    required this.icon,
    required this.title,
    required this.message,
    required this.time,
    required this.unread,
    this.onTap,
  });

  final IconData icon;
  final String title;
  final String message;
  final String time;
  final bool unread;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) => Card(
    color: unread ? CustomerColors.cream : CustomerColors.surface,
    child: ListTile(
      onTap: onTap,
      contentPadding: const EdgeInsets.all(14),
      leading: CircleAvatar(
        backgroundColor: CustomerColors.surface,
        child: Icon(icon, color: CustomerColors.coffee),
      ),
      title: Text(title),
      subtitle: Padding(
        padding: const EdgeInsets.only(top: 4),
        child: Text(message),
      ),
      trailing: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: <Widget>[
          Text(time),
          if (unread) ...<Widget>[
            const SizedBox(height: 6),
            const CircleAvatar(
              radius: 4,
              backgroundColor: CustomerColors.coffee,
            ),
          ],
        ],
      ),
    ),
  );
}

class _PasswordField extends StatelessWidget {
  const _PasswordField({required this.controller, required this.label});

  final TextEditingController controller;
  final String label;

  @override
  Widget build(BuildContext context) => TextFormField(
    controller: controller,
    obscureText: true,
    decoration: InputDecoration(labelText: label),
    validator:
        (value) =>
            value == null || value.length < 8 ? 'password_minimum'.tr : null,
  );
}

class _ContactCard extends StatelessWidget {
  const _ContactCard({
    required this.icon,
    required this.title,
    required this.subtitle,
  });

  final IconData icon;
  final String title;
  final String subtitle;

  @override
  Widget build(BuildContext context) => Card(
    child: ListTile(
      contentPadding: const EdgeInsets.all(16),
      leading: Icon(icon, color: CustomerColors.coffee),
      title: Text(title),
      subtitle: Text(subtitle),
      trailing: const Icon(Icons.chevron_right_rounded),
    ),
  );
}
