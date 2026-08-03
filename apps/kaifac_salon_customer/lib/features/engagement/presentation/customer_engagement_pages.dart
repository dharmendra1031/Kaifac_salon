import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/customer_components.dart';
import '../../../app/customer_theme.dart';
import '../../session/presentation/customer_session_controller.dart';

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
                  onTap: () => _confirmDelete(context),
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

  Future<void> _confirmDelete(BuildContext context) async {
    await showDialog<void>(
      context: context,
      builder:
          (dialogContext) => AlertDialog(
            icon: const Icon(
              Icons.warning_amber_rounded,
              color: CustomerColors.error,
            ),
            title: Text('delete_account_confirmation'.tr),
            content: Text('delete_account_confirmation_message'.tr),
            actions: <Widget>[
              TextButton(
                onPressed: () => Navigator.pop(dialogContext),
                child: Text('keep_account'.tr),
              ),
              FilledButton(
                style: FilledButton.styleFrom(
                  backgroundColor: CustomerColors.error,
                ),
                onPressed: () {
                  Navigator.pop(dialogContext);
                  Get.snackbar(
                    'request_not_submitted'.tr,
                    'delete_requires_support'.tr,
                    snackPosition: SnackPosition.BOTTOM,
                  );
                },
                child: Text('delete_account'.tr),
              ),
            ],
          ),
    );
  }
}

class CustomerLoyaltyPage extends StatelessWidget {
  const CustomerLoyaltyPage({super.key});

  @override
  Widget build(BuildContext context) => Scaffold(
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
                  style: Theme.of(
                    context,
                  ).textTheme.bodyMedium?.copyWith(color: CustomerColors.cream),
                ),
                const SizedBox(height: 8),
                Text(
                  '1,240',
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
          const _ActivityTile(
            title: 'Haircut & Styling',
            date: '28 Jul 2026',
            points: '+120',
            earned: true,
          ),
          const SizedBox(height: 10),
          const _ActivityTile(
            title: 'Booking reward',
            date: '12 Jul 2026',
            points: '-300',
            earned: false,
          ),
        ],
      ),
    ),
  );
}

class CustomerOffersPage extends StatelessWidget {
  const CustomerOffersPage({super.key});

  @override
  Widget build(BuildContext context) => Scaffold(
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
          Container(
            padding: const EdgeInsets.all(20),
            decoration: BoxDecoration(
              color: const Color(0xFF5D83F7),
              borderRadius: BorderRadius.circular(24),
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: <Widget>[
                Text(
                  'WELCOME20',
                  style: Theme.of(
                    context,
                  ).textTheme.labelLarge?.copyWith(color: Colors.white),
                ),
                const SizedBox(height: 22),
                Text(
                  '20% OFF',
                  style: Theme.of(
                    context,
                  ).textTheme.headlineMedium?.copyWith(color: Colors.white),
                ),
                const SizedBox(height: 12),
                Text(
                  'Valid on your first booking',
                  style: Theme.of(
                    context,
                  ).textTheme.bodyMedium?.copyWith(color: Colors.white),
                ),
              ],
            ),
          ),
          const SizedBox(height: 24),
          _OfferCard(
            badge: 'SPA5',
            title: 'SPA5',
            description: 'KWD 5 off on Hair Spa',
            code: 'Use',
          ),
          const SizedBox(height: 16),
          _OfferCard(
            badge: '10%',
            title: 'WEEKDAY10',
            description: '10% off Mon–Wed',
            code: 'Use',
          ),
        ],
      ),
    ),
  );
}

class CustomerNotificationsPage extends StatefulWidget {
  const CustomerNotificationsPage({super.key});

  @override
  State<CustomerNotificationsPage> createState() =>
      _CustomerNotificationsPageState();
}

class _CustomerNotificationsPageState extends State<CustomerNotificationsPage> {
  final bool _markedRead = false;

  @override
  Widget build(BuildContext context) => Scaffold(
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
          _NotificationTile(
            icon: Icons.event_available_outlined,
            title: 'booking_confirmed_notification'.tr,
            message: 'booking_confirmed_notification_message'.tr,
            time: '2h',
            unread: !_markedRead,
          ),
          const SizedBox(height: 10),
          _NotificationTile(
            icon: Icons.local_offer_outlined,
            title: 'new_offer_notification'.tr,
            message: 'new_offer_notification_message'.tr,
            time: '1d',
            unread: false,
          ),
          const SizedBox(height: 14),
          _NotificationTile(
            icon: Icons.alarm_outlined,
            title: 'Reminder',
            message: 'Your appointment starts tomorrow.',
            time: '1d',
            unread: false,
          ),
        ],
      ),
    ),
  );
}

class CustomerFavoritesPage extends StatefulWidget {
  const CustomerFavoritesPage({required this.staff, super.key});

  final bool staff;

  @override
  State<CustomerFavoritesPage> createState() => _CustomerFavoritesPageState();
}

class _CustomerFavoritesPageState extends State<CustomerFavoritesPage> {
  late final List<String> _items =
      widget.staff
          ? <String>['Maya Ali', 'Emma Johnson']
          : <String>['Haircut & Styling', 'Hair Spa'];

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      title: Text(widget.staff ? 'favorite_staff'.tr : 'favorite_services'.tr),
    ),
    body: SafeArea(
      child:
          _items.isEmpty
              ? Center(child: Text('no_favorites'.tr))
              : ListView.separated(
                padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
                itemCount: _items.length,
                separatorBuilder: (_, _) => const SizedBox(height: 10),
                itemBuilder: (context, index) {
                  final item = _items[index];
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
                        onPressed: () => setState(() => _items.removeAt(index)),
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
              onPressed: () {
                if (!(_formKey.currentState?.validate() ?? false)) return;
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
  });

  final IconData icon;
  final String title;
  final String message;
  final String time;
  final bool unread;

  @override
  Widget build(BuildContext context) => Card(
    color: unread ? CustomerColors.cream : CustomerColors.surface,
    child: ListTile(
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
