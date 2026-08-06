import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/customer_components.dart';
import '../../../app/customer_theme.dart';
import '../../booking/presentation/customer_booking_flow_pages.dart';
import '../domain/customer_catalog.dart';

class CustomerServiceDetailsPage extends StatelessWidget {
  const CustomerServiceDetailsPage({
    required this.service,
    required this.catalog,
    super.key,
  });

  final CustomerCatalogService service;
  final CustomerCatalog catalog;

  @override
  Widget build(BuildContext context) {
    final isArabic = Get.locale?.languageCode == 'ar';
    final name =
        isArabic && service.nameArabic.isNotEmpty
            ? service.nameArabic
            : service.nameEnglish;
    final description =
        isArabic ? service.descriptionArabic : service.descriptionEnglish;
    final price = service.price.toStringAsFixed(catalog.currencyDecimalDigits);
    final branch =
        catalog.branches
            .where((item) => item.id == catalog.selectedBranchId)
            .firstOrNull;

    return Scaffold(
      appBar: AppBar(title: Text('service_details'.tr)),
      body: SafeArea(
        bottom: false,
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
          children: <Widget>[
            _ServiceArtwork(service: service, serviceName: name),
            const SizedBox(height: 24),
            Text(name, style: Theme.of(context).textTheme.headlineSmall),
            const SizedBox(height: 8),
            Text(
              'service_details_subtitle'.tr,
              style: Theme.of(
                context,
              ).textTheme.bodyMedium?.copyWith(color: CustomerColors.textMuted),
            ),
            const SizedBox(height: 24),
            CustomerSectionHeader(title: 'about_service'.tr),
            const SizedBox(height: 10),
            Text(
              description?.trim().isNotEmpty == true
                  ? description!.trim()
                  : 'service_description_fallback'.tr,
              style: Theme.of(context).textTheme.bodyLarge,
            ),
            const SizedBox(height: 24),
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Row(
                  children: <Widget>[
                    const Icon(
                      Icons.schedule_rounded,
                      color: CustomerColors.coffee,
                    ),
                    const SizedBox(width: 14),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: <Widget>[
                          Text(
                            '${service.durationMinutes} ${'minutes'.tr}',
                            style: Theme.of(context).textTheme.bodyMedium
                                ?.copyWith(color: CustomerColors.textMuted),
                          ),
                          const SizedBox(height: 4),
                          Text(
                            '${catalog.currencySymbol} $price',
                            style: Theme.of(context).textTheme.titleMedium,
                          ),
                        ],
                      ),
                    ),
                    Text(
                      'Price includes the listed service',
                      textAlign: TextAlign.end,
                      style: Theme.of(context).textTheme.bodySmall?.copyWith(
                        color: CustomerColors.textMuted,
                      ),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),
            _ServiceInfoCard(
              icon: Icons.location_on_outlined,
              title: branch?.name ?? catalog.salonName,
              message: 'Your appointment will be booked at this branch.',
            ),
            const SizedBox(height: 10),
            const _ServiceInfoCard(
              icon: Icons.check_circle_outline_rounded,
              title: 'What to expect',
              message:
                  'A dedicated consultation, professional service and after-care guidance are included.',
            ),
            const SizedBox(height: 10),
            const _ServiceInfoCard(
              icon: Icons.event_available_outlined,
              title: 'Flexible booking',
              message:
                  'Available professionals and times are shown in the next steps. Cancellation terms are shown before confirmation.',
            ),
          ],
        ),
      ),
      bottomNavigationBar: Container(
        padding: const EdgeInsets.fromLTRB(20, 12, 20, 16),
        decoration: const BoxDecoration(
          color: CustomerColors.surface,
          border: Border(top: BorderSide(color: CustomerColors.border)),
        ),
        child: SafeArea(
          top: false,
          child: SizedBox(
            width: double.infinity,
            child: FilledButton(
              onPressed:
                  () => Get.to<void>(
                    () => CustomerStaffSelectionPage(
                      service: service,
                      catalog: catalog,
                    ),
                  ),
              child: const Text('Book this service'),
            ),
          ),
        ),
      ),
    );
  }
}

