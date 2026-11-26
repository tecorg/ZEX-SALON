enum ChairStatusType {
  available,
  inService,
  waitingPayment,
}

class ChairModel {
  final int id;
  final String name;
  final int chairNumber;
  final bool isActive;
  final ChairStatusType status;
  final int sessionId;
  final String employeeName;
  final String customerName;
  final double totalAmount;
  final int itemsCount;

  ChairModel({
    required this.id,
    required this.name,
    required this.chairNumber,
    required this.isActive,
    required this.status,
    required this.sessionId,
    required this.employeeName,
    required this.customerName,
    required this.totalAmount,
    required this.itemsCount,
  });

  factory ChairModel.fromJson(Map<String, dynamic> json) {
    ChairStatusType parsedStatus = ChairStatusType.available;
    final st = (json['status'] ?? 'AVAILABLE').toString().toUpperCase();
    if (st == 'IN_SERVICE') {
      parsedStatus = ChairStatusType.inService;
    } else if (st == 'WAITING_PAYMENT') {
      parsedStatus = ChairStatusType.waitingPayment;
    }

    return ChairModel(
      id: json['id'] ?? 0,
      name: json['name'] ?? '',
      chairNumber: json['chair_number'] ?? 0,
      isActive: json['is_active'] == 1 || json['is_active'] == true,
      status: parsedStatus,
      sessionId: json['session_id'] ?? 0,
      employeeName: json['employee_name'] ?? '',
      customerName: json['customer_name'] ?? '',
      totalAmount: (json['total_amount'] as num?)?.toDouble() ?? 0.0,
      itemsCount: json['items_count'] ?? 0,
    );
  }

  String get statusArabic {
    switch (status) {
      case ChairStatusType.available:
        return 'متاح';
      case ChairStatusType.inService:
        return 'قيد الخدمة';
      case ChairStatusType.waitingPayment:
        return 'بانتظار المحاسبة';
    }
  }
}
