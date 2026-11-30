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

  int _requestVersion = 0;

  Future<void> load({bool replacePending = false}) async {
    if (isLoading.value && !replacePending) return;
    final requestVersion = ++_requestVersion;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final nextReport = await _repository.load(from.value, to.value);
      if (requestVersion == _requestVersion) report.value = nextReport;
    } on ApiFailure catch (failure) {
      if (requestVersion != _requestVersion) return;
      if (failure.statusCode == 401) {
        await _session.logout();
        return;
      }
      errorMessage.value = failure.message.tr;
    } catch (_) {
      if (requestVersion == _requestVersion) {
        errorMessage.value = 'request_failed'.tr;
      }
    } finally {
      if (requestVersion == _requestVersion) isLoading.value = false;
    }
  }

  Future<void> setRange(DateTime nextFrom, DateTime nextTo) async {
    if (nextFrom.isAfter(nextTo)) return;
    final normalizedFrom = DateUtils.dateOnly(nextFrom);
    final normalizedTo = DateUtils.dateOnly(nextTo);
    if (normalizedFrom == from.value && normalizedTo == to.value) {
      await load();
      return;
    }
    from.value = normalizedFrom;
    to.value = normalizedTo;
    report.value = null;
    await load(replacePending: true);
  }

  Future<void> switchBranch(int branchId) async {
    if (!await _session.switchBranch(branchId)) return;
    _requestVersion++;
    report.value = null;
    isLoading.value = false;
    await load();
  }

  @override
  void onClose() {
    _requestVersion++;
    super.onClose();
  }
}
