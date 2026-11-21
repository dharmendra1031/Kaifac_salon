import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/owner_branding_controller.dart';
import '../../../app/owner_theme.dart';
import '../../../app/widgets/keifac_app_logo.dart';
import '../../session/domain/owner_session.dart';
import '../../session/presentation/owner_session_controller.dart';
import '../domain/owner_dashboard_report.dart';
import 'employee_performance_page.dart';
import 'owner_dashboard_controller.dart';
import 'owner_dashboard_sections.dart';

class OwnerDashboardPage extends StatefulWidget {
  const OwnerDashboardPage({super.key});

  @override
  State<OwnerDashboardPage> createState() => _OwnerDashboardPageState();
}

class _OwnerDashboardPageState extends State<OwnerDashboardPage> {
  final _dashboard = Get.find<OwnerDashboardController>();
  final _session = Get.find<OwnerSessionController>();
  final _branding = Get.find<OwnerBrandingController>();
  int _selectedTab = 0;

  @override
  Widget build(BuildContext context) {
    final width = MediaQuery.sizeOf(context).width;
    return Scaffold(
      appBar: AppBar(
        toolbarHeight: 66,
        titleSpacing: 8,
        leading: const Center(child: KeifacAppLogo(height: 36)),
        title: Obx(
          () => Text(
            '${_branding.salonName.value} Owner',
            maxLines: 1,
            overflow: TextOverflow.ellipsis,
            style: const TextStyle(
              fontWeight: FontWeight.w800,
              fontSize: 20,
              color: OwnerColors.navy,
            ),
          ),
        ),
        actions: <Widget>[
          PopupMenuButton<String>(
            tooltip: 'language'.tr,
            onSelected: _session.changeLanguage,
            itemBuilder:
                (_) => <PopupMenuEntry<String>>[
                  PopupMenuItem(value: 'en', child: Text('english'.tr)),
                  PopupMenuItem(value: 'ar', child: Text('arabic'.tr)),
                ],
            icon: const Icon(Icons.language_rounded),
          ),
          IconButton(
            tooltip: 'logout'.tr,
            onPressed: _session.logout,
            icon: const Icon(Icons.logout_rounded),
          ),
          const SizedBox(width: 8),
        ],
      ),
      bottomNavigationBar: NavigationBar(
        height: 72,
        elevation: 1,
        backgroundColor: Colors.white,
        indicatorColor: const Color(0xFFE1EFFF),
        labelBehavior:
            width < 390
                ? NavigationDestinationLabelBehavior.onlyShowSelected
                : NavigationDestinationLabelBehavior.alwaysShow,
        selectedIndex: _selectedTab,
        onDestinationSelected: (index) => setState(() => _selectedTab = index),
        destinations: <NavigationDestination>[
          NavigationDestination(
            icon: const Icon(Icons.dashboard_outlined),
            selectedIcon: const Icon(Icons.dashboard_rounded),
            label: 'dashboard'.tr,
          ),
          NavigationDestination(
            icon: const Icon(Icons.event_outlined),
            selectedIcon: const Icon(Icons.event_rounded),
            label: 'appointments'.tr,
          ),
          NavigationDestination(
            icon: const Icon(Icons.bar_chart_outlined),
            selectedIcon: const Icon(Icons.bar_chart_rounded),
            label: 'reports'.tr,
          ),
          NavigationDestination(
            icon: const Icon(Icons.inventory_2_outlined),
            selectedIcon: const Icon(Icons.inventory_2_rounded),
            label: 'inventory'.tr,
          ),
          NavigationDestination(
            icon: const Icon(Icons.more_horiz_rounded),
            label: 'more'.tr,
          ),
        ],
      ),
      body: SafeArea(
        child: Obx(() {
          final current = _session.session.value;
          if (current == null) return const SizedBox.shrink();
          final report = _dashboard.report.value;
          return RefreshIndicator(
            onRefresh: _dashboard.load,
            child: ListView(
              physics: const AlwaysScrollableScrollPhysics(),
              padding: EdgeInsets.symmetric(
                horizontal: width >= 720 ? 28 : 16,
                vertical: 16,
              ),
              children: <Widget>[
                Center(
                  child: ConstrainedBox(
                    constraints: const BoxConstraints(maxWidth: 1120),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: <Widget>[
                        _WelcomeBanner(owner: current),
                        const SizedBox(height: 16),
                        Card(
                          child: ListTile(
                            leading: const Icon(Icons.groups_rounded),
                            title: Text('employee_performance'.tr),
                            trailing: const Icon(Icons.chevron_right_rounded),
                            onTap:
                                () => Get.to<void>(
                                  () => const EmployeePerformancePage(),
                                ),
                          ),
                        ),
                        const SizedBox(height: 12),
                        _filters(current),
                        if (_dashboard.errorMessage.value != null) ...<Widget>[
                          const SizedBox(height: 12),
                          MaterialBanner(
                            content: Text(_dashboard.errorMessage.value!),
                            actions: <Widget>[
                              TextButton(
                                onPressed: _dashboard.load,
                                child: Text('retry'.tr),
                              ),
                            ],
                          ),
                        ],
                        if (_dashboard.isLoading.value && report == null)
                          const Padding(
                            padding: EdgeInsets.all(48),
                            child: Center(child: CircularProgressIndicator()),
                          ),
                        if (report != null) ...<Widget>[
                          const SizedBox(height: 20),
                          AnimatedSwitcher(
                            duration:
                                MediaQuery.disableAnimationsOf(context)
                                    ? Duration.zero
                                    : const Duration(milliseconds: 280),
                            child: Column(
                              key: ValueKey(_selectedTab),
                              crossAxisAlignment: CrossAxisAlignment.stretch,
                              children: _reportSections(report),
                            ),
                          ),
                        ],
                      ],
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

  Widget _filters(OwnerSession current) => Container(
    padding: const EdgeInsets.all(14),
    decoration: BoxDecoration(
      color: Colors.white,
      borderRadius: BorderRadius.circular(22),
      border: Border.all(color: OwnerColors.border),
      boxShadow: const <BoxShadow>[
        BoxShadow(
          color: Color(0x0C234E86),
          blurRadius: 24,
          offset: Offset(0, 8),
        ),
      ],
    ),
    child: LayoutBuilder(
      builder: (context, constraints) {
        final branch = DropdownButtonFormField<int>(
          key: ValueKey(current.user.currentBranchId),
          isExpanded: true,
          initialValue: current.user.currentBranchId,
          decoration: InputDecoration(
            labelText: 'branch'.tr,
            prefixIcon: const Icon(Icons.storefront_rounded),
          ),
          items: current.user.branches
              .map(
                (item) => DropdownMenuItem(
                  value: item.branchId,
                  child: Text(item.name, overflow: TextOverflow.ellipsis),
                ),
              )
              .toList(growable: false),
          onChanged:
              _session.isSwitchingBranch.value
                  ? null
                  : (id) {
                    if (id != null) _dashboard.switchBranch(id);
                  },
        );
        final range = SizedBox(
          height: 56,
          child: OutlinedButton.icon(
            onPressed: () => _pickRange(context),
            icon: const Icon(Icons.calendar_today_rounded, size: 20),
            label: FittedBox(
              fit: BoxFit.scaleDown,
              child: Text(
                '${_date(_dashboard.from.value)} – ${_date(_dashboard.to.value)}',
                maxLines: 1,
              ),
            ),
          ),
        );
        final refresh = IconButton.filledTonal(
          tooltip: 'refresh'.tr,
          onPressed: _dashboard.isLoading.value ? null : _dashboard.load,
          icon: const Icon(Icons.refresh_rounded),
          style: IconButton.styleFrom(
            minimumSize: const Size(54, 54),
            backgroundColor: const Color(0xFFE9F3FF),
            foregroundColor: OwnerColors.royal,
          ),
        );
        if (constraints.maxWidth < 620) {
          return Column(
            children: <Widget>[
              branch,
              const SizedBox(height: 12),
              Row(
                children: <Widget>[
                  Expanded(child: range),
                  const SizedBox(width: 10),
                  refresh,
                ],
              ),
            ],
          );
        }
        return Row(
          children: <Widget>[
            Expanded(flex: 3, child: branch),
            const SizedBox(width: 12),
            Expanded(flex: 3, child: range),
            const SizedBox(width: 12),
            refresh,
          ],
        );
      },
    ),
  );

  List<Widget> _reportSections(DashboardReport report) {
    switch (_selectedTab) {
      case 1:
        return <Widget>[
          OwnerMetricGrid(report: report, metricIndices: const <int>[4]),
          const SizedBox(height: 16),
          OwnerBreakdownCard(
            title: 'appointment_status'.tr,
            icon: Icons.event_available_rounded,
            values: report.appointmentStatuses,
            valueBuilder: (item) => item.count.toString(),
          ),
        ];
      case 2:
        return <Widget>[_salesPanels(report)];
      case 3:
        return <Widget>[
          OwnerInventorySummary(count: report.lowStockProductCount),
        ];
      case 4:
        return _topPerformers(report);
      default:
        return <Widget>[
          OwnerMetricGrid(report: report),
          const SizedBox(height: 18),
          _salesPanels(report),
          const SizedBox(height: 14),
          Card(
            child: ExpansionTile(
              leading: const Icon(Icons.insights_rounded),
              title: Text('more_details'.tr),
              childrenPadding: const EdgeInsets.fromLTRB(12, 0, 12, 12),
              children: <Widget>[
                OwnerBreakdownCard(
                  title: 'appointment_status'.tr,
                  icon: Icons.event_available_rounded,
                  values: report.appointmentStatuses,
                  valueBuilder: (item) => item.count.toString(),
                ),
                const SizedBox(height: 14),
                ..._topPerformers(report),
              ],
            ),
          ),
        ];
    }
  }

  List<Widget> _topPerformers(DashboardReport report) => <Widget>[
    OwnerBreakdownCard(
      title: 'top_services'.tr,
      icon: Icons.content_cut_rounded,
      values: report.topServices,
      valueBuilder: (item) => formatOwnerMoney(report, item.value),
    ),
    const SizedBox(height: 14),
    OwnerBreakdownCard(
      title: 'top_employees'.tr,
      icon: Icons.people_alt_rounded,
      values: report.topEmployees,
      valueBuilder: (item) => formatOwnerMoney(report, item.value),
    ),
  ];

  Widget _salesPanels(DashboardReport report) => LayoutBuilder(
    builder: (context, constraints) {
      final sales = OwnerSalesBreakdown(report: report);
      final payments = OwnerPaymentMix(report: report);
      if (constraints.maxWidth >= 720) {
        return Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: <Widget>[
            Expanded(child: sales),
            const SizedBox(width: 14),
            Expanded(child: payments),
          ],
        );
      }
      return Column(
        children: <Widget>[sales, const SizedBox(height: 14), payments],
      );
    },
  );

  Future<void> _pickRange(BuildContext context) async {
    final today = DateUtils.dateOnly(DateTime.now());
    final picked = await showDateRangePicker(
      context: context,
      firstDate: today.subtract(const Duration(days: 366)),
      lastDate: today,
      initialDateRange: DateTimeRange(
        start: _dashboard.from.value,
        end: _dashboard.to.value,
      ),
    );
    if (picked != null) await _dashboard.setRange(picked.start, picked.end);
  }

  static String _date(DateTime value) =>
      '${value.year.toString().padLeft(4, '0')}-${value.month.toString().padLeft(2, '0')}-${value.day.toString().padLeft(2, '0')}';
}

class _WelcomeBanner extends StatelessWidget {
  const _WelcomeBanner({required this.owner});

  final OwnerSession owner;

  @override
  Widget build(BuildContext context) => Container(
    constraints: const BoxConstraints(minHeight: 150),
    clipBehavior: Clip.antiAlias,
    decoration: BoxDecoration(
      gradient: const LinearGradient(
        begin: AlignmentDirectional.topStart,
        end: AlignmentDirectional.bottomEnd,
        colors: <Color>[
          Color(0xFFF8FBFF),
          Color(0xFFE5F0FF),
          Color(0xFFACD5FF),
        ],
      ),
      borderRadius: BorderRadius.circular(28),
      border: Border.all(color: const Color(0xFFCFDFF9)),
    ),
    child: Stack(
      children: <Widget>[
        PositionedDirectional(
          end: -60,
          top: -90,
          child: Container(
            width: 260,
            height: 260,
            decoration: BoxDecoration(
              shape: BoxShape.circle,
              color: OwnerColors.royal.withValues(alpha: .09),
            ),
          ),
        ),
        PositionedDirectional(
          end: 24,
          bottom: -25,
          child: Icon(
            Icons.chair_alt_rounded,
            size: 156,
            color: OwnerColors.royal.withValues(alpha: .12),
          ),
        ),
        Padding(
          padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 24),
          child: Row(
            children: <Widget>[
              Container(
                width: 56,
                height: 56,
                decoration: BoxDecoration(
                  color: const Color(0xFFDDEEFF),
                  borderRadius: BorderRadius.circular(18),
                  boxShadow: const <BoxShadow>[
                    BoxShadow(color: Color(0x184A84D2), blurRadius: 14),
                  ],
                ),
                child: const Icon(
                  Icons.workspace_premium_rounded,
                  color: OwnerColors.royal,
                  size: 32,
                ),
              ),
              const SizedBox(width: 16),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: <Widget>[
                    Text(
                      '${'welcome'.tr},',
                      style: const TextStyle(
                        fontSize: 16,
                        color: OwnerColors.muted,
                      ),
                    ),
                    const SizedBox(height: 3),
                    Text(
                      owner.user.fullName,
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      style: Theme.of(context).textTheme.headlineSmall
                          ?.copyWith(color: OwnerColors.navy),
                    ),
                    const SizedBox(height: 9),
                    Container(
                      padding: const EdgeInsets.symmetric(
                        horizontal: 12,
                        vertical: 5,
                      ),
                      decoration: BoxDecoration(
                        color: const Color(0xFFD6E8FF),
                        borderRadius: BorderRadius.circular(20),
                      ),
                      child: Text(
                        'owner'.tr,
                        style: const TextStyle(
                          color: OwnerColors.royal,
                          fontWeight: FontWeight.w700,
                        ),
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ],
    ),
  );
}
