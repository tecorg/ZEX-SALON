import 'package:flutter/material.dart';
import 'package:flutter_animate/flutter_animate.dart';
import '../core/theme/zex_theme.dart';

class CheckoutSuccessDialog extends StatelessWidget {
  final String chairName;
  final double totalAmount;

  const CheckoutSuccessDialog({
    super.key,
    required this.chairName,
    required this.totalAmount,
  });

  @override
  Widget build(BuildContext context) {
    return Dialog(
      backgroundColor: ZexTheme.surface,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(28),
        side: const BorderSide(color: ZexTheme.accent, width: 2),
      ),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 28),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            // Glowing Checkmark
            Container(
              width: 72,
              height: 72,
              decoration: BoxDecoration(
                color: ZexTheme.accent.withOpacity(0.2),
                shape: BoxShape.circle,
                border: Border.all(color: ZexTheme.accent, width: 2),
                boxShadow: ZexTheme.accentGlow,
              ),
              child: const Icon(
                Icons.check_rounded,
                color: ZexTheme.amberGlow,
                size: 42,
              ),
            ).animate().scale(duration: 400.ms, curve: Curves.easeOutBack),
            const SizedBox(height: 20),

            const Text(
              'تم إرسال الفاتورة بنجاح!',
              style: TextStyle(
                color: ZexTheme.text,
                fontSize: 18,
                fontWeight: FontWeight.bold,
              ),
              textAlign: TextAlign.center,
            ),
            const SizedBox(height: 10),

            Text(
              'تمت مزامنة $chairName فورياً مع شاشة الكاشير بمبلغ ${totalAmount.toStringAsFixed(0)} ج.م.\nالعميل يمكنه الآن التوجه للدفع مباشرة.',
              style: const TextStyle(
                color: ZexTheme.textMuted,
                fontSize: 13,
                height: 1.5,
              ),
              textAlign: TextAlign.center,
            ),
            const SizedBox(height: 24),

            ElevatedButton(
              onPressed: () {
                Navigator.pop(context); // Close dialog
                Navigator.pop(context); // Return to chairs screen
              },
              style: ElevatedButton.styleFrom(
                backgroundColor: ZexTheme.accent,
                foregroundColor: ZexTheme.textDarkOnAccent,
                minimumSize: const Size.fromHeight(48),
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(24),
                ),
              ),
              child: const Text(
                'العودة لصالة الكراسي',
                style: TextStyle(fontWeight: FontWeight.bold, fontSize: 15),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
