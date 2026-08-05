import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../data/customer_preference_repository.dart';
import '../domain/customer_preference_models.dart';

class CustomerPreferenceController extends GetxController {
  CustomerPreferenceController(this._repository);

  final CustomerPreferenceRepository _repository;
  final favourites = <CustomerFavourite>[].obs;
  final serviceFavourites = <CustomerFavourite>[].obs;
  final employeeFavourites = <CustomerFavourite>[].obs;
  final isLoading = false.obs;
  final errorMessage = RxnString();
  int _generation = 0;

  Future<void> load(String type) async {
    final generation = _generation;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final loaded = await _repository.loadFavourites(type);
      if (generation != _generation) return;
      favourites.assignAll(loaded);
      if (type.toUpperCase() == 'SERVICE') {
        serviceFavourites.assignAll(loaded);
      } else if (type.toUpperCase() == 'EMPLOYEE') {
        employeeFavourites.assignAll(loaded);
      }
    } on ApiFailure catch (failure) {
      if (generation == _generation) errorMessage.value = failure.message;
    } finally {
      if (generation == _generation) isLoading.value = false;
    }
  }

  Future<bool> remove(CustomerFavourite favourite) async {
    var succeeded = true;
    await _run(() async {
      await _repository.removeFavourite(favourite);
      favourites.removeWhere((item) => item.id == favourite.id);
      serviceFavourites.removeWhere((item) => item.id == favourite.id);
      employeeFavourites.removeWhere((item) => item.id == favourite.id);
    }, onFailure: () => succeeded = false);
    return succeeded;
  }

  Future<bool> submitReview(
    String appointmentId,
    int rating,
    String? comment,
  ) async {
    var succeeded = true;
    await _run(() async {
      await _repository.submitReview(
        appointmentId: appointmentId,
        rating: rating,
        comment: comment,
      );
    }, onFailure: () => succeeded = false);
    return succeeded;
  }

  Future<void> _run(
    Future<void> Function() action, {
    void Function()? onFailure,
  }) async {
    final generation = _generation;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      await action();
    } on ApiFailure catch (failure) {
      if (generation == _generation) errorMessage.value = failure.message;
      onFailure?.call();
    } finally {
      if (generation == _generation) isLoading.value = false;
    }
  }

  void clear() {
    _generation += 1;
    favourites.clear();
    serviceFavourites.clear();
    employeeFavourites.clear();
    isLoading.value = false;
    errorMessage.value = null;
  }
}
