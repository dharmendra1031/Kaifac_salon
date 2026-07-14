import 'package:get/get.dart';

class CustomerTranslations extends Translations {
  @override
  Map<String, Map<String, String>> get keys => <String, Map<String, String>>{
    'en': <String, String>{
      'app_title': 'Keifac Salon',
      'welcome': 'Welcome to Keifac Salon',
      'foundation_ready': 'Customer mobile foundation is ready.',
      'browse_services': 'Browse services',
      'book_appointment': 'Book appointment',
      'my_benefits': 'Loyalty, memberships and packages',
      'notifications': 'Notifications',
      'coming_after_api': 'This feature will activate when its secured API is available.',
      'language': 'Language',
      'english': 'English',
      'arabic': 'Arabic',
    },
    'ar': <String, String>{
      'app_title': 'صالون كيفاك',
      'welcome': 'مرحباً بكم في صالون كيفاك',
      'foundation_ready': 'تم تجهيز أساس تطبيق العملاء.',
      'browse_services': 'تصفح الخدمات',
      'book_appointment': 'حجز موعد',
      'my_benefits': 'الولاء والعضويات والباقات',
      'notifications': 'الإشعارات',
      'coming_after_api': 'سيتم تفعيل هذه الميزة عند توفر واجهة API الآمنة.',
      'language': 'اللغة',
      'english': 'الإنجليزية',
      'arabic': 'العربية',
    },
  };
}
