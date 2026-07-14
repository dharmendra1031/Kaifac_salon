import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../features/dashboard/presentation/owner_dashboard_page.dart';
import '../features/session/presentation/owner_login_page.dart';
import '../features/session/presentation/owner_session_controller.dart';

class OwnerRootPage extends GetView<OwnerSessionController> {
  const OwnerRootPage({super.key});

  @override
  Widget build(BuildContext context) {
    return Obx(() {
      if (controller.isInitializing.value) {
        return const Scaffold(
          body: Center(child: CircularProgressIndicator()),
        );
      }

      return controller.session.value == null
          ? const OwnerLoginPage()
          : const OwnerDashboardPage();
    });
  }
}
