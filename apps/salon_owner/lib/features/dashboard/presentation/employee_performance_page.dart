import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:salon_app_core/salon_app_core.dart';

import '../../../core/network/api_client.dart';
import '../../session/presentation/owner_session_controller.dart';

class EmployeePerformancePage extends StatefulWidget {
  const EmployeePerformancePage({super.key});

  @override
  State<EmployeePerformancePage> createState() =>
      _EmployeePerformancePageState();
}

class _EmployeePerformancePageState extends State<EmployeePerformancePage> {
  final _api = Get.find<ApiClient>();
  final _session = Get.find<OwnerSessionController>();
  late DateTimeRange _range;
  int? _branchId;
  String? _employeeKey;
  List<_EmployeeResult> _employees = [];
  String _currency = 'KWD';
  int _digits = 3;
  bool _loading = false;
  String? _error;
  int _requestId = 0;

  @override
  void initState() {
    super.initState();
    final today = DateUtils.dateOnly(DateTime.now());
    _range = DateTimeRange(
      start: today.subtract(const Duration(days: 6)),
      end: today,
    );
    _load();
  }

  static String _date(DateTime date) =>
      '${date.year.toString().padLeft(4, '0')}-${date.month.toString().padLeft(2, '0')}-${date.day.toString().padLeft(2, '0')}';

  Future<void> _load() async {
    final requestId = ++_requestId;
    setState(() {
      _loading = true;
      _error = null;
      _employees = [];
      _employeeKey = null;
    });
    try {
      final snapshot = DateTime.now().toUtc().toIso8601String();
      final rows = <_EmployeeResult>[];
      var page = 1;
      var totalCount = 0;
      var pageSize = 100;
      var currency = 'KWD';
      var digits = 3;
      do {
        final query =
            Uri(
              queryParameters: {
                'from': _date(_range.start),
                'to': _date(_range.end),
                'asOfUtc': snapshot,
                'page': '$page',
                'pageSize': '$pageSize',
                'view': 'summary',
                if (_branchId != null) 'branchId': _branchId.toString(),
              },
            ).query;
        final result = await _api.getJson(
          '/api/reports/detail/top-performing-staff?$query',
        );
        if (!mounted || requestId != _requestId) return;
        totalCount = (result['totalCount'] as num).toInt();
        pageSize = (result['pageSize'] as num).toInt();
        currency = result['currencyCode'] as String? ?? currency;
        digits = (result['currencyDecimalDigits'] as num?)?.toInt() ?? digits;
        for (final row in result['rows'] as List<dynamic>) {
          final data = row as Map<String, dynamic>;
          final dashboard = data['dashboard'] as Map<String, dynamic>?;
          if (dashboard == null) continue;
          final cells = dashboard['cells'] as List<dynamic>;
          final totals = dashboard['totals'] as List<dynamic>;
          rows.add(
            _EmployeeResult(
              key: data['key'].toString(),
              name: cells.length > 1 ? cells[1].toString() : '—',
              services:
                  totals.length > 2 ? (totals[2] as num?)?.toDouble() ?? 0 : 0,
              amount:
                  totals.length > 4 ? (totals[4] as num?)?.toDouble() ?? 0 : 0,
            ),
          );
        }
        page++;
      } while ((page - 1) * pageSize < totalCount);
      final grouped = <String, _EmployeeResult>{};
      for (final row in rows) {
        final previous = grouped[row.key];
        grouped[row.key] =
            previous == null
                ? row
                : _EmployeeResult(
                  key: row.key,
                  name: row.name,
                  services: previous.services + row.services,
                  amount: previous.amount + row.amount,
                );
      }
      if (!mounted || requestId != _requestId) return;
      setState(() {
        _employees =
            grouped.values.toList()
              ..sort((a, b) => b.services.compareTo(a.services));
        _currency = currency;
        _digits = digits;
      });
    } on ApiFailure catch (failure) {
      if (!mounted || requestId != _requestId) return;
      if (failure.statusCode == 401) {
        await _session.logout();
        return;
      }
      setState(() => _error = failure.message);
    } catch (_) {
      if (mounted && requestId == _requestId) {
        setState(() => _error = 'request_failed'.tr);
      }
    } finally {
      if (mounted && requestId == _requestId) setState(() => _loading = false);
    }
  }

  Future<void> _chooseRange() async {
    final picked = await showDateRangePicker(
      context: context,
      firstDate: DateTime.now().subtract(const Duration(days: 366)),
      lastDate: DateTime.now(),
      initialDateRange: _range,
    );
    if (picked == null || !mounted) return;
    setState(() => _range = picked);
    await _load();
  }

  String _money(double amount) =>
      '$_currency ${amount.toStringAsFixed(_digits)}';

