import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../features/booking/presentation/customer_booking_management_pages.dart';
import '../features/engagement/presentation/customer_engagement_pages.dart';
import '../features/home/presentation/customer_home_page.dart';
import 'customer_navigation_controller.dart';
import 'customer_theme.dart';

class CustomerShellPage extends StatelessWidget {
  const CustomerShellPage({super.key, this.pages});

  final List<Widget>? pages;

  @override
  Widget build(BuildContext context) {
    final navigation =
        Get.isRegistered<CustomerNavigationController>()
            ? Get.find<CustomerNavigationController>()
            : Get.put(CustomerNavigationController());
    final shellPages =
        pages ??
        const <Widget>[
          CustomerHomePage(),
          CustomerBookingsPage(),
          CustomerOffersPage(),
          CustomerMorePage(),
        ];

    return Obx(
      () => Scaffold(
        body: IndexedStack(
          index: navigation.selectedIndex.value,
          children: shellPages,
        ),
        bottomNavigationBar: _PremiumBottomNavigation(
          selectedIndex: navigation.selectedIndex.value,
          onDestinationSelected: navigation.select,
        ),
      ),
    );
  }
}

class _PremiumBottomNavigation extends StatelessWidget {
  const _PremiumBottomNavigation({
    required this.selectedIndex,
    required this.onDestinationSelected,
  });

  final int selectedIndex;
  final ValueChanged<int> onDestinationSelected;

  static const _icons = <IconData>[
    Icons.home_rounded,
    Icons.calendar_month_rounded,
    Icons.local_offer_rounded,
    Icons.person_outline_rounded,
  ];

  @override
  Widget build(BuildContext context) {
    final labels = <String>[
      'nav_home'.tr,
      'nav_bookings'.tr,
      'nav_offers'.tr,
      'profile'.tr,
    ];
    return SafeArea(
      top: false,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(10, 3, 10, 8),
        child: Container(
          height: 64,
          padding: const EdgeInsets.symmetric(horizontal: 7, vertical: 5),
          decoration: BoxDecoration(
            color: Colors.white,
            borderRadius: BorderRadius.circular(22),
            border: Border.all(color: const Color(0xFFE3DED8)),
            boxShadow: const <BoxShadow>[
              BoxShadow(
                color: Color(0x1A000000),
                blurRadius: 18,
                offset: Offset(0, 8),
              ),
            ],
          ),
          child: Row(
            children: List<Widget>.generate(
              labels.length,
              (index) => Expanded(
                child: _PremiumNavItem(
                  icon: _icons[index],
                  label: labels[index],
                  selected: selectedIndex == index,
                  onTap: () => onDestinationSelected(index),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _PremiumNavItem extends StatelessWidget {
  const _PremiumNavItem({
    required this.icon,
    required this.label,
    required this.selected,
    required this.onTap,
  });

  final IconData icon;
  final String label;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => InkWell(
    onTap: onTap,
    borderRadius: BorderRadius.circular(16),
    child: AnimatedContainer(
      duration: const Duration(milliseconds: 200),
      curve: Curves.easeOutCubic,
      padding: const EdgeInsets.symmetric(horizontal: 4, vertical: 4),
      decoration: BoxDecoration(
        color: selected ? CustomerColors.cream : Colors.transparent,
        borderRadius: BorderRadius.circular(16),
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: <Widget>[
          Icon(
            icon,
            size: 22,
            color: selected ? CustomerColors.coffee : CustomerColors.textMuted,
          ),
          const SizedBox(height: 2),
          FittedBox(
            fit: BoxFit.scaleDown,
            child: Text(
              label,
              maxLines: 1,
              style: TextStyle(
                color:
                    selected
                        ? CustomerColors.espresso
                        : CustomerColors.textMuted,
                fontSize: 10.5,
                fontWeight: selected ? FontWeight.w800 : FontWeight.w600,
              ),
            ),
          ),
        ],
      ),
    ),
  );
}
