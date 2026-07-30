import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../../session/presentation/owner_session_controller.dart';
import '../data/owner_dashboard_repository.dart';
import '../domain/owner_dashboard_report.dart';

class OwnerDashboardController extends GetxController {
  OwnerDashboardController(this._repository, this._session);
  final OwnerDashboardRepository _repository;
  final OwnerSessionController _session;

  final Rxn<DashboardReport> report = Rxn<DashboardReport>();
  final RxBool isLoading = false.obs;
  final RxnString errorMessage = RxnString();
  late final Rx<DateTime> from;
  late final Rx<DateTime> to;

  @override
  void onInit() {
    super.onInit();
    final today = DateUtils.dateOnly(DateTime.now());
    to = today.obs;
    from = today.subtract(const Duration(days: 6)).obs;
    load();
  }

  Future<void> load() async {
    if (isLoading.value) return;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      report.value = await _repository.load(from.value, to.value);
    } on ApiFailure catch (failure) {
      if (failure.statusCode == 401) {
        await _session.logout();
        return;
      }
      errorMessage.value = failure.message.tr;
    } catch (_) {
      errorMessage.value = 'request_failed'.tr;
    } finally {
      isLoading.value = false;
    }
  }

  Future<void> setRange(DateTime nextFrom, DateTime nextTo) async {
    if (nextFrom.isAfter(nextTo)) return;
    from.value = DateUtils.dateOnly(nextFrom);
    to.value = DateUtils.dateOnly(nextTo);
    await load();
  }

  Future<void> switchBranch(String branchId) async {
    if (await _session.switchBranch(branchId)) await load();
  }
}
