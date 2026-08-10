abstract interface class CustomerSessionRepository {
  Future<CustomerSignupOptions> loadSignupOptions(String salonCode);

  Future<CustomerSignupOtpChallenge> requestSignupOtp(
    String salonCode,
    String mobile,
  );

  Future<String> verifySignupOtp(String challengeId, String code);

  Future<void> completeMobileSignup(CustomerMobileSignupDraft draft);

  Future<String?> restoreAccessToken();

  Future<void> validateCurrentSession();

  Future<void> saveAccessToken(String accessToken);

  Future<void> signIn(String login, String password);

  Future<void> activate(String activationCode, String password);

  Future<void> clearSession();
}

class CustomerSignupOptions {
  const CustomerSignupOptions({required this.mobileOtpEnabled, required this.activationCodeEnabled});
  final bool mobileOtpEnabled;
  final bool activationCodeEnabled;
}

class CustomerSignupOtpChallenge {
  const CustomerSignupOtpChallenge({
    required this.challengeId,
    required this.expiresAtUtc,
    required this.resendAvailableAtUtc,
    this.testCode,
  });
  final String challengeId;
  final DateTime expiresAtUtc;
  final DateTime resendAvailableAtUtc;
  final String? testCode;
}

class CustomerMobileSignupDraft {
  const CustomerMobileSignupDraft({
    required this.challengeId,
    required this.registrationToken,
    required this.password,
    this.fullName,
    this.whatsApp,
    this.email,
    this.gender,
    this.dateOfBirth,
  });
  final String challengeId;
  final String registrationToken;
  final String password;
  final String? fullName;
  final String? whatsApp;
  final String? email;
  final String? gender;
  final DateTime? dateOfBirth;
}