  @override
  Widget build(BuildContext context) {
    final branches = _session.session.value?.user.branches ?? [];
    final visible =
        _employeeKey == null
            ? _employees
            : _employees
                .where((employee) => employee.key == _employeeKey)
                .toList();
    final services = visible.fold<double>(0, (sum, row) => sum + row.services);
    final amount = visible.fold<double>(0, (sum, row) => sum + row.amount);
    return Scaffold(
      appBar: AppBar(
        title: Text('employee_performance'.tr),
        actions: [
          IconButton(
            tooltip: 'refresh'.tr,
            onPressed: _loading ? null : _load,
            icon: const Icon(Icons.refresh_rounded),
          ),
        ],
      ),
      body: RefreshIndicator(
        onRefresh: _load,
        child: ListView(
          padding: const EdgeInsets.fromLTRB(16, 8, 16, 32),
          physics: const AlwaysScrollableScrollPhysics(),
          children: [
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  children: [
                    DropdownButtonFormField<int?>(
                      initialValue: _branchId,
                      isExpanded: true,
                      decoration: InputDecoration(labelText: 'branch'.tr),
                      items: [
                        DropdownMenuItem<int?>(
                          value: null,
                          child: Text('all_branches'.tr),
                        ),
                        ...branches.map(
                          (branch) => DropdownMenuItem<int?>(
                            value: branch.branchId,
                            child: Text(
                              branch.name,
                              overflow: TextOverflow.ellipsis,
                            ),
                          ),
                        ),
                      ],
                      onChanged:
                          _loading
                              ? null
                              : (value) {
                                setState(() => _branchId = value);
                                _load();
                              },
                    ),
                    const SizedBox(height: 12),
                    SizedBox(
                      width: double.infinity,
                      child: OutlinedButton.icon(
                        onPressed: _chooseRange,
                        icon: const Icon(Icons.date_range_rounded),
                        label: Text(
                          '${formatDisplayDate(_range.start)}  –  ${formatDisplayDate(_range.end)}',
                        ),
                      ),
                    ),
                    if (_employees.isNotEmpty) ...[
                      const SizedBox(height: 12),
                      DropdownButtonFormField<String?>(
                        initialValue: _employeeKey,
                        isExpanded: true,
                        decoration: InputDecoration(labelText: 'employee'.tr),
                        items: [
                          DropdownMenuItem<String?>(
                            value: null,
                            child: Text('all_employees'.tr),
                          ),
                          ..._employees.map(
                            (item) => DropdownMenuItem<String?>(
                              value: item.key,
                              child: Text(
                                item.name,
                                overflow: TextOverflow.ellipsis,
                              ),
                            ),
                          ),
                        ],
                        onChanged:
                            (value) => setState(() => _employeeKey = value),
                      ),
                    ],
                  ],
                ),
              ),
            ),
            if (_loading)
              const Padding(
                padding: EdgeInsets.all(32),
                child: Center(child: CircularProgressIndicator()),
              ),
            if (_error != null)
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    children: [
                      Text(_error!),
                      TextButton(onPressed: _load, child: Text('retry'.tr)),
                    ],
                  ),
                ),
              ),
            if (!_loading && _error == null) ...[
              const SizedBox(height: 12),
              Row(
                children: [
                  Expanded(
                    child: _SummaryCard(
                      label: 'total_services'.tr,
                      value: services.toStringAsFixed(0),
                    ),
                  ),
                  const SizedBox(width: 10),
                  Expanded(
                    child: _SummaryCard(
                      label: 'service_amount'.tr,
                      value: _money(amount),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 12),
              if (visible.isEmpty)
                Card(
                  child: Padding(
                    padding: const EdgeInsets.all(24),
                    child: Center(child: Text('no_data'.tr)),
                  ),
                ),
              ...visible.asMap().entries.map(
                (entry) => Padding(
                  padding: const EdgeInsets.only(bottom: 12),
                  child: Card(
                    margin: EdgeInsets.zero,
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Row(
                            children: [
                              CircleAvatar(
                                radius: 16,
                                child: Text('${entry.key + 1}'),
                              ),
                              const SizedBox(width: 10),
                              Expanded(
                                child: Text(
                                  entry.value.name,
                                  style:
                                      Theme.of(context).textTheme.titleMedium,
                                ),
                              ),
                            ],
                          ),
                          const SizedBox(height: 8),
                          Row(
                            children: [
                              Expanded(
                                child: Text(
                                  '${'total_services'.tr}: ${entry.value.services.toStringAsFixed(0)}',
                                ),
                              ),
                              const SizedBox(width: 8),
                              Flexible(
                                child: Text(
                                  _money(entry.value.amount),
                                  textAlign: TextAlign.end,
                                  style: const TextStyle(
                                    fontWeight: FontWeight.w700,
                                  ),
                                ),
                              ),
                            ],
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}

class _EmployeeResult {
  const _EmployeeResult({
    required this.key,
    required this.name,
    required this.services,
    required this.amount,
  });
  final String key;
  final String name;
  final double services;
  final double amount;
}

class _SummaryCard extends StatelessWidget {
  const _SummaryCard({required this.label, required this.value});
  final String label;
  final String value;

  @override
  Widget build(BuildContext context) => Card(
    child: Padding(
      padding: const EdgeInsets.all(14),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(label, style: Theme.of(context).textTheme.bodySmall),
          const SizedBox(height: 8),
          FittedBox(
            fit: BoxFit.scaleDown,
            alignment: Alignment.centerLeft,
            child: Text(value, style: Theme.of(context).textTheme.titleLarge),
          ),
        ],
      ),
    ),
  );
}
