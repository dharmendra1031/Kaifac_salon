import 'dart:async';

import 'package:flutter_test/flutter_test.dart';
import 'package:salon_owner/features/dashboard/data/owner_dashboard_repository.dart';
import 'package:salon_owner/features/dashboard/domain/owner_dashboard_report.dart';
import 'package:salon_owner/features/dashboard/presentation/owner_dashboard_controller.dart';
import 'package:salon_owner/features/session/presentation/owner_session_controller.dart';

class _Repository extends Fake implements OwnerDashboardRepository {
  final requests = <Completer<DashboardReport>>[];

  @override
  Future<DashboardReport> load(DateTime from, DateTime to) {
    final request = Completer<DashboardReport>();
    requests.add(request);
    return request.future;
  }
}

class _Session extends Fake implements OwnerSessionController {}

DashboardReport _report(DateTime from, DateTime to) =>
    DashboardReport.fromJson({
      'branchName': 'Main',
      'from': from.toIso8601String(),
      'to': to.toIso8601String(),
    });

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  test('latest range wins and pending range is deduplicated', () async {
    final repository = _Repository();
    final controller = OwnerDashboardController(repository, _Session());
    controller.onInit();
    addTearDown(controller.onClose);
    expect(repository.requests, hasLength(1));

    final from = DateTime(2026, 10, 1);
    final to = DateTime(2026, 10, 3);
    final latest = controller.setRange(from, to);
    expect(repository.requests, hasLength(2));
    await controller.setRange(from, to);
    expect(repository.requests, hasLength(2));

    repository.requests[1].complete(_report(from, to));
    await latest;
    expect(controller.report.value?.from, from);
    expect(controller.isLoading.value, isFalse);

    repository.requests[0].complete(_report(to, to));
    await Future<void>.delayed(Duration.zero);
    expect(controller.report.value?.from, from);
    expect(controller.isLoading.value, isFalse);
  });
}
