import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/owner_theme.dart';
import '../domain/owner_dashboard_report.dart';

String formatOwnerMoney(DashboardReport report, double amount) =>
    '${report.currencyCode} ${amount.toStringAsFixed(report.currencyDecimalDigits)}';

class OwnerMetricGrid extends StatelessWidget {
  const OwnerMetricGrid({
    super.key,
    required this.report,
    this.metricIndices = const <int>[0, 1, 2, 3, 4, 5],
  });

  final DashboardReport report;
  final List<int> metricIndices;

  @override
  Widget build(BuildContext context) {
    final metrics = <_Metric>[
      _Metric(
        'net_sales'.tr,
        report.netSales,
        Icons.trending_up_rounded,
        const Color(0xFFE8FAF1),
        const Color(0xFF11966B),
        true,
      ),
      _Metric(
        'gross_sales'.tr,
        report.grossSales,
        Icons.point_of_sale_rounded,
        const Color(0xFFF1EDFF),
        const Color(0xFF7754DB),
        true,
      ),
      _Metric(
        'refunds'.tr,
        report.refunds,
        Icons.currency_exchange_rounded,
        const Color(0xFFFFF0F1),
        const Color(0xFFDA6372),
        true,
      ),
      _Metric(
        'invoices'.tr,
        report.invoiceCount.toDouble(),
        Icons.receipt_long_rounded,
        const Color(0xFFE8F4FF),
        const Color(0xFF267EE9),
        false,
      ),
      _Metric(
        'appointments'.tr,
        report.appointmentCount.toDouble(),
        Icons.event_available_rounded,
        const Color(0xFFE9F5FF),
        const Color(0xFF268FD2),
        false,
      ),
      _Metric(
        'low_stock'.tr,
        report.lowStockProductCount.toDouble(),
        Icons.inventory_2_rounded,
        const Color(0xFFFFF5E8),
        const Color(0xFFD78B24),
        false,
      ),
    ];

    return LayoutBuilder(
      builder: (context, constraints) {
        final width = constraints.maxWidth;
        final columns =
            width >= 760
                ? 3
                : width < 290
                ? 1
                : 2;
        return GridView.builder(
          itemCount: metricIndices.length,
          shrinkWrap: true,
          physics: const NeverScrollableScrollPhysics(),
          gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
            crossAxisCount: columns,
            mainAxisExtent: width < 380 ? 142 : 154,
            crossAxisSpacing: 12,
            mainAxisSpacing: 12,
          ),
          itemBuilder: (context, index) {
            final metric = metrics[metricIndices[index]];
            return Container(
              padding: EdgeInsets.all(width < 380 ? 13 : 17),
              decoration: BoxDecoration(
                color: metric.background,
                border: Border.all(color: metric.accent.withValues(alpha: .18)),
                borderRadius: BorderRadius.circular(22),
                boxShadow: const <BoxShadow>[
                  BoxShadow(
                    color: Color(0x0C234E86),
                    blurRadius: 16,
                    offset: Offset(0, 6),
                  ),
                ],
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: <Widget>[
                  Container(
                    width: 45,
                    height: 45,
                    decoration: BoxDecoration(
                      color: Colors.white.withValues(alpha: .72),
                      borderRadius: BorderRadius.circular(15),
                    ),
                    child: Icon(metric.icon, color: metric.accent, size: 25),
                  ),
                  const Spacer(),
                  Text(
                    metric.label,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: const TextStyle(
                      color: OwnerColors.muted,
                      fontWeight: FontWeight.w600,
                      fontSize: 13,
                    ),
                  ),
                  const SizedBox(height: 4),
                  SizedBox(
                    height: 30,
                    width: double.infinity,
                    child: Align(
                      alignment: AlignmentDirectional.centerStart,
                      child: TweenAnimationBuilder<double>(
                        tween: Tween<double>(begin: 0, end: metric.amount),
                        duration:
                            MediaQuery.disableAnimationsOf(context)
                                ? Duration.zero
                                : const Duration(milliseconds: 650),
                        curve: Curves.easeOutCubic,
                        builder:
                            (context, value, _) => FittedBox(
                              fit: BoxFit.scaleDown,
                              alignment: AlignmentDirectional.centerStart,
                              child: Text(
                                metric.isMoney
                                    ? formatOwnerMoney(report, value)
                                    : value.round().toString(),
                                maxLines: 1,
                                style: const TextStyle(
                                  fontSize: 24,
                                  height: 1.1,
                                  fontWeight: FontWeight.w800,
                                  color: OwnerColors.navy,
                                ),
                              ),
                            ),
                      ),
                    ),
                  ),
                ],
              ),
            );
          },
        );
      },
    );
  }
}

class _Metric {
  const _Metric(
    this.label,
    this.amount,
    this.icon,
    this.background,
    this.accent,
    this.isMoney,
  );

  final String label;
  final double amount;
  final IconData icon;
  final Color background;
  final Color accent;
  final bool isMoney;
}

