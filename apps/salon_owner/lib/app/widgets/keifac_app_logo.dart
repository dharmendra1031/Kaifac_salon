import 'package:flutter/material.dart';

class KeifacAppLogo extends StatelessWidget {
  const KeifacAppLogo({super.key, this.height = 48});

  final double height;

  @override
  Widget build(BuildContext context) {
    return ClipRRect(
      borderRadius: BorderRadius.circular(height / 2),
      child: Image.asset(
        'assets/branding/keifac_logo.jpg',
        height: height,
        fit: BoxFit.contain,
        semanticLabel: 'Keifac',
      ),
    );
  }
}