class _ServiceArtwork extends StatelessWidget {
  const _ServiceArtwork({required this.service, required this.serviceName});

  final CustomerCatalogService service;
  final String serviceName;

  @override
  Widget build(BuildContext context) => ClipRRect(
    borderRadius: BorderRadius.circular(20),
    child: AspectRatio(
      aspectRatio: 16 / 10,
      child:
          service.imageUrl?.isNotEmpty == true
              ? Image.network(
                service.imageUrl!,
                fit: BoxFit.cover,
                errorBuilder:
                    (_, _, _) => _ArtworkFallback(serviceName: serviceName),
              )
              : _ArtworkFallback(serviceName: serviceName),
    ),
  );
}

class _ArtworkFallback extends StatelessWidget {
  const _ArtworkFallback({required this.serviceName});

  final String serviceName;

  @override
  Widget build(BuildContext context) => DecoratedBox(
    decoration: const BoxDecoration(
      gradient: LinearGradient(
        begin: Alignment.topLeft,
        end: Alignment.bottomRight,
        colors: <Color>[Color(0xFF102C65), Color(0xFF2962FF)],
      ),
    ),
    child: Stack(
      fit: StackFit.expand,
      children: <Widget>[
        PositionedDirectional(
          top: -46,
          end: -34,
          child: Container(
            width: 168,
            height: 168,
            decoration: BoxDecoration(
              shape: BoxShape.circle,
              border: Border.all(color: const Color(0x26FFFFFF), width: 24),
            ),
          ),
        ),
        PositionedDirectional(
          bottom: -58,
          start: 56,
          child: Container(
            width: 156,
            height: 156,
            decoration: const BoxDecoration(
              shape: BoxShape.circle,
              color: Color(0x1494B0FF),
            ),
          ),
        ),
        Padding(
          padding: const EdgeInsets.all(24),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: <Widget>[
              Container(
                width: 64,
                height: 64,
                decoration: BoxDecoration(
                  color: const Color(0x24FFFFFF),
                  borderRadius: BorderRadius.circular(20),
                  border: Border.all(color: const Color(0x35FFFFFF)),
                ),
                child: Padding(
                  padding: const EdgeInsets.all(10),
                  child: Image.asset(
                    'assets/icons/flaticon/salon.png',
                    filterQuality: FilterQuality.high,
                    excludeFromSemantics: true,
                  ),
                ),
              ),
              const SizedBox(height: 16),
              Text(
                serviceName,
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
                textAlign: TextAlign.center,
                style: Theme.of(
                  context,
                ).textTheme.titleLarge?.copyWith(color: Colors.white),
              ),
              const SizedBox(height: 5),
              Text(
                'app_title'.tr.toUpperCase(),
                style: Theme.of(context).textTheme.labelMedium?.copyWith(
                  color: const Color(0xFFDCE6FF),
                  letterSpacing: 1.1,
                ),
              ),
            ],
          ),
        ),
      ],
    ),
  );
}

class _ServiceInfoCard extends StatelessWidget {
  const _ServiceInfoCard({
    required this.icon,
    required this.title,
    required this.message,
  });

  final IconData icon;
  final String title;
  final String message;

  @override
  Widget build(BuildContext context) => Card(
    child: Padding(
      padding: const EdgeInsets.all(16),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: <Widget>[
          Icon(icon, color: CustomerColors.coffee),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: <Widget>[
                Text(title, style: Theme.of(context).textTheme.titleMedium),
                const SizedBox(height: 4),
                Text(
                  message,
                  style: Theme.of(context).textTheme.bodySmall?.copyWith(
                    color: CustomerColors.textMuted,
                  ),
                ),
              ],
            ),
          ),
        ],
      ),
    ),
  );
}
