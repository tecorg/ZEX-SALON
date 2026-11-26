class SessionItemExtraModel {
  final int id;
  final int extraId;
  final String extraName;
  final double price;

  SessionItemExtraModel({
    required this.id,
    required this.extraId,
    required this.extraName,
    required this.price,
  });

  factory SessionItemExtraModel.fromJson(Map<String, dynamic> json) {
    return SessionItemExtraModel(
      id: json['id'] ?? 0,
      extraId: json['extra_id'] ?? 0,
      extraName: json['extra_name'] ?? '',
      price: (json['price'] as num?)?.toDouble() ?? 0.0,
    );
  }
}

class SessionItemModel {
  final int id;
  final int serviceId;
  final String serviceName;
  final double price;
  final int quantity;
  final double lineTotal;
  final List<SessionItemExtraModel> extras;

  SessionItemModel({
    required this.id,
    required this.serviceId,
    required this.serviceName,
    required this.price,
    required this.quantity,
    required this.lineTotal,
    required this.extras,
  });

  factory SessionItemModel.fromJson(Map<String, dynamic> json) {
    final rawExtras = json['extras'] as List<dynamic>? ?? [];
    return SessionItemModel(
      id: json['id'] ?? 0,
      serviceId: json['service_id'] ?? 0,
      serviceName: json['service_name'] ?? '',
      price: (json['price'] as num?)?.toDouble() ?? 0.0,
      quantity: json['quantity'] ?? 1,
      lineTotal: (json['line_total'] as num?)?.toDouble() ?? 0.0,
      extras: rawExtras.map((e) => SessionItemExtraModel.fromJson(e)).toList(),
    );
  }
}

class ChairSessionDetailsModel {
  final bool hasActiveSession;
  final int? id;
  final int chairId;
  final String chairName;
  final int employeeId;
  final String employeeName;
  final int? customerId;
  final String customerName;
  final String status;
  final String startedAt;
  final double totalAmount;
  final List<SessionItemModel> items;

  ChairSessionDetailsModel({
    required this.hasActiveSession,
    this.id,
    required this.chairId,
    this.chairName = '',
    this.employeeId = 0,
    this.employeeName = '',
    this.customerId,
    this.customerName = 'عميل نقدي',
    this.status = 'IN_SERVICE',
    this.startedAt = '',
    this.totalAmount = 0.0,
    this.items = const [],
  });

  factory ChairSessionDetailsModel.fromJson(Map<String, dynamic> json) {
    final rawItems = json['items'] as List<dynamic>? ?? [];
    return ChairSessionDetailsModel(
      hasActiveSession: json['has_active_session'] ?? false,
      id: json['id'],
      chairId: json['chair_id'] ?? 0,
      chairName: json['chair_name'] ?? '',
      employeeId: json['employee_id'] ?? 0,
      employeeName: json['employee_name'] ?? '',
      customerId: json['customer_id'],
      customerName: json['customer_name'] ?? 'عميل نقدي',
      status: json['status'] ?? 'IN_SERVICE',
      startedAt: json['started_at'] ?? '',
      totalAmount: (json['total_amount'] as num?)?.toDouble() ?? 0.0,
      items: rawItems.map((i) => SessionItemModel.fromJson(i)).toList(),
    );
  }
}
