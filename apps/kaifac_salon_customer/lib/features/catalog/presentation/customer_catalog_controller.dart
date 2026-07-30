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

  @override
  void onInit() {
    super.onInit();
    load();
  }

  Future<void> load({String? branchId}) async {
    if (isLoading.value) return;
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
