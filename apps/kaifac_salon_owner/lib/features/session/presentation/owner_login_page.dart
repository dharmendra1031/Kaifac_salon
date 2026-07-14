import 'package:flutter/material.dart';
import 'package:get/get.dart';

import 'owner_session_controller.dart';

class OwnerLoginPage extends GetView<OwnerSessionController> {
  const OwnerLoginPage({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: SafeArea(
        child: Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.all(24),
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 440),
              child: Card(
                child: Padding(
                  padding: const EdgeInsets.all(24),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: <Widget>[
                      Row(
                        mainAxisAlignment: MainAxisAlignment.spaceBetween,
                        children: <Widget>[
                          CircleAvatar(
                            radius: 26,
                            child: Text(
                              'K',
                              style: Theme.of(context).textTheme.headlineSmall,
                            ),
                          ),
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
                      const SizedBox(height: 24),
                      Text(
                        'owner_login'.tr,
                        style: Theme.of(context).textTheme.headlineMedium?.copyWith(
                          fontWeight: FontWeight.w700,
                        ),
                      ),
                      const SizedBox(height: 24),
                      TextField(
                        controller: controller.loginController,
                        keyboardType: TextInputType.emailAddress,
                        textInputAction: TextInputAction.next,
                        decoration: InputDecoration(
                          labelText: 'login_hint'.tr,
                          prefixIcon: const Icon(Icons.person_outline_rounded),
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
                            style: TextStyle(color: Theme.of(context).colorScheme.error),
                          ),
                        );
                      }),
                      Obx(
                        () => FilledButton.icon(
                          onPressed: controller.isSubmitting.value
                              ? null
                              : controller.login,
                          icon: controller.isSubmitting.value
                              ? const SizedBox.square(
                                  dimension: 18,
                                  child: CircularProgressIndicator(strokeWidth: 2),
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
    );
  }
}
