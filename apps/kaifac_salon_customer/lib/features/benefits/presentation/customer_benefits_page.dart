import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/customer_components.dart';
import '../../../app/customer_theme.dart';
import 'customer_benefit_controller.dart';

class CustomerBenefitsPage extends StatefulWidget {
  const CustomerBenefitsPage({super.key});

  @override
  State<CustomerBenefitsPage> createState() => _CustomerBenefitsPageState();
}

class _CustomerBenefitsPageState extends State<CustomerBenefitsPage> {
  CustomerBenefitController? get _controller =>
      Get.isRegistered<CustomerBenefitController>()
          ? Get.find<CustomerBenefitController>()
          : null;

  @override
  void initState() {
    super.initState();
    _controller?.load();
  }

  @override
  Widget build(BuildContext context) {
    final controller = _controller;
    if (controller == null) return _buildPage(context, null);
    return Obx(() => _buildPage(context, controller));
  }

  Widget _buildPage(
    BuildContext context,
    CustomerBenefitController? controller,
  ) {
    final benefits = controller?.benefits.value;
    return Scaffold(
      appBar: AppBar(title: const Text('My benefits')),
      body: SafeArea(
        child:
            controller?.isLoading.value == true
                ? const Center(child: CircularProgressIndicator())
                : controller?.errorMessage.value != null
                ? Center(child: Text(controller!.errorMessage.value!))
                : ListView(
                  padding: const EdgeInsets.all(20),
                  children: <Widget>[
                    CustomerSectionHeader(
                      title: 'Memberships & packages',
                      subtitle:
                          '${benefits?.activeMembershipCount ?? 0} active memberships · '
                          '${benefits?.activePackageCount ?? 0} active packages',
                    ),
                    const SizedBox(height: 20),
                    if (benefits?.currentMembership case final membership?)
                      Card(
                        child: ListTile(
                          leading: const Icon(Icons.workspace_premium_outlined),
                          title: Text(membership.nameEnglish),
                          subtitle: Text(
                            '${membership.discountPercentage.toStringAsFixed(0)}% discount · '
                            'expires ${MaterialLocalizations.of(context).formatMediumDate(membership.expiryDate)}',
                          ),
                        ),
                      ),
                    ...?benefits?.activePackages.map(
                      (package) => Card(
                        child: ListTile(
                          leading: const Icon(Icons.card_giftcard_outlined),
                          title: Text(package.nameEnglish),
                          subtitle: Text(
                            '${package.remainingQuantity.toStringAsFixed(0)} remaining · '
                            'expires ${MaterialLocalizations.of(context).formatMediumDate(package.expiryDate)}',
                          ),
                        ),
                      ),
                    ),
                    if ((benefits?.activeMembershipCount ?? 0) == 0 &&
                        (benefits?.activePackageCount ?? 0) == 0)
                      const Center(
                        child: Padding(
                          padding: EdgeInsets.all(32),
                          child: Text(
                            'No active memberships or packages.',
                            style: TextStyle(color: CustomerColors.textMuted),
                          ),
                        ),
                      ),
                  ],
                ),
      ),
    );
  }
}
