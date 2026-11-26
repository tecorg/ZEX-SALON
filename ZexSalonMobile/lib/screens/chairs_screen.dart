import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:flutter_animate/flutter_animate.dart';
import '../core/theme/zex_theme.dart';
import '../models/chair_model.dart';
import '../models/employee_model.dart';
import '../providers/salon_provider.dart';
import 'catalog_screen.dart';
import 'connection_screen.dart';

class ChairsScreen extends StatelessWidget {
  const ChairsScreen({super.key});

  @override
  Widget build(BuildContext context) {
    final provider = context.watch<SalonProvider>();

    return Scaffold(
      backgroundColor: ZexTheme.background,
      appBar: AppBar(
        title: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
              decoration: BoxDecoration(
                color: ZexTheme.accent,
                borderRadius: BorderRadius.circular(8),
              ),
              child: const Text(
                'ZEX',
                style: TextStyle(
                  color: ZexTheme.textDarkOnAccent,
                  fontWeight: FontWeight.bold,
                  fontSize: 14,
                ),
              ),
            ),
            const SizedBox(width: 8),
            const Text('صالة الكراسي والمشغلين'),
          ],
        ),
        leading: IconButton(
          icon: const Icon(Icons.settings_ethernet, color: ZexTheme.amberGlow),
          tooltip: 'إعدادات الاتصال',
          onPressed: () {
            Navigator.push(
              context,
              MaterialPageRoute(builder: (_) => const ConnectionScreen()),
            );
          },
        ),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh, color: ZexTheme.text),
            onPressed: () => provider.refreshAllData(),
          ),
        ],
      ),
      body: Column(
        children: [
          // 1. Stylist / Operator Selector Bar
          _buildOperatorSelectorBar(context, provider),

          // 2. Chairs Grid
          Expanded(
            child: provider.isLoading && provider.chairs.isEmpty
                ? const Center(
                    child: CircularProgressIndicator(color: ZexTheme.accent),
                  )
                : provider.chairs.isEmpty
                    ? Center(
                        child: Column(
                          mainAxisAlignment: MainAxisAlignment.center,
                          children: [
                            const Icon(Icons.event_seat_outlined, size: 54, color: ZexTheme.textMuted),
                            const SizedBox(height: 12),
                            const Text(
                              'لا توجد كراسي مسجلة حالياً',
                              style: TextStyle(color: ZexTheme.textMuted, fontSize: 16),
                            ),
                            const SizedBox(height: 16),
                            ElevatedButton(
                              onPressed: () => provider.refreshAllData(),
                              style: ElevatedButton.styleFrom(backgroundColor: ZexTheme.surfaceLight),
                              child: const Text('إعادة المحاولة', style: TextStyle(color: ZexTheme.amberGlow)),
                            ),
                          ],
                        ),
                      )
                    : RefreshIndicator(
                        color: ZexTheme.accent,
                        backgroundColor: ZexTheme.surface,
                        onRefresh: () => provider.refreshAllData(),
                        child: GridView.builder(
                          padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 14),
                          gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                            crossAxisCount: 2,
                            childAspectRatio: 0.95,
                            crossAxisSpacing: 14,
                            mainAxisSpacing: 14,
                          ),
                          itemCount: provider.chairs.length,
                          itemBuilder: (context, index) {
                            final chair = provider.chairs[index];
                            return _buildChairCard(context, chair, provider);
                          },
                        ),
                      ),
          ),
        ],
      ),
    );
  }

  Widget _buildOperatorSelectorBar(BuildContext context, SalonProvider provider) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
      decoration: const BoxDecoration(
        color: ZexTheme.surface,
        border: Border(bottom: BorderSide(color: ZexTheme.borderColor)),
      ),
      child: Row(
        children: [
          const Icon(Icons.person_pin, color: ZexTheme.amberGlow, size: 22),
          const SizedBox(width: 8),
          const Text(
            'المشغل الحالي:',
            style: TextStyle(color: ZexTheme.textMuted, fontSize: 13, fontWeight: FontWeight.bold),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Container(
              padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 2),
              decoration: BoxDecoration(
                color: ZexTheme.surfaceLight,
                borderRadius: BorderRadius.circular(16),
                border: Border.all(color: ZexTheme.borderColor),
              ),
              child: DropdownButtonHideUnderline(
                child: DropdownButton<EmployeeModel>(
                  value: provider.selectedEmployee,
                  dropdownColor: ZexTheme.surfaceElevated,
                  icon: const Icon(Icons.arrow_drop_down, color: ZexTheme.amberGlow),
                  isExpanded: true,
                  style: const TextStyle(color: ZexTheme.text, fontSize: 13, fontWeight: FontWeight.w600),
                  items: provider.employees.map((emp) {
                    return DropdownMenuItem<EmployeeModel>(
                      value: emp,
                      child: Text(emp.name),
                    );
                  }).toList(),
                  onChanged: (newEmp) {
                    if (newEmp != null) provider.selectEmployee(newEmp);
                  },
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildChairCard(BuildContext context, ChairModel chair, SalonProvider provider) {
    Color borderColor = ZexTheme.borderColor;
    Color statusColor = ZexTheme.statusAvailable;
    String statusLabel = '○ متاح';
    List<BoxShadow> glowShadows = [];

    if (chair.status == ChairStatusType.inService) {
      borderColor = ZexTheme.accent;
      statusColor = ZexTheme.statusInService;
      statusLabel = '★ مشغول';
      glowShadows = ZexTheme.amberSoftGlow;
    } else if (chair.status == ChairStatusType.waitingPayment) {
      borderColor = ZexTheme.amberGlow;
      statusColor = ZexTheme.statusWaitingPayment;
      statusLabel = '⌛ بانتظار المحاسبة';
      glowShadows = ZexTheme.accentGlow;
    }

    return InkWell(
      onTap: () async {
        await provider.selectChair(chair);
        if (context.mounted) {
          Navigator.push(
            context,
            MaterialPageRoute(
              builder: (_) => CatalogScreen(chair: chair),
            ),
          );
        }
      },
      borderRadius: BorderRadius.circular(22),
      child: AnimatedContainer(
        duration: const Duration(milliseconds: 250),
        padding: const EdgeInsets.all(14),
        decoration: BoxDecoration(
          color: ZexTheme.surface,
          borderRadius: BorderRadius.circular(22),
          border: Border.all(color: borderColor, width: chair.status != ChairStatusType.available ? 2 : 1),
          boxShadow: glowShadows,
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            // Top Row: Chair Icon & Status Badge
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Container(
                  padding: const EdgeInsets.all(8),
                  decoration: BoxDecoration(
                    color: statusColor.withOpacity(0.15),
                    shape: BoxShape.circle,
                  ),
                  child: Icon(Icons.chair_alt, color: statusColor, size: 22),
                ),
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                  decoration: BoxDecoration(
                    color: statusColor.withOpacity(0.15),
                    borderRadius: BorderRadius.circular(10),
                    border: Border.all(color: statusColor.withOpacity(0.3)),
                  ),
                  child: Text(
                    statusLabel,
                    style: TextStyle(
                      color: statusColor,
                      fontSize: 10,
                      fontWeight: FontWeight.bold,
                    ),
                  ),
                ),
              ],
            ),

            const Spacer(),

            // Chair Name
            Text(
              chair.name,
              style: const TextStyle(
                color: ZexTheme.text,
                fontSize: 16,
                fontWeight: FontWeight.bold,
              ),
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
            ),
            const SizedBox(height: 4),

            // Employee / Customer details
            if (chair.status != ChairStatusType.available) ...[
              Text(
                chair.employeeName.isNotEmpty ? 'المصفف: ${chair.employeeName}' : 'العميل: ${chair.customerName}',
                style: const TextStyle(color: ZexTheme.textMuted, fontSize: 11),
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
              ),
              const SizedBox(height: 6),
              Text(
                '${chair.totalAmount.toStringAsFixed(0)} ج.م',
                style: const TextStyle(
                  color: ZexTheme.amberGlow,
                  fontSize: 15,
                  fontWeight: FontWeight.bold,
                ),
              ),
            ] else ...[
              const Text(
                'انقر للبدء وعرض الخدمات',
                style: TextStyle(color: ZexTheme.textMuted, fontSize: 11),
              ),
              const SizedBox(height: 6),
              const Text(
                'جاهز للزبون',
                style: TextStyle(color: ZexTheme.textMuted, fontSize: 12),
              ),
            ],
          ],
        ),
      ),
    ).animate().fadeIn(duration: 300.ms);
  }
}
