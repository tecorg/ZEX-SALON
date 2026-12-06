Imports System
Imports System.Drawing
Imports System.Windows.Forms
Imports SalonPOS.Helpers
Imports SalonPOS.Models

Namespace SalonPOS.Forms

    Public Class FrmUserModal
        Inherits Form

        Public Property UserToEdit As User
        Public Property NewPassword As String = ""

        Private txtUsername As TextBox
        Private txtDisplayName As TextBox
        Private txtPassword As TextBox
        Private cboRole As ComboBox
        Private chkIsActive As CheckBox

        ' Granular Permissions CheckBoxes
        ' 1. Operations & Sales
        Private chkPermPOS As CheckBox
        Private chkPermCustomers As CheckBox
        Private chkPermExpenses As CheckBox
        Private chkPermShifts As CheckBox
        Private chkPermDiscounts As CheckBox
        Private chkPermReports As CheckBox
        Private chkPermAdmin As CheckBox

        ' 2. Staff & HR
        Private chkPermAttendance As CheckBox
        Private chkPermEditAttendance As CheckBox
        Private chkPermManageEmployees As CheckBox
        Private chkPermViewSalaries As CheckBox
        Private chkPermPayroll As CheckBox

        Private btnSave As Button
        Private btnCancel As Button
        Private _isLoading As Boolean = False

        Public Sub New(Optional u As User = Nothing)
            Me.UserToEdit = If(u, New User With {.Id = 0, .Role = UserRole.CASHIER, .IsActive = True})
            UIStyleHelper.ApplyFormDefaults(Me)
            Me.Size = New Size(650, 750)
            Me.Text = If(UserToEdit.Id = 0, "إضافة مستخدم جديد للنظام", $"تعديل بيانات وصلاحيات المستخدم ({UserToEdit.DisplayName})")
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.StartPosition = FormStartPosition.CenterParent

            InitializeLayout()
            LoadUserData()
        End Sub

        Private Sub InitializeLayout()
            Me.Controls.Clear()

            ' 1. Account Info Group
            Dim grpInfo As New GroupBox With {
                .Text = "بيانات الحساب والدخول",
                .Location = New Point(20, 15),
                .Size = New Size(590, 205),
                .Font = KufamFontManager.GetBold(11.0F),
                .ForeColor = ThemeManager.TextColor,
                .BackColor = ThemeManager.Surface,
                .RightToLeft = RightToLeft.Yes
            }

            grpInfo.Controls.Add(New Label With {.Text = "اسم المستخدم (Username):", .Location = New Point(360, 30), .Size = New Size(180, 25), .ForeColor = ThemeManager.TextColor})
            txtUsername = New TextBox With {.Location = New Point(25, 30), .Size = New Size(325, 30), .Font = KufamFontManager.GetRegular(11.0F), .BackColor = ThemeManager.SurfaceElevated, .ForeColor = ThemeManager.TextColor, .BorderStyle = BorderStyle.FixedSingle}

            grpInfo.Controls.Add(New Label With {.Text = "الاسم الكامل / العرض:", .Location = New Point(360, 72), .Size = New Size(180, 25), .ForeColor = ThemeManager.TextColor})
            txtDisplayName = New TextBox With {.Location = New Point(25, 72), .Size = New Size(325, 30), .Font = KufamFontManager.GetRegular(11.0F), .BackColor = ThemeManager.SurfaceElevated, .ForeColor = ThemeManager.TextColor, .BorderStyle = BorderStyle.FixedSingle}

            grpInfo.Controls.Add(New Label With {.Text = "كلمة المرور الجديدة:", .Location = New Point(360, 115), .Size = New Size(180, 25), .ForeColor = ThemeManager.TextColor})
            txtPassword = New TextBox With {.Location = New Point(25, 115), .Size = New Size(325, 30), .Font = KufamFontManager.GetRegular(11.0F), .UseSystemPasswordChar = True, .BackColor = ThemeManager.SurfaceElevated, .ForeColor = ThemeManager.TextColor, .BorderStyle = BorderStyle.FixedSingle}

            grpInfo.Controls.Add(New Label With {.Text = "الدور / الرتبة:", .Location = New Point(360, 158), .Size = New Size(180, 25), .ForeColor = ThemeManager.TextColor})
            cboRole = New ComboBox With {
                .Location = New Point(180, 158),
                .Size = New Size(170, 30),
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .Font = KufamFontManager.GetBold(10.5F),
                .BackColor = ThemeManager.SurfaceElevated,
                .ForeColor = ThemeManager.TextColor,
                .FlatStyle = FlatStyle.Flat
            }
            cboRole.Items.Add("مدير نظام (ADMIN)")
            cboRole.Items.Add("مشرف عام (MANAGER)")
            cboRole.Items.Add("كاشير / بائع (CASHIER)")
            cboRole.Items.Add("موظف / فني (EMPLOYEE)")
            cboRole.SelectedIndex = 2
            AddHandler cboRole.SelectedIndexChanged, AddressOf OnRoleChanged

            chkIsActive = New CheckBox With {
                .Text = "حساب نشط",
                .Location = New Point(25, 158),
                .Size = New Size(130, 30),
                .Checked = True,
                .Font = KufamFontManager.GetRegular(10.5F),
                .ForeColor = ThemeManager.TextColor
            }

            grpInfo.Controls.Add(chkIsActive)
            grpInfo.Controls.Add(cboRole)
            grpInfo.Controls.Add(txtPassword)
            grpInfo.Controls.Add(txtDisplayName)
            grpInfo.Controls.Add(txtUsername)

            ' 2. Granular Permissions Group
            Dim grpPerms As New GroupBox With {
                .Text = "تحديد الصلاحيات المخصصة للمستخدم",
                .Location = New Point(20, 230),
                .Size = New Size(590, 410),
                .Font = KufamFontManager.GetBold(11.0F),
                .ForeColor = ThemeManager.TextColor,
                .BackColor = ThemeManager.Surface,
                .RightToLeft = RightToLeft.Yes
            }

            ' Sub-header 1: عمليات ونقاط البيع
            Dim lblSec1 As New Label With {
                .Text = "صلاحيات التشغيل ونقطة البيع:",
                .Font = KufamFontManager.GetBold(10.0F),
                .ForeColor = ThemeManager.AmberGlow,
                .Location = New Point(25, 25),
                .Size = New Size(510, 22)
            }
            grpPerms.Controls.Add(lblSec1)

            chkPermPOS = New CheckBox With {.Text = "دخول نقطة البيع POS (F1)", .Location = New Point(285, 52), .Size = New Size(250, 28), .Checked = True, .ForeColor = ThemeManager.TextColor, .Font = KufamFontManager.GetRegular(10.0F)}
            chkPermCustomers = New CheckBox With {.Text = "إدارة سجل العملاء (F2)", .Location = New Point(20, 52), .Size = New Size(250, 28), .Checked = True, .ForeColor = ThemeManager.TextColor, .Font = KufamFontManager.GetRegular(10.0F)}
            chkPermExpenses = New CheckBox With {.Text = "تسجيل وإدارة المصروفات (F3)", .Location = New Point(285, 84), .Size = New Size(250, 28), .Checked = True, .ForeColor = ThemeManager.TextColor, .Font = KufamFontManager.GetRegular(10.0F)}
            chkPermShifts = New CheckBox With {.Text = "فتح وإغلاق الورديات اليومية", .Location = New Point(20, 84), .Size = New Size(250, 28), .Checked = True, .ForeColor = ThemeManager.TextColor, .Font = KufamFontManager.GetRegular(10.0F)}
            chkPermDiscounts = New CheckBox With {.Text = "تطبيق الخصومات على الفواتير", .Location = New Point(285, 116), .Size = New Size(250, 28), .Checked = False, .ForeColor = ThemeManager.TextColor, .Font = KufamFontManager.GetRegular(10.0F)}
            chkPermReports = New CheckBox With {.Text = "الاطلاع على التقارير المالية (F4)", .Location = New Point(20, 116), .Size = New Size(250, 28), .Checked = False, .ForeColor = ThemeManager.TextColor, .Font = KufamFontManager.GetRegular(10.0F)}

            grpPerms.Controls.Add(chkPermPOS)
            grpPerms.Controls.Add(chkPermCustomers)
            grpPerms.Controls.Add(chkPermExpenses)
            grpPerms.Controls.Add(chkPermShifts)
            grpPerms.Controls.Add(chkPermDiscounts)
            grpPerms.Controls.Add(chkPermReports)

            ' Sub-header 2: شؤون الموظفين والكادر (HR)
            Dim lblSec2 As New Label With {
                .Text = "صلاحيات الموظفين والكادر (تحكم دقيق):",
                .Font = KufamFontManager.GetBold(10.0F),
                .ForeColor = ThemeManager.AmberGlow,
                .Location = New Point(25, 155),
                .Size = New Size(510, 22)
            }
            grpPerms.Controls.Add(lblSec2)

            chkPermAttendance = New CheckBox With {.Text = "تسجيل الحضور والانصراف اليومي للموظفين", .Location = New Point(300, 182), .Size = New Size(275, 30), .Checked = True, .ForeColor = ThemeManager.TextColor, .Font = KufamFontManager.GetRegular(10.0F)}
            chkPermEditAttendance = New CheckBox With {.Text = "تعديل أوقات وساعات الحضور يدوياً (للمدير)", .Location = New Point(15, 182), .Size = New Size(275, 30), .Checked = False, .ForeColor = ThemeManager.TextColor, .Font = KufamFontManager.GetRegular(10.0F)}
            chkPermManageEmployees = New CheckBox With {.Text = "إضافة وتعديل وحذف الموظفين بالكادر", .Location = New Point(300, 216), .Size = New Size(275, 30), .Checked = False, .ForeColor = ThemeManager.TextColor, .Font = KufamFontManager.GetRegular(10.0F)}
            chkPermViewSalaries = New CheckBox With {.Text = "رؤية رواتب الموظفين الأساسية", .Location = New Point(15, 216), .Size = New Size(275, 30), .Checked = False, .ForeColor = ThemeManager.TextColor, .Font = KufamFontManager.GetRegular(10.0F)}
            chkPermPayroll = New CheckBox With {.Text = "الاطلاع على مسير الرواتب والعمولات والسلف", .Location = New Point(300, 250), .Size = New Size(275, 30), .Checked = False, .ForeColor = ThemeManager.TextColor, .Font = KufamFontManager.GetRegular(10.0F)}
            chkPermAdmin = New CheckBox With {.Text = "دخول شاشة الإدارة والإعدادات العامة", .Location = New Point(15, 250), .Size = New Size(275, 30), .Checked = False, .ForeColor = ThemeManager.TextColor, .Font = KufamFontManager.GetRegular(10.0F)}

            grpPerms.Controls.Add(chkPermAttendance)
            grpPerms.Controls.Add(chkPermEditAttendance)
            grpPerms.Controls.Add(chkPermManageEmployees)
            grpPerms.Controls.Add(chkPermViewSalaries)
            grpPerms.Controls.Add(chkPermPayroll)
            grpPerms.Controls.Add(chkPermAdmin)

            ' Notice note inside permissions box
            Dim lblNote As New Label With {
                .Text = "ملاحظة: يمكنك تفعيل الحضور والانصراف للكاشير مع ترك إضافة الموظفين ورؤية الرواتب ومسير الرواتب غير مفعلة للحفاظ على السرية التامة.",
                .Font = KufamFontManager.GetRegular(9.0F),
                .ForeColor = ThemeManager.TextMuted,
                .Location = New Point(25, 295),
                .Size = New Size(510, 75)
            }
            grpPerms.Controls.Add(lblNote)

            ' 3. Action Buttons
            btnSave = New Button With {
                .Text = "حفظ البيانات والصلاحيات",
                .Location = New Point(330, 640),
                .Size = New Size(280, 44),
                .Font = KufamFontManager.GetBold(11.5F),
                .Cursor = Cursors.Hand
            }
            UIStyleHelper.ApplyButtonFlat(btnSave, ThemeManager.Accent, Color.White)
            AddHandler btnSave.Click, AddressOf OnSaveClicked

            btnCancel = New Button With {
                .Text = "إلغاء",
                .Location = New Point(20, 640),
                .Size = New Size(140, 44),
                .Font = KufamFontManager.GetSemiBold(11.0F),
                .Cursor = Cursors.Hand
            }
            UIStyleHelper.ApplyButtonFlat(btnCancel, ThemeManager.SurfaceElevated, ThemeManager.TextColor)
            AddHandler btnCancel.Click, Sub() Me.Close()

            Me.Controls.Add(btnCancel)
            Me.Controls.Add(btnSave)
            Me.Controls.Add(grpPerms)
            Me.Controls.Add(grpInfo)
        End Sub

        Private Sub OnRoleChanged(sender As Object, e As EventArgs)
            If _isLoading Then Return

            Select Case cboRole.SelectedIndex
                Case 0, 1 ' ADMIN / MANAGER
                    chkPermPOS.Checked = True
                    chkPermCustomers.Checked = True
                    chkPermExpenses.Checked = True
                    chkPermShifts.Checked = True
                    chkPermDiscounts.Checked = True
                    chkPermReports.Checked = True
                    chkPermAdmin.Checked = True
                    chkPermAttendance.Checked = True
                    chkPermEditAttendance.Checked = True
                    chkPermManageEmployees.Checked = True
                    chkPermViewSalaries.Checked = True
                    chkPermPayroll.Checked = True

                Case 2 ' CASHIER
                    chkPermPOS.Checked = True
                    chkPermCustomers.Checked = True
                    chkPermExpenses.Checked = True
                    chkPermShifts.Checked = True
                    chkPermDiscounts.Checked = False
                    chkPermReports.Checked = False
                    chkPermAdmin.Checked = False
                    chkPermAttendance.Checked = True       ' الكاشير يسجل الحضور والانصراف
                    chkPermEditAttendance.Checked = False   ' لا يعدل الساعات السابقة
                    chkPermManageEmployees.Checked = False  ' لا يسجل موظف جديد
                    chkPermViewSalaries.Checked = False     ' لا يرى الرواتب
                    chkPermPayroll.Checked = False          ' لا يرى مسير الرواتب والسلف

                Case 3 ' EMPLOYEE
                    chkPermPOS.Checked = True
                    chkPermCustomers.Checked = False
                    chkPermExpenses.Checked = False
                    chkPermShifts.Checked = False
                    chkPermDiscounts.Checked = False
                    chkPermReports.Checked = False
                    chkPermAdmin.Checked = False
                    chkPermAttendance.Checked = False
                    chkPermEditAttendance.Checked = False
                    chkPermManageEmployees.Checked = False
                    chkPermViewSalaries.Checked = False
                    chkPermPayroll.Checked = False
            End Select
        End Sub

        Private Sub LoadUserData()
            If UserToEdit IsNot Nothing Then
                _isLoading = True
                txtUsername.Text = UserToEdit.Username
                txtDisplayName.Text = UserToEdit.DisplayName
                txtPassword.Text = ""

                Select Case UserToEdit.Role
                    Case UserRole.ADMIN
                        cboRole.SelectedIndex = 0
                    Case UserRole.MANAGER
                        cboRole.SelectedIndex = 1
                    Case UserRole.CASHIER
                        cboRole.SelectedIndex = 2
                    Case UserRole.EMPLOYEE
                        cboRole.SelectedIndex = 3
                End Select

                chkIsActive.Checked = UserToEdit.IsActive

                ' Check JSON permissions
                chkPermPOS.Checked = UserToEdit.HasPermission("POS")
                chkPermCustomers.Checked = UserToEdit.HasPermission("Customers")
                chkPermExpenses.Checked = UserToEdit.HasPermission("Expenses")
                chkPermReports.Checked = UserToEdit.HasPermission("Reports")
                chkPermAdmin.Checked = UserToEdit.HasPermission("Admin")
                chkPermShifts.Checked = UserToEdit.HasPermission("Shifts")
                chkPermDiscounts.Checked = UserToEdit.HasPermission("Discounts")
                chkPermAttendance.Checked = UserToEdit.HasPermission("Attendance")
                chkPermEditAttendance.Checked = UserToEdit.HasPermission("EditAttendance")
                chkPermManageEmployees.Checked = UserToEdit.HasPermission("ManageEmployees")
                chkPermViewSalaries.Checked = UserToEdit.HasPermission("ViewSalaries")
                chkPermPayroll.Checked = UserToEdit.HasPermission("Payroll")

                _isLoading = False
            End If
        End Sub

        Private Sub OnSaveClicked(sender As Object, e As EventArgs)
            If String.IsNullOrWhiteSpace(txtUsername.Text) OrElse String.IsNullOrWhiteSpace(txtDisplayName.Text) Then
                MessageBox.Show("يرجى إدخال اسم المستخدم والاسم الكامل أولاً.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            UserToEdit.Username = txtUsername.Text.Trim()
            UserToEdit.DisplayName = txtDisplayName.Text.Trim()
            NewPassword = txtPassword.Text.Trim()

            Select Case cboRole.SelectedIndex
                Case 0
                    UserToEdit.Role = UserRole.ADMIN
                Case 1
                    UserToEdit.Role = UserRole.MANAGER
                Case 2
                    UserToEdit.Role = UserRole.CASHIER
                Case 3
                    UserToEdit.Role = UserRole.EMPLOYEE
            End Select

            UserToEdit.IsActive = chkIsActive.Checked

            ' Build JSON permissions string
            Dim permDict As New System.Collections.Generic.Dictionary(Of String, Boolean)()
            permDict("POS") = chkPermPOS.Checked
            permDict("Customers") = chkPermCustomers.Checked
            permDict("Expenses") = chkPermExpenses.Checked
            permDict("Reports") = chkPermReports.Checked
            permDict("Admin") = chkPermAdmin.Checked
            permDict("Shifts") = chkPermShifts.Checked
            permDict("Discounts") = chkPermDiscounts.Checked
            permDict("Attendance") = chkPermAttendance.Checked
            permDict("EditAttendance") = chkPermEditAttendance.Checked
            permDict("ManageEmployees") = chkPermManageEmployees.Checked
            permDict("ViewSalaries") = chkPermViewSalaries.Checked
            permDict("Payroll") = chkPermPayroll.Checked

            Dim jsonPairs As New System.Collections.Generic.List(Of String)()
            For Each kvp In permDict
                jsonPairs.Add($"""{kvp.Key}"":{kvp.Value.ToString().ToLower()}")
            Next
            UserToEdit.PermissionsJson = "{" & String.Join(",", jsonPairs) & "}"

            Me.DialogResult = DialogResult.OK
            Me.Close()
        End Sub
    End Class

End Namespace
