class EmployeeModel {
  final int id;
  final String name;
  final String? phone;
  final String? jobTitle;
  final double commissionRate;

  EmployeeModel({
    required this.id,
    required this.name,
    this.phone,
    this.jobTitle,
    required this.commissionRate,
  });

  factory EmployeeModel.fromJson(Map<String, dynamic> json) {
    return EmployeeModel(
      id: json['id'] ?? 0,
      name: json['name'] ?? '',
      phone: json['phone'],
      jobTitle: json['job_title'] ?? 'مصفف / حلاق',
      commissionRate: (json['commission_rate'] as num?)?.toDouble() ?? 10.0,
    );
  }
}
