import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../data/customer_catalog_repository.dart';
import '../domain/customer_catalog.dart';

class CustomerCatalogController extends GetxController {
  CustomerCatalogController(this._repository);

  final CustomerCatalogRepository _repository;
  final Rxn<CustomerCatalog> catalog = Rxn<CustomerCatalog>();
  final RxBool isLoading = false.obs;
  final RxnString errorMessage = RxnString();
  Future<void>? _pendingLoad;

  Future<void> load({String? branchId}) {
    final pending = _pendingLoad;
    if (pending != null) return pending;
    final operation = _load(branchId: branchId);
    _pendingLoad = operation;
    return operation.whenComplete(() => _pendingLoad = null);
  }

  Future<void> _load({String? branchId}) async {
    isLoading.value = true;
    errorMessage.value = null;
    try {
      catalog.value = await _repository.load(branchId: branchId);
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message.tr;
    } catch (_) {
      errorMessage.value = 'request_failed'.tr;
    } finally {
      isLoading.value = false;
    }
  }
}
