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

class CustomerLoadingState extends StatelessWidget {
  const CustomerLoadingState({
    this.label = 'Loading your information…',
    super.key,
  });

  final String label;

  @override
  Widget build(BuildContext context) => Semantics(
    liveRegion: true,
    label: label,
    child: Padding(
      padding: const EdgeInsets.symmetric(vertical: 48),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: <Widget>[
          const SizedBox(
            width: 28,
            height: 28,
            child: CircularProgressIndicator(strokeWidth: 2.5),
          ),
          const SizedBox(height: 16),
          Text(
            label,
            textAlign: TextAlign.center,
            style: Theme.of(context).textTheme.bodyMedium?.copyWith(
              color: CustomerColors.textMuted,
            ),
          ),
        ],
      ),
    ),
  );
}

class CustomerEmptyState extends StatelessWidget {
  const CustomerEmptyState({
    required this.icon,
    required this.title,
    required this.message,
    this.actionLabel,
    this.onAction,
    super.key,
  });

  final IconData icon;
  final String title;
  final String message;
  final String? actionLabel;
  final VoidCallback? onAction;

  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 40),
    child: Column(
      mainAxisSize: MainAxisSize.min,
      children: <Widget>[
        Container(
          width: 72,
          height: 72,
          decoration: const BoxDecoration(
            color: CustomerColors.cream,
            shape: BoxShape.circle,
          ),
          child: Icon(icon, size: 32, color: CustomerColors.coffee),
        ),
        const SizedBox(height: 20),
        Text(
          title,
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.titleLarge,
        ),
        const SizedBox(height: 8),
        Text(
          message,
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.bodyMedium?.copyWith(
            color: CustomerColors.textMuted,
          ),
        ),
        if (actionLabel != null && onAction != null) ...<Widget>[
          const SizedBox(height: 20),
          FilledButton.icon(
            onPressed: onAction,
            icon: const Icon(Icons.arrow_forward_rounded, size: 18),
            label: Text(actionLabel!),
          ),
        ],
      ],
    ),
  );
}

class CustomerErrorState extends StatelessWidget {
  const CustomerErrorState({
    required this.title,
    required this.message,
    required this.onRetry,
    this.retryLabel = 'Try again',
    super.key,
  });

  final String title;
  final String message;
  final VoidCallback onRetry;
  final String retryLabel;

  @override
  Widget build(BuildContext context) => Semantics(
    liveRegion: true,
    child: Padding(
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 40),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: <Widget>[
          Container(
            width: 72,
            height: 72,
            decoration: const BoxDecoration(
              color: Color(0xFFFFE9E7),
              shape: BoxShape.circle,
            ),
            child: const Icon(
              Icons.cloud_off_outlined,
              size: 32,
              color: CustomerColors.error,
            ),
          ),
          const SizedBox(height: 20),
          Text(
            title,
            textAlign: TextAlign.center,
            style: Theme.of(context).textTheme.titleLarge,
          ),
          const SizedBox(height: 8),
          Text(
            message,
            textAlign: TextAlign.center,
            style: Theme.of(context).textTheme.bodyMedium?.copyWith(
              color: CustomerColors.textMuted,
            ),
          ),
          const SizedBox(height: 20),
          FilledButton.icon(
            onPressed: onRetry,
            icon: const Icon(Icons.refresh_rounded, size: 18),
            label: Text(retryLabel),
          ),
        ],
      ),
    ),
  );
}
