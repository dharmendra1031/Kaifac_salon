import 'dart:async';

import 'package:get/get.dart';

import '../../../app/customer_branding_controller.dart';
import '../../catalog/presentation/customer_catalog_controller.dart';
import '../../session/presentation/customer_session_controller.dart';

enum CustomerStartupStatus { loading, ready, failed }

class CustomerStartupController extends GetxController {
  CustomerStartupController({
    required CustomerSessionController session,
    required CustomerCatalogController catalog,
    required CustomerBrandingController branding,
    this.minimumSplashDuration = const Duration(milliseconds: 900),
  }) : _session = session,
       _catalog = catalog,
       _branding = branding;

  final CustomerSessionController _session;
  final CustomerCatalogController _catalog;
  final CustomerBrandingController _branding;
  final Duration minimumSplashDuration;

  final status = CustomerStartupStatus.loading.obs;
  final failureMessage = RxnString();
  Future<void>? _pendingInitialization;

  @override
  void onInit() {
    super.onInit();
    unawaited(initialize());
  }

  Future<void> retry() => initialize();

  Future<void> initialize() {
    final pending = _pendingInitialization;
    if (pending != null) return pending;
    final operation = _initialize();
    _pendingInitialization = operation;
    return operation.whenComplete(() => _pendingInitialization = null);
  }

  Future<void> _initialize() async {
    status.value = CustomerStartupStatus.loading;
    failureMessage.value = null;
    final minimumDuration = Future<void>.delayed(minimumSplashDuration);

    final brandingLoaded = await _branding.load();
    if (!brandingLoaded) {
      failureMessage.value = _branding.errorMessage.value ?? 'Unable to load salon branding.';
      await minimumDuration;
      status.value = CustomerStartupStatus.failed;
      return;
    }

    await _catalog.load();
    final catalog = _catalog.catalog.value;
    if (catalog == null) {
      failureMessage.value = _catalog.errorMessage.value ?? 'Unable to load salon services.';
      await minimumDuration;
      status.value = CustomerStartupStatus.failed;
      return;
    }

    if (!catalog.hasRequiredAppSettings) {
      failureMessage.value = 'Salon app settings are incomplete. Please contact the salon administrator.';
      await minimumDuration;
      status.value = CustomerStartupStatus.failed;
      return;
    }

    await _session.initialize();
    await minimumDuration;
    status.value = CustomerStartupStatus.ready;
  }
}
