import 'package:get/get.dart';

class CustomerNavigationController extends GetxController {
  static const int homeIndex = 0;
  static const int bookingsIndex = 1;
  static const int offersIndex = 2;
  static const int profileIndex = 3;

  final selectedIndex = homeIndex.obs;

  void select(int index) {
    if (index < homeIndex || index > profileIndex) return;
    selectedIndex.value = index;
  }

  void showBookings() => select(bookingsIndex);
}