class OwnerSalesBreakdown extends StatelessWidget {
  const OwnerSalesBreakdown({super.key, required this.report});

  final DashboardReport report;

  @override
  Widget build(BuildContext context) {
    final rows = <({String label, double amount, Color color})>[
      (
        label: 'gross_sales'.tr,
        amount: report.grossSales,
        color: const Color(0xFF2767E8),
      ),
      (
        label: 'discounts'.tr,
        amount: report.discounts,
        color: const Color(0xFFA48AE3),
      ),
      (label: 'tax'.tr, amount: report.tax, color: const Color(0xFF45ADC6)),
      (
        label: 'refunds'.tr,
        amount: report.refunds,
        color: const Color(0xFFEB7A87),
      ),
      (
        label: 'net_sales'.tr,
        amount: report.netSales,
        color: const Color(0xFF24A47C),
      ),
    ];
    final largest = rows.fold<double>(
      0,
      (max, row) => math.max(max, row.amount.abs()),
    );
    return _Panel(
      title: 'sales_overview'.tr,
      icon: Icons.insights_rounded,
      child: Column(
        children: rows
            .map((row) {
              final progress = largest == 0 ? 0.0 : row.amount.abs() / largest;
              return Padding(
                padding: const EdgeInsets.only(bottom: 14),
                child: Column(
                  children: <Widget>[
                    Row(
                      children: <Widget>[
                        Expanded(
                          child: Text(
                            row.label,
                            style: const TextStyle(
                              fontWeight: FontWeight.w600,
                              color: OwnerColors.muted,
                            ),
                          ),
                        ),
                        Text(
                          formatOwnerMoney(report, row.amount),
                          style: const TextStyle(
                            color: OwnerColors.navy,
                            fontWeight: FontWeight.w800,
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 8),
                    ClipRRect(
                      borderRadius: BorderRadius.circular(12),
                      child: TweenAnimationBuilder<double>(
                        tween: Tween<double>(begin: 0, end: progress),
                        duration:
                            MediaQuery.disableAnimationsOf(context)
                                ? Duration.zero
                                : const Duration(milliseconds: 700),
                        builder:
                            (context, value, _) => LinearProgressIndicator(
                              value: value,
                              minHeight: 9,
                              backgroundColor: const Color(0xFFEFF3FA),
                              color: row.color,
                            ),
                      ),
                    ),
                  ],
                ),
              );
            })
            .toList(growable: false),
      ),
    );
  }
}

class OwnerPaymentMix extends StatelessWidget {
  const OwnerPaymentMix({super.key, required this.report});

  final DashboardReport report;
  static const colors = <Color>[
    Color(0xFF2767E8),
    Color(0xFF26B7C9),
    Color(0xFF816BE2),
    Color(0xFF47AC87),
    Color(0xFFF0AF5C),
  ];

  @override
  Widget build(BuildContext context) {
    final payments = report.paymentMethods
        .where((item) => item.value > 0)
        .take(colors.length)
        .toList(growable: false);
    final total = payments.fold<double>(0, (sum, item) => sum + item.value);
    final chart = SizedBox(
      width: 166,
      height: 166,
      child: Stack(
        alignment: Alignment.center,
        children: <Widget>[
          TweenAnimationBuilder<double>(
            tween: Tween<double>(begin: 0, end: 1),
            duration:
                MediaQuery.disableAnimationsOf(context)
                    ? Duration.zero
                    : const Duration(milliseconds: 850),
            curve: Curves.easeOutCubic,
            builder:
                (context, progress, _) => CustomPaint(
                  size: const Size(166, 166),
                  painter: _PaymentRing(
                    values: payments.map((item) => item.value).toList(),
                    colors: colors,
                    progress: progress,
                  ),
                ),
          ),
          SizedBox(
            width: 104,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: <Widget>[
                Text(
                  'payments_total'.tr,
                  textAlign: TextAlign.center,
                  style: const TextStyle(
                    color: OwnerColors.muted,
                    fontSize: 11,
                  ),
                ),
                FittedBox(
                  fit: BoxFit.scaleDown,
                  child: Text(
                    formatOwnerMoney(report, total),
                    maxLines: 1,
                    style: const TextStyle(
                      color: OwnerColors.navy,
                      fontWeight: FontWeight.w800,
                      fontSize: 17,
                    ),
                  ),
                ),
              ],
            ),
          ),
        ],
      ),
    );
    final legend = Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: <Widget>[
        if (payments.isEmpty)
          Text('no_data'.tr)
        else
          for (var i = 0; i < payments.length; i++)
            Padding(
              padding: const EdgeInsets.only(bottom: 10),
              child: Row(
                children: <Widget>[
                  Container(
                    width: 10,
                    height: 10,
                    decoration: BoxDecoration(
                      color: colors[i],
                      shape: BoxShape.circle,
                    ),
                  ),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Text(
                      payments[i].code.replaceAll('_', ' '),
                      overflow: TextOverflow.ellipsis,
                    ),
                  ),
                  const SizedBox(width: 8),
                  Text(
                    formatOwnerMoney(report, payments[i].value),
                    style: const TextStyle(
                      fontWeight: FontWeight.w700,
                      color: OwnerColors.navy,
                    ),
                  ),
                ],
              ),
            ),
      ],
    );
    return _Panel(
      title: 'payment_methods'.tr,
      icon: Icons.donut_large_rounded,
      child: LayoutBuilder(
        builder: (context, constraints) {
          if (constraints.maxWidth >= 460) {
            return Row(
              children: <Widget>[
                chart,
                const SizedBox(width: 16),
                Expanded(child: legend),
              ],
            );
          }
          return Column(
            children: <Widget>[
              Center(child: chart),
              const SizedBox(height: 18),
              legend,
            ],
          );
        },
      ),
    );
  }
}

