import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/owner_theme.dart';
import '../../../app/widgets/keifac_app_logo.dart';
import '../../../app/owner_branding_controller.dart';
import '../../session/presentation/owner_session_controller.dart';
import '../domain/owner_dashboard_report.dart';
import 'owner_dashboard_controller.dart';
import 'employee_performance_page.dart';

class OwnerDashboardPage extends GetView<OwnerDashboardController> {
  const OwnerDashboardPage({super.key});

  @override
  Widget build(BuildContext context) {
    final session = Get.find<OwnerSessionController>();
    final branding = Get.find<OwnerBrandingController>();
    return Scaffold(
      appBar: AppBar(
        title: const KeifacAppLogo(height: 40),
        actions: <Widget>[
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
          IconButton(
            tooltip: 'logout'.tr,
            onPressed: session.logout,
            icon: const Icon(Icons.logout_rounded),
          ),
        ],
      ),
      body: SafeArea(
        child: Obx(() {
          final currentSession = session.session.value;
          if (currentSession == null) return const SizedBox.shrink();
          final report = controller.report.value;
          return RefreshIndicator(
            onRefresh: controller.load,
            child: ListView(
              physics: const AlwaysScrollableScrollPhysics(),
              padding: const EdgeInsets.fromLTRB(18, 10, 18, 32),
              children: <Widget>[
                Container(
                  padding: const EdgeInsets.all(20),
                  decoration: BoxDecoration(
                    gradient: const LinearGradient(
                      begin: Alignment.topLeft,
                      end: Alignment.bottomRight,
                      colors: <Color>[Color(0xFF114868), Color(0xFF236D89)],
                    ),
                    borderRadius: BorderRadius.circular(18),
                    boxShadow: const <BoxShadow>[
                      BoxShadow(
                        color: Color(0x280B1420),
                        blurRadius: 24,
                        offset: Offset(0, 10),
                      ),
                    ],
                  ),
                  child: Row(
                    children: <Widget>[
                      Obx(
                        () => _SalonAvatar(
                          name: branding.salonName.value,
                          logoUrl: branding.logoUrl.value,
                        ),
                      ),
                      const SizedBox(width: 14),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: <Widget>[
                            Obx(
                              () => Text(
                                branding.salonName.value,
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                                style: Theme.of(context).textTheme.bodyMedium
                                    ?.copyWith(color: OwnerColors.periwinkle),
                              ),
                            ),
                            const SizedBox(height: 2),
                            Text(
                              '${'welcome'.tr}, ${currentSession.user.fullName}',
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              style: Theme.of(
                                context,
                              ).textTheme.headlineSmall?.copyWith(
                                color: Colors.white,
                                fontWeight: FontWeight.w700,
                              ),
                            ),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
                const SizedBox(height: 16),
                Card(
                  child: ListTile(
                    leading: const Icon(Icons.groups_rounded),
                    title: Text('employee_performance'.tr),
                    trailing: const Icon(Icons.chevron_right_rounded),
                    onTap:
                        () =>
                            Get.to<void>(() => const EmployeePerformancePage()),
                  ),
                ),
                const SizedBox(height: 12),
                Card(
                  child: Padding(
                    padding: const EdgeInsets.all(14),
                    child: Wrap(
                      spacing: 12,
                      runSpacing: 12,
                      crossAxisAlignment: WrapCrossAlignment.center,
                      children: <Widget>[
                        SizedBox(
                          width: 260,
                          child: DropdownButtonFormField<String>(
                            key: ValueKey(currentSession.user.currentBranchId),
                            isExpanded: true,
                            initialValue: currentSession.user.currentBranchId,
                            decoration: InputDecoration(
                              labelText: 'branch'.tr,
                              prefixIcon: const Icon(Icons.store_rounded),
                            ),
                            items: currentSession.user.branches
                                .map(
                                  (branch) => DropdownMenuItem(
                                    value: branch.branchId,
                                    child: Text(
                                      '${branch.name} · ${branch.code}',
                                      overflow: TextOverflow.ellipsis,
                                    ),
                                  ),
                                )
                                .toList(growable: false),
                            onChanged:
                                session.isSwitchingBranch.value
                                    ? null
                                    : (value) {
                                      if (value != null) {
                                        controller.switchBranch(value);
                                      }
                                    },
                          ),
                        ),
                        OutlinedButton.icon(
                          onPressed: () => _pickRange(context),
                          icon: const Icon(Icons.date_range_rounded),
                          label: FittedBox(
                            fit: BoxFit.scaleDown,
                            alignment: AlignmentDirectional.centerStart,
                            child: Text(
                              '${_date(controller.from.value)} — ${_date(controller.to.value)}',
                            ),
                          ),
                        ),
                        IconButton(
                          tooltip: 'refresh'.tr,
                          onPressed:
                              controller.isLoading.value
                                  ? null
                                  : controller.load,
                          icon: const Icon(Icons.refresh_rounded),
                        ),
                      ],
                    ),
                  ),
                ),
                if (controller.errorMessage.value != null) ...<Widget>[
                  const SizedBox(height: 12),
                  MaterialBanner(
                    content: Text(controller.errorMessage.value!),
                    actions: <Widget>[
                      TextButton(
                        onPressed: controller.load,
                        child: Text('retry'.tr),
                      ),
                    ],
                  ),
                ],
                if (controller.isLoading.value && report == null)
                  const Padding(
                    padding: EdgeInsets.all(48),
                    child: Center(child: CircularProgressIndicator()),
                  ),
                if (report != null) ...<Widget>[
                  const SizedBox(height: 16),
                  _MetricGrid(report: report),
                  const SizedBox(height: 16),
                  Card(
                    child: ExpansionTile(
                      leading: const Icon(Icons.insights_rounded),
                      title: Text('more_details'.tr),
                      childrenPadding: const EdgeInsets.fromLTRB(12, 0, 12, 12),
                      children: <Widget>[
                        _BreakdownCard(
                          title: 'appointment_status'.tr,
                          icon: Icons.calendar_month_rounded,
                          values: report.appointmentStatuses,
                          valueBuilder: (item) => item.count.toString(),
                        ),
                        const SizedBox(height: 12),
                        _BreakdownCard(
                          title: 'payment_methods'.tr,
                          icon: Icons.payments_rounded,
                          values: report.paymentMethods,
                          valueBuilder: (item) => _money(report, item.value),
                        ),
                        const SizedBox(height: 12),
                        _BreakdownCard(
                          title: 'top_services'.tr,
                          icon: Icons.content_cut_rounded,
                          values: report.topServices,
                          valueBuilder: (item) => _money(report, item.value),
                        ),
                        const SizedBox(height: 12),
                        _BreakdownCard(
                          title: 'top_employees'.tr,
                          icon: Icons.groups_rounded,
                          values: report.topEmployees,
                          valueBuilder: (item) => _money(report, item.value),
                        ),
                      ],
                    ),
                  ),
                ],
              ],
            ),
          );
        }),
      ),
    );
  }

  Future<void> _pickRange(BuildContext context) async {
    final picked = await showDateRangePicker(
      context: context,
      firstDate: DateTime.now().subtract(const Duration(days: 366)),
      lastDate: DateTime.now(),
      initialDateRange: DateTimeRange(
        start: controller.from.value,
        end: controller.to.value,
      ),
    );
    if (picked != null) await controller.setRange(picked.start, picked.end);
  }

  static String _date(DateTime value) =>
      '${value.year.toString().padLeft(4, '0')}-${value.month.toString().padLeft(2, '0')}-${value.day.toString().padLeft(2, '0')}';
  static String _money(DashboardReport report, double value) =>
      '${report.currencyCode} ${value.toStringAsFixed(report.currencyDecimalDigits)}';
}

class _SalonAvatar extends StatelessWidget {
  const _SalonAvatar({required this.name, required this.logoUrl});

  final String name;
  final String? logoUrl;

  @override
  Widget build(BuildContext context) => Container(
    width: 52,
    height: 52,
    clipBehavior: Clip.antiAlias,
    alignment: Alignment.center,
    decoration: BoxDecoration(
      color: Colors.white.withValues(alpha: .16),
      borderRadius: BorderRadius.circular(16),
    ),
    child:
        logoUrl == null
            ? Text(
              name.isEmpty ? 'S' : name.substring(0, 1).toUpperCase(),
              style: const TextStyle(
                color: Colors.white,
                fontSize: 24,
                fontWeight: FontWeight.w700,
              ),
            )
            : Image.network(
              logoUrl!,
              width: 52,
              height: 52,
              fit: BoxFit.cover,
              errorBuilder:
                  (_, _, _) =>
                      const Icon(Icons.storefront_rounded, color: Colors.white),
            ),
  );
}

class _MetricGrid extends StatelessWidget {
  const _MetricGrid({required this.report});
  final DashboardReport report;

  @override
  Widget build(BuildContext context) {
    final metrics = <({String label, String value, IconData icon})>[
      (
        label: 'net_sales'.tr,
        value: OwnerDashboardPage._money(report, report.netSales),
        icon: Icons.trending_up_rounded,
      ),
      (
        label: 'gross_sales'.tr,
        value: OwnerDashboardPage._money(report, report.grossSales),
        icon: Icons.point_of_sale_rounded,
      ),
      (
        label: 'refunds'.tr,
        value: OwnerDashboardPage._money(report, report.refunds),
        icon: Icons.currency_exchange_rounded,
      ),
      (
        label: 'invoices'.tr,
        value: report.invoiceCount.toString(),
        icon: Icons.receipt_long_rounded,
      ),
      (
        label: 'appointments'.tr,
        value: report.appointmentCount.toString(),
        icon: Icons.event_available_rounded,
      ),
      (
        label: 'low_stock'.tr,
        value: report.lowStockProductCount.toString(),
        icon: Icons.inventory_2_rounded,
      ),
    ];
    return GridView.builder(
      shrinkWrap: true,
      physics: const NeverScrollableScrollPhysics(),
      itemCount: metrics.length,
      gridDelegate: const SliverGridDelegateWithMaxCrossAxisExtent(
        maxCrossAxisExtent: 260,
        mainAxisExtent: 132,
        crossAxisSpacing: 12,
        mainAxisSpacing: 12,
      ),
      itemBuilder: (_, index) {
        final metric = metrics[index];
        return Card(
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: <Widget>[
                Container(
                  width: 38,
                  height: 38,
                  decoration: BoxDecoration(
                    color: OwnerColors.royal.withValues(alpha: .10),
                    borderRadius: BorderRadius.circular(12),
                  ),
                  child: Icon(metric.icon, color: OwnerColors.royal, size: 20),
                ),
                const Spacer(),
                Text(
                  metric.value,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: Theme.of(
                    context,
                  ).textTheme.titleLarge?.copyWith(fontWeight: FontWeight.w800),
                ),
                Text(
                  metric.label,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(color: OwnerColors.muted),
                ),
              ],
            ),
          ),
        );
      },
    );
  }
}

class _BreakdownCard extends StatelessWidget {
  const _BreakdownCard({
    required this.title,
    required this.icon,
    required this.values,
    required this.valueBuilder,
  });
  final String title;
  final IconData icon;
  final List<DashboardValue> values;
  final String Function(DashboardValue) valueBuilder;

  @override
  Widget build(BuildContext context) => Card(
    margin: EdgeInsets.zero,
    child: Padding(
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: <Widget>[
          Row(
            children: <Widget>[
              Container(
                width: 36,
                height: 36,
                decoration: BoxDecoration(
                  color: OwnerColors.royal.withValues(alpha: .10),
                  borderRadius: BorderRadius.circular(11),
                ),
                child: Icon(icon, color: OwnerColors.royal, size: 19),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: Text(
                  title,
                  style: Theme.of(context).textTheme.titleMedium?.copyWith(
                    fontWeight: FontWeight.w800,
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 10),
          if (values.isEmpty)
            Text('no_data'.tr)
          else
            ...values
                .take(5)
                .map(
                  (item) => ListTile(
                    dense: true,
                    contentPadding: EdgeInsets.zero,
                    title: Text(item.code.replaceAll('_', ' ')),
                    trailing: Text(
                      valueBuilder(item),
                      style: const TextStyle(
                        color: OwnerColors.navy,
                        fontWeight: FontWeight.w800,
                      ),
                    ),
                  ),
                ),
        ],
      ),
    ),
  );
}
