import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../session/presentation/customer_session_controller.dart';

class CustomerHomePage extends GetView<CustomerSessionController> {
  const CustomerHomePage({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('app_title'.tr),
        actions: <Widget>[
          PopupMenuButton<String>(
            tooltip: 'language'.tr,
            onSelected: controller.changeLanguage,
            itemBuilder: (context) => <PopupMenuEntry<String>>[
              PopupMenuItem(value: 'en', child: Text('english'.tr)),
              PopupMenuItem(value: 'ar', child: Text('arabic'.tr)),
            ],
            icon: const Icon(Icons.language_rounded),
          ),
        ],
      ),
      body: SafeArea(
        child: Obx(() {
          if (controller.isInitializing.value) {
            return const Center(child: CircularProgressIndicator());
          }

          final initializationError = controller.initializationError.value;
          return ListView(
            padding: const EdgeInsets.all(20),
            children: <Widget>[
              if (initializationError != null) ...<Widget>[
                Card(
                  color: Theme.of(context).colorScheme.errorContainer,
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: <Widget>[
                        Icon(
                          Icons.info_outline_rounded,
                          color: Theme.of(context).colorScheme.onErrorContainer,
                        ),
                        const SizedBox(width: 12),
                        Expanded(
                          child: Text(
                            initializationError,
                            style: TextStyle(
                              color: Theme.of(context).colorScheme.onErrorContainer,
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 16),
              ],
              Text(
                'welcome'.tr,
                style: Theme.of(context).textTheme.headlineMedium?.copyWith(
                  fontWeight: FontWeight.w700,
                ),
              ),
              const SizedBox(height: 8),
              Text(
                'foundation_ready'.tr,
                style: Theme.of(context).textTheme.bodyLarge,
              ),
              const SizedBox(height: 24),
              _FeatureCard(
                icon: Icons.content_cut_rounded,
                title: 'browse_services'.tr,
              ),
              const SizedBox(height: 12),
              _FeatureCard(
                icon: Icons.calendar_month_rounded,
                title: 'book_appointment'.tr,
              ),
              const SizedBox(height: 12),
              _FeatureCard(
                icon: Icons.workspace_premium_rounded,
                title: 'my_benefits'.tr,
              ),
              const SizedBox(height: 12),
              _FeatureCard(
                icon: Icons.notifications_active_rounded,
                title: 'notifications'.tr,
              ),
            ],
          );
        }),
      ),
    );
  }
}

class _FeatureCard extends StatelessWidget {
  const _FeatureCard({required this.icon, required this.title});

  final IconData icon;
  final String title;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: ListTile(
        contentPadding: const EdgeInsets.symmetric(horizontal: 18, vertical: 10),
        leading: CircleAvatar(child: Icon(icon)),
        title: Text(title, style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Text('coming_after_api'.tr),
      ),
    );
  }
}