class _PaymentRing extends CustomPainter {
  const _PaymentRing({
    required this.values,
    required this.colors,
    required this.progress,
  });

  final List<double> values;
  final List<Color> colors;
  final double progress;

  @override
  void paint(Canvas canvas, Size size) {
    final stroke =
        Paint()
          ..style = PaintingStyle.stroke
          ..strokeWidth = 17
          ..strokeCap = StrokeCap.butt;
    final rect = Rect.fromLTWH(12, 12, size.width - 24, size.height - 24);
    stroke.color = const Color(0xFFE7F0FB);
    canvas.drawArc(rect, 0, math.pi * 2, false, stroke);

    final total = values.fold<double>(0, (sum, item) => sum + item);
    if (total <= 0) return;

    var start = -math.pi / 2;
    for (var i = 0; i < values.length; i++) {
      final sweep = values[i] / total * math.pi * 2 * progress;
      stroke.color = colors[i];
      canvas.drawArc(rect, start, sweep, false, stroke);
      start += sweep;
    }
  }

  @override
  bool shouldRepaint(covariant _PaymentRing old) =>
      old.progress != progress || old.values != values;
}

class OwnerBreakdownCard extends StatelessWidget {
  const OwnerBreakdownCard({
    super.key,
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
  Widget build(BuildContext context) => _Panel(
    title: title,
    icon: icon,
    child:
        values.isEmpty
            ? Text('no_data'.tr)
            : Column(
              children: values
                  .take(5)
                  .map(
                    (item) => Padding(
                      padding: const EdgeInsets.symmetric(vertical: 9),
                      child: Row(
                        children: <Widget>[
                          const Icon(
                            Icons.circle,
                            size: 8,
                            color: OwnerColors.royal,
                          ),
                          const SizedBox(width: 12),
                          Expanded(
                            child: Text(
                              item.code.replaceAll('_', ' '),
                              maxLines: 2,
                              overflow: TextOverflow.ellipsis,
                            ),
                          ),
                          const SizedBox(width: 10),
                          Flexible(
                            child: Text(
                              valueBuilder(item),
                              textAlign: TextAlign.end,
                              style: const TextStyle(
                                fontWeight: FontWeight.w800,
                                color: OwnerColors.navy,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ),
                  )
                  .toList(growable: false),
            ),
  );
}

class OwnerInventorySummary extends StatelessWidget {
  const OwnerInventorySummary({super.key, required this.count});

  final int count;

  @override
  Widget build(BuildContext context) => _Panel(
    title: 'inventory'.tr,
    icon: Icons.inventory_2_rounded,
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: <Widget>[
        Text(
          count.toString(),
          style: Theme.of(context).textTheme.headlineMedium,
        ),
        const SizedBox(height: 4),
        Text(
          'low_stock'.tr,
          style: const TextStyle(
            color: OwnerColors.muted,
            fontWeight: FontWeight.w600,
          ),
        ),
        const SizedBox(height: 12),
        Text('inventory_note'.tr),
      ],
    ),
  );
}

class _Panel extends StatelessWidget {
  const _Panel({required this.title, required this.icon, required this.child});

  final String title;
  final IconData icon;
  final Widget child;

  @override
  Widget build(BuildContext context) => Container(
    width: double.infinity,
    padding: const EdgeInsets.all(20),
    decoration: BoxDecoration(
      color: Colors.white,
      border: Border.all(color: OwnerColors.border),
      borderRadius: BorderRadius.circular(24),
      boxShadow: const <BoxShadow>[
        BoxShadow(
          color: Color(0x0B234E86),
          blurRadius: 24,
          offset: Offset(0, 8),
        ),
      ],
    ),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: <Widget>[
        Row(
          children: <Widget>[
            Container(
              width: 40,
              height: 40,
              decoration: BoxDecoration(
                color: const Color(0xFFEAF3FF),
                borderRadius: BorderRadius.circular(13),
              ),
              child: Icon(icon, color: OwnerColors.royal),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Text(
                title,
                style: Theme.of(context).textTheme.titleMedium?.copyWith(
                  fontWeight: FontWeight.w800,
                  color: OwnerColors.navy,
                ),
              ),
            ),
          ],
        ),
        const SizedBox(height: 18),
        child,
      ],
    ),
  );
}
