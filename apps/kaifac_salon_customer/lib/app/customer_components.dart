import 'package:flutter/material.dart';

import 'customer_theme.dart';

class CustomerSectionHeader extends StatelessWidget {
  const CustomerSectionHeader({
    required this.title,
    this.subtitle,
    this.action,
    super.key,
  });

  final String title;
  final String? subtitle;
  final Widget? action;

  @override
  Widget build(BuildContext context) => Row(
    crossAxisAlignment: CrossAxisAlignment.start,
    children: <Widget>[
      Expanded(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: <Widget>[
            Text(title, style: Theme.of(context).textTheme.titleLarge),
            if (subtitle case final value?) ...<Widget>[
              const SizedBox(height: 4),
              Text(
                value,
                style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                  color: CustomerColors.textMuted,
                ),
              ),
            ],
          ],
        ),
      ),
      if (action != null) action!,
    ],
  );
}

class CustomerInitialsAvatar extends StatelessWidget {
  const CustomerInitialsAvatar({
    required this.label,
    this.size = 48,
    super.key,
  });

  final String label;
  final double size;

  @override
  Widget build(BuildContext context) {
    final words = label.trim().split(RegExp(r'\s+'));
    final initials =
        words
            .where((word) => word.isNotEmpty)
            .take(2)
            .map((word) => word.characters.first.toUpperCase())
            .join();
    return Container(
      width: size,
      height: size,
      alignment: Alignment.center,
      decoration: const BoxDecoration(
        color: Color(0xFFC9D8FF),
        shape: BoxShape.circle,
      ),
      child: Text(
        initials.isEmpty ? 'K' : initials,
        style: Theme.of(
          context,
        ).textTheme.labelLarge?.copyWith(color: CustomerColors.coffee),
      ),
    );
  }
}

class CustomerStatusChip extends StatelessWidget {
  const CustomerStatusChip({
    required this.label,
    required this.tone,
    super.key,
  });

  final String label;
  final CustomerStatusTone tone;

  @override
  Widget build(BuildContext context) {
    final (background, foreground) = switch (tone) {
      CustomerStatusTone.active => (
        const Color(0xFFE5F3EA),
        CustomerColors.success,
      ),
      CustomerStatusTone.error => (
        const Color(0xFFF9E4E5),
        CustomerColors.error,
      ),
      CustomerStatusTone.pending => (
        const Color(0xFFFFF0CF),
        const Color(0xFF8A621B),
      ),
    };
    return DecoratedBox(
      decoration: BoxDecoration(
        color: background,
        borderRadius: BorderRadius.circular(999),
      ),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 7),
        child: Text(
          label,
          style: Theme.of(
            context,
          ).textTheme.labelMedium?.copyWith(color: foreground),
        ),
      ),
    );
  }
}

enum CustomerStatusTone { active, error, pending }
