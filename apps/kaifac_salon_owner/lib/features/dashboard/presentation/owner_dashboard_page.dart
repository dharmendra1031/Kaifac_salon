import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../session/presentation/owner_session_controller.dart';

class OwnerDashboardPage extends GetView<OwnerSessionController> {
  const OwnerDashboardPage({super.key});

  @override
  Widget build(BuildContext context) {
    final user = controller.session.value!.user;
    final tiles = <({IconData icon, String title})>[
      (icon: Icons.today_rounded, title: 'today_overview'.tr),
      (icon: Icons.calendar_month_rounded, title: 'appointments'.tr),
      (icon: Icons.payments_rounded, title: 'sales_summary'.tr),
      (icon: Icons.store_mall_directory_rounded, title: 'branch_overview'.tr),
      (icon: Icons.groups_rounded, title: 'employee_performance'.tr),
      (icon: Icons.notifications_active_rounded, title: 'alerts'.tr),
    ];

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
          IconButton(
            tooltip: 'logout'.tr,
            onPressed: controller.logout,
            icon: const Icon(Icons.logout_rounded),
          ),
        ],
      ),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.all(20),
          children: <Widget>[
            Text(
              '${'welcome'.tr}, ${user.fullName}',
              style: Theme.of(context).textTheme.headlineMedium?.copyWith(
                fontWeight: FontWeight.w700,
              ),
            ),
            const SizedBox(height: 6),
            Text(
              user.roles.isEmpty ? user.userType : user.roles.join(' · '),
              style: Theme.of(context).textTheme.bodyLarge,
            ),
            const SizedBox(height: 24),
            GridView.builder(
              shrinkWrap: true,
              physics: const NeverScrollableScrollPhysics(),
              itemCount: tiles.length,
              gridDelegate: const SliverGridDelegateWithMaxCrossAxisExtent(
                maxCrossAxisExtent: 360,
                mainAxisExtent: 170,
                crossAxisSpacing: 14,
                mainAxisSpacing: 14,
              ),
              itemBuilder: (context, index) {
                final tile = tiles[index];
                return Card(
                  child: Padding(
                    padding: const EdgeInsets.all(18),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: <Widget>[
                        CircleAvatar(child: Icon(tile.icon)),
                        const Spacer(),
                        Text(
                          tile.title,
                          style: Theme.of(context).textTheme.titleMedium?.copyWith(
                            fontWeight: FontWeight.w700,
                          ),
                        ),
                        const SizedBox(height: 6),
                        Text('secured_api_pending'.tr),
                      ],
                    ),
                  ),
                );
              },
            ),
          ],
        ),
      ),
    );
  }
}
