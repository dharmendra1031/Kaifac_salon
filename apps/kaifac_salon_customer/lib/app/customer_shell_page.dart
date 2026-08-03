import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../features/booking/presentation/customer_booking_management_pages.dart';
import '../features/engagement/presentation/customer_engagement_pages.dart';
import '../features/home/presentation/customer_home_page.dart';

class CustomerShellPage extends StatefulWidget {
  const CustomerShellPage({super.key, this.pages});

  final List<Widget>? pages;

  @override
  State<CustomerShellPage> createState() => _CustomerShellPageState();
}

class _CustomerShellPageState extends State<CustomerShellPage> {
  int _selectedIndex = 0;

  @override
  Widget build(BuildContext context) {
    final pages =
        widget.pages ??
        const <Widget>[
          CustomerHomePage(),
          CustomerBookingsPage(),
          CustomerOffersPage(),
          CustomerMorePage(),
        ];

    return Scaffold(
      body: IndexedStack(index: _selectedIndex, children: pages),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _selectedIndex,
        onDestinationSelected:
            (index) => setState(() => _selectedIndex = index),
        destinations: <NavigationDestination>[
          NavigationDestination(
            icon: const _FlaticonNavIcon('nav_home.png'),
            selectedIcon: const _FlaticonNavIcon(
              'nav_home.png',
              selected: true,
            ),
            label: 'nav_home'.tr,
          ),
          NavigationDestination(
            icon: const _FlaticonNavIcon('nav_bookings.png'),
            selectedIcon: const _FlaticonNavIcon(
              'nav_bookings.png',
              selected: true,
            ),
            label: 'nav_bookings'.tr,
          ),
          NavigationDestination(
            icon: const _FlaticonNavIcon('nav_offers.png'),
            selectedIcon: const _FlaticonNavIcon(
              'nav_offers.png',
              selected: true,
            ),
            label: 'nav_offers'.tr,
          ),
          NavigationDestination(
            icon: const _FlaticonNavIcon('nav_account.png'),
            selectedIcon: const _FlaticonNavIcon(
              'nav_account.png',
              selected: true,
            ),
            label: 'profile'.tr,
          ),
        ],
      ),
    );
  }
}

class _FlaticonNavIcon extends StatelessWidget {
  const _FlaticonNavIcon(this.fileName, {this.selected = false});

  final String fileName;
  final bool selected;

  @override
  Widget build(BuildContext context) => AnimatedScale(
    scale: selected ? 1.08 : 1,
    duration: const Duration(milliseconds: 180),
    child: Image.asset(
      'assets/icons/flaticon/$fileName',
      width: selected ? 28 : 26,
      height: selected ? 28 : 26,
      filterQuality: FilterQuality.high,
      excludeFromSemantics: true,
    ),
  );
}
