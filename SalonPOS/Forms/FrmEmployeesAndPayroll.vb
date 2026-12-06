Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports SalonPOS.Controls
Imports SalonPOS.Data.Repositories
Imports SalonPOS.Helpers
Imports SalonPOS.Models
Imports SalonPOS.Printing
Imports SalonPOS.Services

Namespace SalonPOS.Forms

    Public Class FrmEmployeesAndPayroll
        Inherits Form

        Private _repo As New EmployeeHRRepository()

        ' Navigation Pill Buttons
        Private btnTabEmployees As Button
        Private btnTabAttendance As Button
        Private btnTabAdvances As Button
        Private btnTabPayroll As Button
        Private navButtons As List(Of Button)

        ' Sub Panels for each tab
        Private pnlEmployeesContent As Panel
        Private pnlAttendanceContent As Panel
        Private pnlAdvancesContent As Panel
        Private pnlPayrollContent As Panel

        ' --- TAB 1: Employees Controls ---
        Private txtEmpName As ZexInputBox
        Private txtEmpPhone As ZexInputBox
        Private cboEmpJobTitle As ZexComboBox
        Private txtEmpBaseSalary As ZexInputBox
        Private txtEmpCommission As ZexInputBox
        Private txtEmpPin As ZexInputBox
        Private dtpHireDate As ZexDatePicker
        Private chkEmpActive As CheckBox
        Private btnSaveEmp As Button
        Private btnDeleteEmp As Button
        Private lblEmpBaseSalary As Label
        Private btnClearEmp As Button
        Private dgvEmployees As DataGridView
        Private lblEmployeesSummary As Label
        Private _selectedEmpId As Integer = 0

        ' --- TAB 2: Attendance Controls ---
        Private dtpAttendanceDate As DateTimePicker
        Private btnMarkAllPresent As Button
        Private btnRefreshAttendance As Button
        Private dgvAttendance As DataGridView
        Private lblAttendanceStats As Label

        ' --- TAB 3: Advances Controls ---
        Private cboAdvType As ComboBox
        Private cboAdvEmployee As ComboBox
        Private dtpAdvDate As ZexDatePicker
        Private txtAdvAmount As ZexInputBox
        Private txtAdvNotes As ZexInputBox
        Private chkAdvAsExpense As CheckBox
        Private btnSaveAdv As Button
        Private cboFilterAdvEmployee As ComboBox
        Private cboFilterAdvStatus As ComboBox
        Private dgvAdvances As DataGridView
        Private lblAdvancesSummary As Label

        ' --- TAB 4: Payroll Controls ---
        Private dtpPayrollMonth As DateTimePicker
        Private btnCalcPayroll As Button
        Private dgvPayrollSummary As DataGridView
        Private dgvPaidHistory As DataGridView
        Private lblPayrollTotalSummary As Label
        Private splitPayroll As SplitContainer

        
        Private ReadOnly Property CanManageEmployees As Boolean
            Get
                Return (AuthService.CurrentUser Is Nothing OrElse AuthService.CurrentUser.Role = UserRole.ADMIN OrElse AuthService.CurrentUser.HasPermission("ManageEmployees"))
            End Get
        End Property

        Private ReadOnly Property CanViewSalaries As Boolean
            Get
                Return (AuthService.CurrentUser Is Nothing OrElse AuthService.CurrentUser.Role = UserRole.ADMIN OrElse AuthService.CurrentUser.HasPermission("ViewSalaries"))
            End Get
        End Property

        Private ReadOnly Property CanViewPayroll As Boolean
            Get
                Return (AuthService.CurrentUser Is Nothing OrElse AuthService.CurrentUser.Role = UserRole.ADMIN OrElse AuthService.CurrentUser.HasPermission("Payroll"))
            End Get
        End Property

        Private ReadOnly Property CanManageAttendance As Boolean
            Get
                Return (AuthService.CurrentUser Is Nothing OrElse AuthService.CurrentUser.Role = UserRole.ADMIN OrElse AuthService.CurrentUser.HasPermission("Attendance"))
            End Get
        End Property

        Private ReadOnly Property CanEditAttendance As Boolean
            Get
                Return (AuthService.CurrentUser Is Nothing OrElse AuthService.CurrentUser.Role = UserRole.ADMIN OrElse AuthService.CurrentUser.Role = UserRole.MANAGER OrElse AuthService.CurrentUser.HasPermission("EditAttendance"))
            End Get
        End Property

        Public Sub New()
            UIStyleHelper.ApplyFormDefaults(Me)
            Me.Text = "إدارة شؤون الموظفين، الحضور والانصراف، والرواتب"
            Me.BackColor = ThemeManager.Background

            InitializeNavigationAndLayout()
            SelectTab(btnTabEmployees, pnlEmployeesContent)

            ' Load initial data
            LoadEmployeesGrid()
            LoadAttendanceGrid()
            LoadAdvancesData()
            LoadPayrollSummary()
        End Sub

        ' =========================================================================
        ' NAVIGATION & TAB MANAGEMENT
        ' =========================================================================

        Private Sub InitializeNavigationAndLayout()
            Me.Controls.Clear()

            ' 1. Top Header with Title and Modern Navigation Pills
            Dim pnlTop As New Panel With {
                .Dock = DockStyle.Top,
                .Height = 100,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(16, 10, 16, 8)
            }

            Dim lblTitle As New Label With {
                .Dock = DockStyle.Top,
                .Height = 36,
                .Text = "نظام إدارة شؤون الموظفين والكوادر (HR & Payroll Management)",
                .Font = KufamFontManager.GetBold(14.0F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleLeft
            }

            Dim flowTabs As New FlowLayoutPanel With {
                .Dock = DockStyle.Bottom,
                .Height = 48,
                .RightToLeft = RightToLeft.Yes,
                .FlowDirection = FlowDirection.LeftToRight,
                .Padding = New Padding(0, 2, 0, 0),
                .WrapContents = False
            }

            btnTabEmployees = CreateTabButton("بيانات الموظفين والرواتب", Sub() SelectTab(btnTabEmployees, pnlEmployeesContent))
            btnTabAttendance = CreateTabButton("الحضور والانصراف اليومي", Sub() SelectTab(btnTabAttendance, pnlAttendanceContent))
            btnTabAdvances = CreateTabButton("سلف وعهد الموظفين", Sub() SelectTab(btnTabAdvances, pnlAdvancesContent))
            btnTabPayroll = CreateTabButton("مسير الرواتب والعمولات", Sub() SelectTab(btnTabPayroll, pnlPayrollContent))

            navButtons = New List(Of Button) From {btnTabEmployees, btnTabAttendance, btnTabAdvances, btnTabPayroll}

            flowTabs.Controls.Add(btnTabEmployees)
            If CanManageAttendance Then
                flowTabs.Controls.Add(btnTabAttendance)
            Else
                btnTabAttendance.Visible = False
            End If

            If CanViewPayroll Then
                flowTabs.Controls.Add(btnTabAdvances)
                flowTabs.Controls.Add(btnTabPayroll)
            Else
                btnTabAdvances.Visible = False
                btnTabPayroll.Visible = False
            End If

            pnlTop.Controls.Add(lblTitle)
            pnlTop.Controls.Add(flowTabs)

            ' 2. Main Container Panel
            Dim pnlMainContainer As New Panel With {
                .Dock = DockStyle.Fill,
                .BackColor = Color.Transparent,
                .Padding = New Padding(16, 12, 16, 12)
            }

            ' Explicit docking hierarchy: Top sent to back, Fill brought to front
            Me.Controls.Add(pnlMainContainer)
            Me.Controls.Add(pnlTop)
            pnlTop.SendToBack()
            pnlMainContainer.BringToFront()

            ' 3. Initialize the 4 Sub-Panels
            BuildEmployeesTab(pnlMainContainer)
            BuildAttendanceTab(pnlMainContainer)
            BuildAdvancesTab(pnlMainContainer)
            BuildPayrollTab(pnlMainContainer)
        End Sub

        Private Function CreateTabButton(text As String, onClick As Action) As Button
            Dim btn As New Button With {
                .Width = 215,
                .Height = 42,
                .Text = text,
                .Font = KufamFontManager.GetBold(11.0F),
                .Cursor = Cursors.Hand,
                .Margin = New Padding(4, 0, 4, 0)
            }
            AddHandler btn.Click, Sub() onClick()
            Return btn
        End Function

        Private Sub SelectTab(activeBtn As Button, activePnl As Panel)
            For Each btn In navButtons
                If btn Is activeBtn Then
                    UIStyleHelper.ApplyButtonFlatWithBorder(btn, ThemeManager.SurfaceLight, ThemeManager.AmberGlow, ThemeManager.Accent, 2)
                Else
                    UIStyleHelper.ApplyButtonFlatWithBorder(btn, ThemeManager.Surface, ThemeManager.TextMuted, ThemeManager.BorderColor, 1)
                End If
            Next

            pnlEmployeesContent.Visible = (activePnl Is pnlEmployeesContent)
            pnlAttendanceContent.Visible = (activePnl Is pnlAttendanceContent)
            pnlAdvancesContent.Visible = (activePnl Is pnlAdvancesContent)
            pnlPayrollContent.Visible = (activePnl Is pnlPayrollContent)

            If activePnl Is pnlEmployeesContent Then LoadEmployeesGrid()
            If activePnl Is pnlAttendanceContent Then LoadAttendanceGrid()
            If activePnl Is pnlAdvancesContent Then LoadAdvancesData()
            If activePnl Is pnlPayrollContent Then LoadPayrollSummary()
        End Sub

        ' =========================================================================
        ' TAB 1: EMPLOYEES PROFILES & SALARIES
        ' =========================================================================

        Private Sub BuildEmployeesTab(container As Panel)
            pnlEmployeesContent = New Panel With {.Dock = DockStyle.Fill, .Visible = False, .BackColor = Color.Transparent}

            ' Entry Form Card (Top)
            Dim pnlEmpForm As New Panel With {
                .Dock = DockStyle.Top,
                .Height = 205,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(16, 10, 16, 10),
                .Margin = New Padding(0, 0, 0, 10)
            }

            Dim lblCardTitle As New Label With {
                .Dock = DockStyle.Top,
                .Height = 28,
                .Text = "إضافة وتعديل بيانات موظف / مصفف:",
                .Font = KufamFontManager.GetBold(12.0F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleLeft
            }

            ' Unified 4-Column TableLayoutPanel with exact row heights so no row stretches or clips
            Dim tblForm As New TableLayoutPanel With {
                .Dock = DockStyle.Top,
                .Height = 152,
                .ColumnCount = 4,
                .RowCount = 4,
                .RightToLeft = RightToLeft.Yes,
                .Padding = New Padding(0, 4, 0, 0)
            }
            tblForm.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 27.0F))
            tblForm.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 22.0F))
            tblForm.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 23.0F))
            tblForm.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 28.0F))

            tblForm.RowStyles.Add(New RowStyle(SizeType.Absolute, 26.0F)) ' Row 0: Labels
            tblForm.RowStyles.Add(New RowStyle(SizeType.Absolute, 44.0F)) ' Row 1: Inputs
            tblForm.RowStyles.Add(New RowStyle(SizeType.Absolute, 28.0F)) ' Row 2: Labels + Active CheckBox
            tblForm.RowStyles.Add(New RowStyle(SizeType.Absolute, 46.0F)) ' Row 3: Inputs & Actions

            Dim fieldMargin As New Padding(6, 2, 6, 2)
            Dim lblMargin As New Padding(6, 0, 6, 0)

            ' --- ROW 0 & 1: Basic Info ---
            ' Col 0: Name
            Dim lblN As New Label With {.Text = "اسم الموظف / المصفف:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.0F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleLeft, .Margin = lblMargin}
            txtEmpName = New ZexInputBox With {.Dock = DockStyle.Fill, .Height = 40, .CornerRadius = 10, .Placeholder = "اسم الموظف بالكامل...", .Margin = fieldMargin}
            tblForm.Controls.Add(lblN, 0, 0)
            tblForm.Controls.Add(txtEmpName, 0, 1)

            ' Col 1: Phone
            Dim lblP As New Label With {.Text = "رقم الهاتف:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.0F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleLeft, .Margin = lblMargin}
            txtEmpPhone = New ZexInputBox With {.Dock = DockStyle.Fill, .Height = 40, .CornerRadius = 10, .Placeholder = "رقم الهاتف...", .Margin = fieldMargin}
            tblForm.Controls.Add(lblP, 1, 0)
            tblForm.Controls.Add(txtEmpPhone, 1, 1)

            ' Col 2: Job Title
            Dim lblJ As New Label With {.Text = "المسمى الوظيفي:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.0F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleLeft, .Margin = lblMargin}
            cboEmpJobTitle = New ZexComboBox With {.Dock = DockStyle.Fill, .Height = 40, .CornerRadius = 10, .Margin = fieldMargin}
            cboEmpJobTitle.Items.AddRange(New String() {"مدير مسئول", "كوافير رئيسي", "مصفف شعر", "حلاق رجالي", "خبير عناية وبشرة", "مساعد تصفيف", "محاسب / كاشير", "عامل نظافة وضيافة"})
            cboEmpJobTitle.SelectedIndex = 1
            tblForm.Controls.Add(lblJ, 2, 0)
            tblForm.Controls.Add(cboEmpJobTitle, 2, 1)

            ' Col 3: Hire Date
            Dim lblH As New Label With {.Text = "تاريخ التعيين:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.0F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleLeft, .Margin = lblMargin}
            dtpHireDate = New ZexDatePicker With {.Dock = DockStyle.Fill, .Height = 40, .CornerRadius = 10, .Margin = fieldMargin}
            tblForm.Controls.Add(lblH, 3, 0)
            tblForm.Controls.Add(dtpHireDate, 3, 1)

            ' --- ROW 2 & 3: Salaries, PIN, Active, and Actions ---
            ' Col 0: Salary
            lblEmpBaseSalary = New Label With {.Text = "الراتب الأساسي (ج.م):", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.0F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleLeft, .Margin = lblMargin}
            txtEmpBaseSalary = New ZexInputBox With {.Dock = DockStyle.Fill, .Height = 40, .CornerRadius = 10, .Text = "3500", .Placeholder = "3500", .Margin = fieldMargin}
            If Not CanViewSalaries Then
                lblEmpBaseSalary.Visible = False
                txtEmpBaseSalary.Visible = False
            End If
            tblForm.Controls.Add(lblEmpBaseSalary, 0, 2)
            tblForm.Controls.Add(txtEmpBaseSalary, 0, 3)

            ' Col 1: Commission
            Dim lblComm As New Label With {.Text = "نسبة العمولة %:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.0F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleLeft, .Margin = lblMargin}
            txtEmpCommission = New ZexInputBox With {.Dock = DockStyle.Fill, .Height = 40, .CornerRadius = 10, .Text = "10.0", .Placeholder = "10.0", .Margin = fieldMargin}
            tblForm.Controls.Add(lblComm, 1, 2)
            tblForm.Controls.Add(txtEmpCommission, 1, 3)

            ' Col 2: Mobile PIN
            Dim lblPin As New Label With {.Text = "رمز الجوال (PIN):", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.0F), .ForeColor = ThemeManager.AmberGlow, .TextAlign = ContentAlignment.MiddleLeft, .Margin = lblMargin}
            txtEmpPin = New ZexInputBox With {.Dock = DockStyle.Fill, .Height = 40, .CornerRadius = 10, .Text = "1234", .Placeholder = "1234", .Margin = fieldMargin}
            tblForm.Controls.Add(lblPin, 2, 2)
            tblForm.Controls.Add(txtEmpPin, 2, 3)

            ' Col 3: Checkbox & Action Buttons (Flow)
            chkEmpActive = New CheckBox With {
                .Text = "نشط على رأس العمل",
                .Dock = DockStyle.Fill,
                .Font = KufamFontManager.GetBold(9.5F),
                .ForeColor = ThemeManager.TextColor,
                .Checked = True,
                .Margin = lblMargin
            }
            tblForm.Controls.Add(chkEmpActive, 3, 2)

            Dim pnlActions As New FlowLayoutPanel With {
                .Dock = DockStyle.Fill,
                .RightToLeft = RightToLeft.Yes,
                .FlowDirection = FlowDirection.LeftToRight,
                .WrapContents = False,
                .Margin = New Padding(6, 2, 6, 0),
                .Padding = New Padding(0)
            }

            btnSaveEmp = New Button With {.Width = 92, .Height = 38, .Text = "حفظ", .Font = KufamFontManager.GetBold(10.5F), .Margin = New Padding(6, 2, 0, 0)}
            UIStyleHelper.ApplyPillButton(btnSaveEmp, ThemeManager.Accent, Color.White, 50)
            AddHandler btnSaveEmp.Click, AddressOf OnSaveEmployeeClicked

            btnDeleteEmp = New Button With {.Width = 84, .Height = 38, .Text = "حذف", .Font = KufamFontManager.GetBold(10.5F), .Margin = New Padding(6, 2, 0, 0)}
            UIStyleHelper.ApplyPillButton(btnDeleteEmp, ThemeManager.DangerColor, Color.White, 50)
            AddHandler btnDeleteEmp.Click, AddressOf OnDeleteEmployeeClicked

            btnClearEmp = New Button With {.Width = 84, .Height = 38, .Text = "تفريغ", .Font = KufamFontManager.GetSemiBold(10.0F), .Margin = New Padding(0, 2, 0, 0)}
            UIStyleHelper.ApplyPillButton(btnClearEmp, ThemeManager.SurfaceElevated, ThemeManager.TextColor, 50)
            AddHandler btnClearEmp.Click, AddressOf ClearEmployeeForm

            pnlActions.Controls.Add(btnSaveEmp)
            pnlActions.Controls.Add(btnDeleteEmp)
            pnlActions.Controls.Add(btnClearEmp)
            tblForm.Controls.Add(pnlActions, 3, 3)

            ' Add controls to Form Panel
            pnlEmpForm.Controls.Add(tblForm)
            pnlEmpForm.Controls.Add(lblCardTitle)
            tblForm.BringToFront()

            ' Grid Container (Bottom)
            Dim pnlGrid As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(0, 10, 0, 0), .BackColor = Color.Transparent}

            lblEmployeesSummary = New Label With {
                .Dock = DockStyle.Top,
                .Height = 32,
                .Font = KufamFontManager.GetBold(11.5F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleLeft,
                .Text = "إجمالي الموظفين: 0 | النشطين: 0 | إجمالي الرواتب الأساسية: 0 ج.م"
            }

            dgvEmployees = New DataGridView With {
                .Dock = DockStyle.Fill,
                .AllowUserToAddRows = False,
                .AllowUserToDeleteRows = False,
                .ReadOnly = True,
                .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                .MultiSelect = False,
                .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                .BackgroundColor = ThemeManager.Background,
                .RightToLeft = RightToLeft.Yes
            }
            UIStyleHelper.ApplyDataGridStyle(dgvEmployees)
            AddHandler dgvEmployees.CellClick, AddressOf OnEmployeeGridDoubleClicked
            AddHandler dgvEmployees.CellDoubleClick, AddressOf OnEmployeeGridDoubleClicked

            pnlGrid.Controls.Add(dgvEmployees)
            pnlGrid.Controls.Add(lblEmployeesSummary)
            lblEmployeesSummary.SendToBack()
            dgvEmployees.BringToFront()

            If Not CanManageEmployees Then
                pnlEmpForm.Visible = False
            End If

            ' Safe Docking Hierarchy in pnlEmployeesContent: Form (Top) sent to back, Grid (Fill) brought to front
            pnlEmployeesContent.Controls.Add(pnlGrid)
            pnlEmployeesContent.Controls.Add(pnlEmpForm)
            pnlEmpForm.SendToBack()
            pnlGrid.BringToFront()

            container.Controls.Add(pnlEmployeesContent)
        End Sub

        Private Sub ClearEmployeeForm(sender As Object, e As EventArgs)
            _selectedEmpId = 0
            txtEmpName.Clear()
            txtEmpPhone.Clear()
            cboEmpJobTitle.SelectedIndex = 0
            txtEmpBaseSalary.Text = "3500"
            txtEmpCommission.Text = "10.0"
            txtEmpPin.Text = "1234"
            dtpHireDate.Value = DateTime.Today
            chkEmpActive.Checked = True
            btnSaveEmp.Text = "حفظ"
        End Sub

        Private Sub OnSaveEmployeeClicked(sender As Object, e As EventArgs)
            If String.IsNullOrWhiteSpace(txtEmpName.Text) Then
                MessageBox.Show("يرجى إدخال اسم الموظف.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtEmpName.Focus()
                Return
            End If

            If Not CanManageEmployees Then
                MessageBox.Show("عفواً، لا تملك صلاحية إضافة أو تعديل بيانات الموظفين.", "صلاحية غير كافية", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim baseSal As Double = 0.0
            If Not CanViewSalaries Then
                If _selectedEmpId > 0 Then
                    Dim existing = _repo.GetEmployeeById(_selectedEmpId)
                    If existing IsNot Nothing Then baseSal = existing.BaseSalary
                Else
                    baseSal = 0.0
                End If
            Else
                Double.TryParse(txtEmpBaseSalary.Text, baseSal)
            End If

            Dim comm As Double = 0.0
            Double.TryParse(txtEmpCommission.Text, comm)

            Dim emp As New Employee With {
                .Id = _selectedEmpId,
                .Name = txtEmpName.Text.Trim(),
                .Phone = txtEmpPhone.Text.Trim(),
                .JobTitle = cboEmpJobTitle.Text.Trim(),
                .BaseSalary = baseSal,
                .CommissionRate = comm,
                .HireDate = dtpHireDate.Value.ToString("yyyy-MM-dd"),
                .PinCode = If(String.IsNullOrWhiteSpace(txtEmpPin.Text), "1234", txtEmpPin.Text.Trim()),
                .IsActive = chkEmpActive.Checked
            }

            Try
                _repo.SaveEmployee(emp)
                MessageBox.Show("تم حفظ بيانات الموظف بنجاح!", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information)
                ClearEmployeeForm(Nothing, Nothing)
                LoadEmployeesGrid()
            Catch ex As Exception
                MessageBox.Show($"تعذر حفظ الموظف: {ex.Message}", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub OnEmployeeGridDoubleClicked(sender As Object, e As DataGridViewCellEventArgs)
            If e.RowIndex >= 0 Then
                Dim row = dgvEmployees.Rows(e.RowIndex)
                _selectedEmpId = Convert.ToInt32(row.Cells("Id").Value)
                txtEmpName.Text = row.Cells("Name").Value.ToString()
                txtEmpPhone.Text = If(row.Cells("Phone").Value IsNot Nothing, row.Cells("Phone").Value.ToString(), "")
                cboEmpJobTitle.Text = If(row.Cells("JobTitle").Value IsNot Nothing, row.Cells("JobTitle").Value.ToString(), "مصفف / حلاق")
                If CanViewSalaries AndAlso dgvEmployees.Columns.Contains("BaseSalary") Then
                    txtEmpBaseSalary.Text = Convert.ToDouble(row.Cells("BaseSalary").Value).ToString("0.##")
                End If
                txtEmpCommission.Text = Convert.ToDouble(row.Cells("CommissionRate").Value).ToString("N1")
                txtEmpPin.Text = If(row.Cells("PinCode").Value IsNot Nothing, row.Cells("PinCode").Value.ToString(), "1234")
                chkEmpActive.Checked = Convert.ToBoolean(row.Cells("IsActive").Value)

                Dim hDate As String = If(row.Cells("HireDate").Value IsNot Nothing, row.Cells("HireDate").Value.ToString(), "")
                Dim dt As DateTime
                If DateTime.TryParse(hDate, dt) Then dtpHireDate.Value = dt

                btnSaveEmp.Text = "تحديث"
            End If
        End Sub

        Private Sub LoadEmployeesGrid()
            Dim employees = _repo.GetAllEmployees()
            dgvEmployees.DataSource = Nothing
            dgvEmployees.Columns.Clear()

            dgvEmployees.AutoGenerateColumns = False

            dgvEmployees.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "Id", .DataPropertyName = "Id", .HeaderText = "كود", .FillWeight = 40})
            dgvEmployees.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "Name", .DataPropertyName = "Name", .HeaderText = "اسم الموظف", .FillWeight = 120})
            dgvEmployees.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "JobTitle", .DataPropertyName = "JobTitle", .HeaderText = "المسمى الوظيفي", .FillWeight = 100})
            dgvEmployees.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "Phone", .DataPropertyName = "Phone", .HeaderText = "الهاتف", .FillWeight = 90})
            dgvEmployees.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "BaseSalary", .DataPropertyName = "BaseSalary", .HeaderText = "الراتب الأساسي", .FillWeight = 85, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0"}})
            dgvEmployees.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "CommissionRate", .DataPropertyName = "CommissionRate", .HeaderText = "نسبة العمولة %", .FillWeight = 75, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N1"}})
            dgvEmployees.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "PinCode", .DataPropertyName = "PinCode", .HeaderText = "رمز الدخول (PIN)", .FillWeight = 70})
            dgvEmployees.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "HireDate", .DataPropertyName = "HireDate", .HeaderText = "تاريخ التعيين", .FillWeight = 80})
            dgvEmployees.Columns.Add(New DataGridViewCheckBoxColumn With {.Name = "IsActive", .DataPropertyName = "IsActive", .HeaderText = "نشط", .FillWeight = 50})

            dgvEmployees.DataSource = employees

            If Not CanViewSalaries AndAlso dgvEmployees.Columns.Contains("BaseSalary") Then
                dgvEmployees.Columns("BaseSalary").Visible = False
            End If

            Dim totalEmps = employees.Count
            Dim activeEmps = employees.FindAll(Function(x) x.IsActive).Count
            If Not CanViewSalaries Then
                lblEmployeesSummary.Text = $"إجمالي الموظفين: {totalEmps}  |  النشطين: {activeEmps}"
            Else
                Dim totalSalaries = 0.0
                For Each e In employees
                    If e.IsActive Then totalSalaries += e.BaseSalary
                Next
                lblEmployeesSummary.Text = $"إجمالي الموظفين: {totalEmps}  |  النشطين: {activeEmps}  |  إجمالي الرواتب الأساسية: {totalSalaries:N0} ج.م"
            End If
        End Sub

        ' =========================================================================
        ' TAB 2: ATTENDANCE & TIME TRACKING
        ' =========================================================================

        Private Sub BuildAttendanceTab(container As Panel)
            pnlAttendanceContent = New Panel With {.Dock = DockStyle.Fill, .Visible = False, .BackColor = Color.Transparent}

            ' Top Action Bar
            Dim pnlTopBar As New Panel With {
                .Dock = DockStyle.Top,
                .Height = 65,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(12)
            }

            Dim flowAtt As New FlowLayoutPanel With {
                .Dock = DockStyle.Fill,
                .RightToLeft = RightToLeft.Yes,
                .FlowDirection = FlowDirection.LeftToRight,
                .WrapContents = False
            }

            Dim lblD = New Label With {.Text = "تاريخ الحضور:", .Font = KufamFontManager.GetBold(11.0F), .ForeColor = ThemeManager.TextColor, .Width = 100, .TextAlign = ContentAlignment.MiddleRight}
            dtpAttendanceDate = New DateTimePicker With {.Width = 140, .Font = KufamFontManager.GetRegular(11.0F), .Format = DateTimePickerFormat.Short, .Value = DateTime.Today}
            AddHandler dtpAttendanceDate.ValueChanged, Sub() LoadAttendanceGrid()

            btnMarkAllPresent = New Button With {
                .Width = 220,
                .Height = 38,
                .Text = "تسجيل حضور الكل (حاضر)",
                .Font = KufamFontManager.GetBold(11.5F),
                .Margin = New Padding(10, 0, 10, 0)
            }
            UIStyleHelper.ApplyPillButton(btnMarkAllPresent, ThemeManager.Accent, Color.FromArgb(11, 11, 11), 50)
            AddHandler btnMarkAllPresent.Click, AddressOf OnMarkAllPresentClicked

            btnRefreshAttendance = New Button With {
                .Width = 110,
                .Height = 38,
                .Text = "تحديث",
                .Font = KufamFontManager.GetSemiBold(11.0F)
            }
            UIStyleHelper.ApplyPillButton(btnRefreshAttendance, ThemeManager.SurfaceElevated, ThemeManager.TextColor, 50)
            AddHandler btnRefreshAttendance.Click, Sub() LoadAttendanceGrid()

            flowAtt.Controls.Add(lblD)
            flowAtt.Controls.Add(dtpAttendanceDate)
            flowAtt.Controls.Add(btnMarkAllPresent)
            flowAtt.Controls.Add(btnRefreshAttendance)
            pnlTopBar.Controls.Add(flowAtt)

            ' Grid Container
            Dim pnlAttGrid As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(0, 10, 0, 0), .BackColor = Color.Transparent}

            lblAttendanceStats = New Label With {
                .Dock = DockStyle.Top,
                .Height = 32,
                .Font = KufamFontManager.GetBold(11.5F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleRight,
                .Text = "حاضر: 0 | غائب: 0 | متأخر: 0 | لم يسجل: 0"
            }

            dgvAttendance = New DataGridView With {
                .Dock = DockStyle.Fill,
                .AllowUserToAddRows = False,
                .AllowUserToDeleteRows = False,
                .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                .BackgroundColor = ThemeManager.Background,
                .RightToLeft = RightToLeft.Yes
            }
            UIStyleHelper.ApplyDataGridStyle(dgvAttendance)
            AddHandler dgvAttendance.CellContentClick, AddressOf OnAttendanceCellActionClicked
            AddHandler dgvAttendance.CellDoubleClick, AddressOf OnAttendanceGridDoubleClicked
            AddHandler dgvAttendance.CellPainting, AddressOf OnAttendanceCellPainting

            pnlAttGrid.Controls.Add(dgvAttendance)
            pnlAttGrid.Controls.Add(lblAttendanceStats)
            lblAttendanceStats.SendToBack()
            dgvAttendance.BringToFront()

            ' Explicit Safe Docking Hierarchy
            pnlAttendanceContent.Controls.Add(pnlAttGrid)
            pnlAttendanceContent.Controls.Add(pnlTopBar)
            pnlTopBar.SendToBack()
            pnlAttGrid.BringToFront()

            container.Controls.Add(pnlAttendanceContent)
        End Sub

        Private Sub LoadAttendanceGrid()
            Dim selDate = dtpAttendanceDate.Value.ToString("yyyy-MM-dd")
            Dim attList = _repo.GetAttendanceForDate(selDate)

            dgvAttendance.DataSource = Nothing
            dgvAttendance.Columns.Clear()
            dgvAttendance.AutoGenerateColumns = False

            dgvAttendance.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "EmployeeId", .DataPropertyName = "EmployeeId", .HeaderText = "كود", .FillWeight = 40, .ReadOnly = True})
            dgvAttendance.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "EmployeeName", .DataPropertyName = "EmployeeName", .HeaderText = "اسم الموظف", .FillWeight = 130, .ReadOnly = True})
            dgvAttendance.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "Status", .DataPropertyName = "Status", .HeaderText = "الحالة", .FillWeight = 85, .ReadOnly = True})
            dgvAttendance.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "CheckInTime", .DataPropertyName = "CheckInTime", .HeaderText = "وقت الحضور", .FillWeight = 95, .ReadOnly = True})
            dgvAttendance.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "CheckOutTime", .DataPropertyName = "CheckOutTime", .HeaderText = "وقت الانصراف", .FillWeight = 95, .ReadOnly = True})
            dgvAttendance.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "WorkHours", .DataPropertyName = "WorkHours", .HeaderText = "ساعات العمل", .FillWeight = 75, .ReadOnly = True, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N1"}})
            dgvAttendance.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "Notes", .DataPropertyName = "Notes", .HeaderText = "ملاحظات", .FillWeight = 110, .ReadOnly = True})

            ' Action buttons (rendered beautifully via CellPainting)
            Dim btnInCol As New DataGridViewButtonColumn With {
                .Name = "ColCheckIn",
                .HeaderText = "تسجيل حضور",
                .Text = "حضور الآن",
                .UseColumnTextForButtonValue = True,
                .FillWeight = 85,
                .FlatStyle = FlatStyle.Flat
            }
            Dim btnOutCol As New DataGridViewButtonColumn With {
                .Name = "ColCheckOut",
                .HeaderText = "تسجيل انصراف",
                .Text = "انصراف الآن",
                .UseColumnTextForButtonValue = True,
                .FillWeight = 85,
                .FlatStyle = FlatStyle.Flat
            }
            Dim btnAbsentCol As New DataGridViewButtonColumn With {
                .Name = "ColAbsent",
                .HeaderText = "تسجيل غياب",
                .Text = "تسجيل غياب",
                .UseColumnTextForButtonValue = True,
                .FillWeight = 80,
                .FlatStyle = FlatStyle.Flat
            }

            Dim btnEditCol As New DataGridViewButtonColumn With {
                .Name = "ColEditAttendance",
                .HeaderText = "تعديل إداري",
                .Text = "تعديل",
                .UseColumnTextForButtonValue = True,
                .FillWeight = 80,
                .FlatStyle = FlatStyle.Flat
            }

            dgvAttendance.Columns.Add(btnInCol)
            dgvAttendance.Columns.Add(btnOutCol)
            dgvAttendance.Columns.Add(btnAbsentCol)
            dgvAttendance.Columns.Add(btnEditCol)

            dgvAttendance.DataSource = attList

            ' Stats
            Dim presentCount = attList.FindAll(Function(x) x.Status = "حاضر").Count
            Dim absentCount = attList.FindAll(Function(x) x.Status = "غائب").Count
            Dim lateCount = attList.FindAll(Function(x) x.Status = "متأخر").Count
            Dim notRecorded = attList.FindAll(Function(x) x.Status = "لم يسجل").Count
            lblAttendanceStats.Text = $"حاضر: {presentCount}  |  غائب: {absentCount}  |  متأخر: {lateCount}  |  لم يسجل: {notRecorded}"
        End Sub

        Private Sub OnAttendanceCellPainting(sender As Object, e As DataGridViewCellPaintingEventArgs)
            If e.RowIndex < 0 Then Return

            Dim colName = dgvAttendance.Columns(e.ColumnIndex).Name
            If colName = "ColCheckIn" OrElse colName = "ColCheckOut" OrElse colName = "ColAbsent" OrElse colName = "ColEditAttendance" Then
                e.PaintBackground(e.CellBounds, True)

                Dim btnRect = New Rectangle(e.CellBounds.X + 4, e.CellBounds.Y + 4, e.CellBounds.Width - 8, e.CellBounds.Height - 8)
                Dim bgCol = ThemeManager.AmberGlow
                Dim fgCol = ThemeManager.TextDarkOnAccent
                Dim btnText = "حضور الآن"

                If colName = "ColCheckOut" Then
                    bgCol = ThemeManager.SurfaceLight
                    fgCol = ThemeManager.TextColor
                    btnText = "انصراف الآن"
                ElseIf colName = "ColAbsent" Then
                    bgCol = ThemeManager.DangerColor
                    fgCol = Color.White
                    btnText = "تسجيل غياب"
                ElseIf colName = "ColEditAttendance" Then
                    bgCol = ThemeManager.SurfaceElevated
                    fgCol = ThemeManager.TextColor
                    btnText = "تعديل"
                End If

                Using brBg As New SolidBrush(bgCol),
                      brText As New SolidBrush(fgCol),
                      sf As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}

                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                    Using path = GetRoundedRectPath(btnRect, 4)
                        e.Graphics.FillPath(brBg, path)
                    End Using
                    e.Graphics.DrawString(btnText, KufamFontManager.GetSemiBold(9.5F), brText, btnRect, sf)
                End Using

                e.Handled = True
            End If
        End Sub

        Private Function GetRoundedRectPath(rect As Rectangle, radius As Integer) As GraphicsPath
            Dim path As New GraphicsPath()
            Dim d = radius * 2
            path.AddArc(rect.X, rect.Y, d, d, 180, 90)
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90)
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90)
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90)
            path.CloseFigure()
            Return path
        End Function

        Private Sub OnAttendanceCellActionClicked(sender As Object, e As DataGridViewCellEventArgs)
            If e.RowIndex < 0 Then Return
            Dim row = dgvAttendance.Rows(e.RowIndex)
            Dim empId = Convert.ToInt32(row.Cells("EmployeeId").Value)
            Dim selDate = dtpAttendanceDate.Value.ToString("yyyy-MM-dd")

            Dim colName = dgvAttendance.Columns(e.ColumnIndex).Name

            If colName = "ColEditAttendance" Then
                OpenAttendanceEditModal(empId, selDate, row.Cells("EmployeeName").Value.ToString())
                Return
            End If

            If Not CanManageAttendance Then
                MessageBox.Show("عفواً، لا تملك صلاحية تسجيل الحضور والانصراف.", "صلاحية غير كافية", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            If colName = "ColCheckIn" Then
                _repo.RecordQuickCheckIn(empId, selDate)
                LoadAttendanceGrid()
            ElseIf colName = "ColCheckOut" Then
                _repo.RecordQuickCheckOut(empId, selDate)
                LoadAttendanceGrid()
            ElseIf colName = "ColAbsent" Then
                Dim att = New EmployeeAttendance With {
                    .EmployeeId = empId,
                    .AttendanceDate = selDate,
                    .Status = "غائب",
                    .WorkHours = 0.0,
                    .Notes = "غياب مسجل"
                }
                _repo.SaveAttendance(att)
                LoadAttendanceGrid()
            End If
        End Sub

        Private Sub OnAttendanceGridDoubleClicked(sender As Object, e As DataGridViewCellEventArgs)
            If e.RowIndex < 0 Then Return
            Dim row = dgvAttendance.Rows(e.RowIndex)
            Dim empId = Convert.ToInt32(row.Cells("EmployeeId").Value)
            Dim selDate = dtpAttendanceDate.Value.ToString("yyyy-MM-dd")
            OpenAttendanceEditModal(empId, selDate, row.Cells("EmployeeName").Value.ToString())
        End Sub

        Private Sub OpenAttendanceEditModal(empId As Integer, selDate As String, empName As String)
            If Not CanEditAttendance Then
                MessageBox.Show("عفواً، تعديل أوقات وساعات الحضور والانصراف السابقة متاح فقط لمدير النظام أو المشرف المسؤول.", "صلاحية خاصة بالمدير", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim attList = _repo.GetAttendanceForDate(selDate)
            Dim currentAtt = attList.Find(Function(x) x.EmployeeId = empId)
            If currentAtt Is Nothing Then
                currentAtt = New EmployeeAttendance With {
                    .EmployeeId = empId,
                    .EmployeeName = empName,
                    .AttendanceDate = selDate,
                    .Status = "لم يسجل"
                }
            End If

            Using frm As New FrmAttendanceEditModal(currentAtt)
                If frm.ShowDialog() = DialogResult.OK Then
                    LoadAttendanceGrid()
                End If
            End Using
        End Sub

        Private Sub OnMarkAllPresentClicked(sender As Object, e As EventArgs)
            Dim selDate = dtpAttendanceDate.Value.ToString("yyyy-MM-dd")
            Dim res = MessageBox.Show($"هل ترغب في تسجيل حضور جميع الموظفين النشطين لتاريخ ({selDate}) دفعة واحدة؟", "تأكيد الحضور الجماعي", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            If res = DialogResult.Yes Then
                _repo.MarkAllPresent(selDate)
                LoadAttendanceGrid()
                MessageBox.Show("تم تسجيل حضور الكل بنجاح!", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        End Sub

        ' =========================================================================
        ' TAB 3: ADVANCES (سلف الموظفين)
        ' =========================================================================

        Private Sub BuildAdvancesTab(container As Panel)
            pnlAdvancesContent = New Panel With {.Dock = DockStyle.Fill, .Visible = False, .BackColor = Color.Transparent}

            ' Entry Form Card (Top)
            Dim grpAdvForm As New Panel With {
                .Dock = DockStyle.Top,
                .Height = 135,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(16, 10, 16, 12),
                .Margin = New Padding(0, 0, 0, 10)
            }

            Dim lblAdvTitle As New Label With {
                .Dock = DockStyle.Top,
                .Height = 28,
                .Text = "صرف وتسجيل سلفة جديدة لموظف:",
                .Font = KufamFontManager.GetBold(12.0F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleLeft
            }

            ' TableLayout for perfect alignment and zero clipping
            Dim tblAdv As New TableLayoutPanel With {
                .Dock = DockStyle.Top,
                .Height = 76,
                .ColumnCount = 6,
                .RowCount = 2,
                .RightToLeft = RightToLeft.Yes,
                .Padding = New Padding(0, 4, 0, 0)
            }
            tblAdv.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 16.0F)) ' Type: Advance vs Penalty
            tblAdv.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 18.0F)) ' Employee
            tblAdv.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 15.0F)) ' Date
            tblAdv.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 12.0F)) ' Amount
            tblAdv.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 21.0F)) ' Notes
            tblAdv.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 18.0F)) ' Action Button
            tblAdv.RowStyles.Add(New RowStyle(SizeType.Absolute, 26.0F))      ' Labels
            tblAdv.RowStyles.Add(New RowStyle(SizeType.Absolute, 44.0F))      ' Controls

            ' Row 0: Labels
            Dim lblType As New Label With {.Text = "نوع العملية:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.0F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleLeft}
            Dim lblE As New Label With {.Text = "الموظف:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.0F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleLeft}
            Dim lblD As New Label With {.Text = "التاريخ:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.0F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleLeft}
            Dim lblA As New Label With {.Text = "المبلغ (ج.م):", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.0F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleLeft}
            Dim lblN As New Label With {.Text = "البيان / ملاحظات:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.0F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleLeft}
            chkAdvAsExpense = New CheckBox With {.Text = "صرف نقدي من الدرج", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetSemiBold(9.0F), .ForeColor = ThemeManager.TextColor, .Checked = True}

            tblAdv.Controls.Add(lblType, 0, 0)
            tblAdv.Controls.Add(lblE, 1, 0)
            tblAdv.Controls.Add(lblD, 2, 0)
            tblAdv.Controls.Add(lblA, 3, 0)
            tblAdv.Controls.Add(lblN, 4, 0)
            tblAdv.Controls.Add(chkAdvAsExpense, 5, 0)

            ' Row 1: Inputs
            ' 0. Type Dropdown
            Dim pnlTypeWrapper As New Panel With {.Dock = DockStyle.Fill, .Height = 36, .Padding = New Padding(4, 5, 4, 4)}
            UIStyleHelper.ApplyPillContainerStyle(pnlTypeWrapper, 8)
            cboAdvType = New ComboBox With {
                .Dock = DockStyle.Fill,
                .Font = KufamFontManager.GetRegular(10.0F),
                .BackColor = ThemeManager.Surface,
                .ForeColor = ThemeManager.TextColor,
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .FlatStyle = FlatStyle.Flat,
                .RightToLeft = RightToLeft.Yes
            }
            cboAdvType.Items.AddRange(New String() {"سلفة نقدية", "خصم / جزاء إداري"})
            cboAdvType.SelectedIndex = 0
            AddHandler cboAdvType.SelectedIndexChanged, Sub()
                If cboAdvType.SelectedIndex = 1 Then
                    ' Penalty / Deduction mode
                    chkAdvAsExpense.Checked = False
                    chkAdvAsExpense.Enabled = False
                    btnSaveAdv.Text = "تسجيل الخصم"
                    txtAdvNotes.Text = "خصم / جزاء إداري على الراتب"
                    lblAdvTitle.Text = "تسجيل خصم أو جزاء مالي على موظف (يُخصم من الراتب):"
                Else
                    ' Cash advance mode
                    chkAdvAsExpense.Enabled = True
                    chkAdvAsExpense.Checked = True
                    btnSaveAdv.Text = "صرف السلفة"
                    txtAdvNotes.Text = "سلفة على حساب الراتب"
                    lblAdvTitle.Text = "صرف وتسجيل سلفة جديدة لموظف:"
                End If
            End Sub
            pnlTypeWrapper.Controls.Add(cboAdvType)
            tblAdv.Controls.Add(pnlTypeWrapper, 0, 1)

            ' 1. Employee Dropdown with container
            Dim pnlCboWrapper As New Panel With {.Dock = DockStyle.Fill, .Height = 36, .Padding = New Padding(4, 5, 4, 4)}
            UIStyleHelper.ApplyPillContainerStyle(pnlCboWrapper, 8)
            cboAdvEmployee = New ComboBox With {
                .Dock = DockStyle.Fill,
                .Font = KufamFontManager.GetRegular(10.0F),
                .BackColor = ThemeManager.Surface,
                .ForeColor = ThemeManager.TextColor,
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .FlatStyle = FlatStyle.Flat,
                .RightToLeft = RightToLeft.Yes
            }
            pnlCboWrapper.Controls.Add(cboAdvEmployee)
            tblAdv.Controls.Add(pnlCboWrapper, 1, 1)

            ' 2. Date Picker
            dtpAdvDate = New ZexDatePicker With {.Dock = DockStyle.Fill, .Height = 40, .CornerRadius = 10, .Value = DateTime.Today}
            tblAdv.Controls.Add(dtpAdvDate, 2, 1)

            ' 3. Amount Box
            txtAdvAmount = New ZexInputBox With {.Dock = DockStyle.Fill, .Height = 40, .CornerRadius = 10, .Text = "200", .Placeholder = "200"}
            tblAdv.Controls.Add(txtAdvAmount, 3, 1)

            ' 4. Notes Box
            txtAdvNotes = New ZexInputBox With {.Dock = DockStyle.Fill, .Height = 40, .CornerRadius = 10, .Text = "سلفة على حساب الراتب", .Placeholder = "ملاحظات..."}
            tblAdv.Controls.Add(txtAdvNotes, 4, 1)

            ' 5. Save Button
            btnSaveAdv = New Button With {.Dock = DockStyle.Fill, .Height = 40, .Text = "صرف السلفة", .Font = KufamFontManager.GetBold(10.5F)}
            UIStyleHelper.ApplyPillButton(btnSaveAdv, ThemeManager.Accent, Color.White, 50)
            AddHandler btnSaveAdv.Click, AddressOf OnSaveAdvanceClicked
            tblAdv.Controls.Add(btnSaveAdv, 5, 1)

            grpAdvForm.Controls.Add(tblAdv)
            grpAdvForm.Controls.Add(lblAdvTitle)
            tblAdv.BringToFront()

            ' Filter & Grid Container
            Dim pnlAdvGrid As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(0, 10, 0, 0), .BackColor = Color.Transparent}

            Dim pnlFilter As New Panel With {.Dock = DockStyle.Top, .Height = 52, .BackColor = ThemeManager.Surface, .Padding = New Padding(14, 8, 14, 8)}
            Dim flowFilter As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .RightToLeft = RightToLeft.Yes, .FlowDirection = FlowDirection.LeftToRight}

            Dim lblFilterEmp = New Label With {.Text = "فلترة حسب الموظف:", .Font = KufamFontManager.GetBold(10.5F), .ForeColor = ThemeManager.TextColor, .Width = 140, .Height = 34, .TextAlign = ContentAlignment.MiddleRight}
            Dim pnlFilterEmpWrapper As New Panel With {.Width = 180, .Height = 34, .Padding = New Padding(4, 5, 4, 4), .Margin = New Padding(4, 0, 14, 0)}
            UIStyleHelper.ApplyPillContainerStyle(pnlFilterEmpWrapper, 8)
            cboFilterAdvEmployee = New ComboBox With {.Dock = DockStyle.Fill, .Font = KufamFontManager.GetRegular(10.0F), .BackColor = ThemeManager.Surface, .ForeColor = ThemeManager.TextColor, .DropDownStyle = ComboBoxStyle.DropDownList, .FlatStyle = FlatStyle.Flat, .RightToLeft = RightToLeft.Yes}
            AddHandler cboFilterAdvEmployee.SelectedIndexChanged, Sub() LoadAdvancesData()
            pnlFilterEmpWrapper.Controls.Add(cboFilterAdvEmployee)

            Dim lblFilterStatus = New Label With {.Text = "الحالة:", .Font = KufamFontManager.GetBold(10.5F), .ForeColor = ThemeManager.TextColor, .Width = 55, .Height = 34, .TextAlign = ContentAlignment.MiddleRight}
            Dim pnlFilterStatusWrapper As New Panel With {.Width = 170, .Height = 34, .Padding = New Padding(4, 5, 4, 4), .Margin = New Padding(4, 0, 14, 0)}
            UIStyleHelper.ApplyPillContainerStyle(pnlFilterStatusWrapper, 8)
            cboFilterAdvStatus = New ComboBox With {.Dock = DockStyle.Fill, .Font = KufamFontManager.GetRegular(10.0F), .BackColor = ThemeManager.Surface, .ForeColor = ThemeManager.TextColor, .DropDownStyle = ComboBoxStyle.DropDownList, .FlatStyle = FlatStyle.Flat, .RightToLeft = RightToLeft.Yes}
            cboFilterAdvStatus.Items.AddRange(New String() {"الكل", "سلف معلقة (لم تخصم)", "سلف تم خصمها"})
            cboFilterAdvStatus.SelectedIndex = 1 ' Default pending
            AddHandler cboFilterAdvStatus.SelectedIndexChanged, Sub() LoadAdvancesData()
            pnlFilterStatusWrapper.Controls.Add(cboFilterAdvStatus)

            flowFilter.Controls.Add(lblFilterEmp)
            flowFilter.Controls.Add(pnlFilterEmpWrapper)
            flowFilter.Controls.Add(lblFilterStatus)
            flowFilter.Controls.Add(pnlFilterStatusWrapper)
            pnlFilter.Controls.Add(flowFilter)

            lblAdvancesSummary = New Label With {
                .Dock = DockStyle.Top,
                .Height = 30,
                .Font = KufamFontManager.GetBold(11.5F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleRight,
                .Text = "إجمالي السلف المعلقة: 0 ج.م"
            }

            dgvAdvances = New DataGridView With {
                .Dock = DockStyle.Fill,
                .AllowUserToAddRows = False,
                .AllowUserToDeleteRows = False,
                .ReadOnly = True,
                .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                .BackgroundColor = ThemeManager.Background,
                .RightToLeft = RightToLeft.Yes
            }
            UIStyleHelper.ApplyDataGridStyle(dgvAdvances)
            AddHandler dgvAdvances.CellContentClick, AddressOf OnAdvancesCellActionClicked
            AddHandler dgvAdvances.CellPainting, AddressOf OnAdvancesCellPainting

            pnlAdvGrid.Controls.Add(dgvAdvances)
            pnlAdvGrid.Controls.Add(lblAdvancesSummary)
            pnlAdvGrid.Controls.Add(pnlFilter)
            lblAdvancesSummary.SendToBack()
            pnlFilter.SendToBack()
            dgvAdvances.BringToFront()

            ' Explicit Safe Docking Hierarchy
            pnlAdvancesContent.Controls.Add(pnlAdvGrid)
            pnlAdvancesContent.Controls.Add(grpAdvForm)
            grpAdvForm.SendToBack()
            pnlAdvGrid.BringToFront()

            container.Controls.Add(pnlAdvancesContent)
        End Sub

        Private Sub OnAdvancesCellPainting(sender As Object, e As DataGridViewCellPaintingEventArgs)
            If e.RowIndex < 0 Then Return
            If dgvAdvances.Columns(e.ColumnIndex).Name = "ColDeleteAdv" Then
                e.PaintBackground(e.CellBounds, True)
                Dim btnRect = New Rectangle(e.CellBounds.X + 4, e.CellBounds.Y + 4, e.CellBounds.Width - 8, e.CellBounds.Height - 8)
                Using brBg As New SolidBrush(ThemeManager.DangerColor),
                      brText As New SolidBrush(ThemeManager.TextColor),
                      sf As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                    Using path = GetRoundedRectPath(btnRect, 4)
                        e.Graphics.FillPath(brBg, path)
                    End Using
                    e.Graphics.DrawString("إلغاء السلفة", KufamFontManager.GetSemiBold(9.5F), brText, btnRect, sf)
                End Using
                e.Handled = True
            End If
        End Sub

        Private Sub LoadAdvancesData()
            ' Populate Combos
            Dim emps = _repo.GetAllEmployees(activeOnly:=True)

            If cboAdvEmployee.Items.Count = 0 Then
                cboAdvEmployee.DisplayMember = "Name"
                cboAdvEmployee.ValueMember = "Id"
                cboAdvEmployee.DataSource = New List(Of Employee)(emps)
            End If

            If cboFilterAdvEmployee.Items.Count = 0 Then
                cboFilterAdvEmployee.Items.Add("جميع الموظفين")
                For Each e In emps
                    cboFilterAdvEmployee.Items.Add(e.Name)
                Next
                cboFilterAdvEmployee.SelectedIndex = 0
            End If

            ' Filter parameters
            Dim empIdFilter As Integer? = Nothing
            If cboFilterAdvEmployee.SelectedIndex > 0 Then
                Dim selectedName = cboFilterAdvEmployee.SelectedItem.ToString()
                Dim matched = emps.Find(Function(x) x.Name = selectedName)
                If matched IsNot Nothing Then empIdFilter = matched.Id
            End If

            Dim pendingOnly As Boolean = (cboFilterAdvStatus.SelectedIndex = 1)
            Dim list = _repo.GetAdvances(employeeId:=empIdFilter, pendingOnly:=pendingOnly)

            If cboFilterAdvStatus.SelectedIndex = 2 Then
                list = list.FindAll(Function(x) x.IsDeducted)
            End If

            dgvAdvances.DataSource = Nothing
            dgvAdvances.Columns.Clear()
            dgvAdvances.AutoGenerateColumns = False

            dgvAdvances.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "Id", .DataPropertyName = "Id", .HeaderText = "رقم السلفة", .FillWeight = 50})
            dgvAdvances.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "EmployeeName", .DataPropertyName = "EmployeeName", .HeaderText = "اسم الموظف", .FillWeight = 120})
            dgvAdvances.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "AdvanceDate", .DataPropertyName = "AdvanceDate", .HeaderText = "التاريخ", .FillWeight = 90})
            dgvAdvances.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "Amount", .DataPropertyName = "Amount", .HeaderText = "المبلغ (ج.م)", .FillWeight = 90, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0"}})
            dgvAdvances.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "Notes", .DataPropertyName = "Notes", .HeaderText = "البيان / ملاحظات", .FillWeight = 160})
            dgvAdvances.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "StatusStr", .HeaderText = "حالة الخصم", .FillWeight = 100})

            Dim delCol As New DataGridViewButtonColumn With {
                .Name = "ColDeleteAdv",
                .HeaderText = "إجراء",
                .Text = "إلغاء السلفة",
                .UseColumnTextForButtonValue = True,
                .FillWeight = 85,
                .FlatStyle = FlatStyle.Flat
            }
            dgvAdvances.Columns.Add(delCol)

            dgvAdvances.DataSource = list

            ' Populate StatusStr
            Dim totalPending As Double = 0.0
            Dim totalAll As Double = 0.0
            For i As Integer = 0 To list.Count - 1
                Dim adv = list(i)
                totalAll += adv.Amount
                If Not adv.IsDeducted Then
                    totalPending += adv.Amount
                    dgvAdvances.Rows(i).Cells("StatusStr").Value = "⏳ معلقة (لم تخصم)"
                Else
                    dgvAdvances.Rows(i).Cells("StatusStr").Value = "تم الخصم من الراتب"
                End If
            Next

            lblAdvancesSummary.Text = $"إجمالي السلف المعلقة المطلوب خصمها: {totalPending:N0} ج.م  |  إجمالي السلف المعروضة: {totalAll:N0} ج.م"
        End Sub

        Private Sub OnSaveAdvanceClicked(sender As Object, e As EventArgs)
            If cboAdvEmployee.SelectedItem Is Nothing Then
                MessageBox.Show("يرجى اختيار الموظف أولاً.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim amount As Double = 0.0
            If Not Double.TryParse(txtAdvAmount.Text, amount) OrElse amount <= 0 Then
                MessageBox.Show("يرجى إدخال مبلغ صحيح أكبر من صفر.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtAdvAmount.Focus()
                Return
            End If

            Dim selectedEmp = CType(cboAdvEmployee.SelectedItem, Employee)
            Dim advDate = dtpAdvDate.Value.ToString("yyyy-MM-dd")
            Dim isPenalty As Boolean = (cboAdvType IsNot Nothing AndAlso cboAdvType.SelectedIndex = 1)
            Dim userNotes = txtAdvNotes.Text.Trim()
            If isPenalty AndAlso Not userNotes.StartsWith("[خصم/جزاء]") Then
                userNotes = "[خصم/جزاء] " & userNotes
            End If

            Dim adv As New EmployeeAdvance With {
                .EmployeeId = selectedEmp.Id,
                .EmployeeName = selectedEmp.Name,
                .AdvanceDate = advDate,
                .Amount = amount,
                .Notes = userNotes,
                .IsDeducted = False
            }

            Try
                Dim shiftId = If(AuthService.CurrentShift IsNot Nothing AndAlso AuthService.CurrentShift.Status = ShiftStatus.OPEN, AuthService.CurrentShift.Id, 0)
                Dim userId = If(AuthService.CurrentUser IsNot Nothing, AuthService.CurrentUser.Id, 1)

                _repo.SaveAdvance(adv, createExpense:=chkAdvAsExpense.Checked, currentShiftId:=shiftId, currentUserId:=userId)

                If isPenalty Then
                    MessageBox.Show($"تم تسجيل خصم/جزاء إداري بقيمة {amount:N0} ج.م على الموظف ({selectedEmp.Name}) بنجاح!" & vbCrLf & "سيتم خصمه تلقائياً عند اعتماد واحتساب راتب الشهر في مسير الرواتب.", "تم تسجيل الخصم", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    txtAdvNotes.Text = "خصم / جزاء إداري على الراتب"
                Else
                    MessageBox.Show($"تم تسجيل وصرف سلفة بقيمة {amount:N0} ج.م للموظف ({selectedEmp.Name}) بنجاح!", "نجاح الصرف", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    txtAdvNotes.Text = "سلفة على حساب الراتب"
                End If

                txtAdvAmount.Text = "200"
                LoadAdvancesData()
            Catch ex As Exception
                MessageBox.Show($"تعذر تسجيل العملية: {ex.Message}", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub OnAdvancesCellActionClicked(sender As Object, e As DataGridViewCellEventArgs)
            If e.RowIndex < 0 Then Return
            If dgvAdvances.Columns(e.ColumnIndex).Name = "ColDeleteAdv" Then
                Dim row = dgvAdvances.Rows(e.RowIndex)
                Dim advId = Convert.ToInt32(row.Cells("Id").Value)
                Dim empName = row.Cells("EmployeeName").Value.ToString()
                Dim amt = Convert.ToDouble(row.Cells("Amount").Value)

                Dim confirmRes = MessageBox.Show($"هل أنت متأكد من إلغاء وحذف سلفة الموظف ({empName}) بقيمة {amt:N0} ج.م؟", "تأكيد الإلغاء", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                If confirmRes = DialogResult.Yes Then
                    Dim ok = _repo.DeleteAdvance(advId)
                    If ok Then
                        MessageBox.Show("تم حذف السلفة بنجاح.", "تم الإلغاء", MessageBoxButtons.OK, MessageBoxIcon.Information)
                        LoadAdvancesData()
                    Else
                        MessageBox.Show("لا يمكن حذف هذه السلفة لأنه تم خصمها بالفعل من راتب مصروف.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    End If
                End If
            End If
        End Sub

        ' =========================================================================
        ' TAB 4: PAYROLL, COMMISSIONS & SETTLEMENTS
        ' =========================================================================

        Private Sub BuildPayrollTab(container As Panel)
            pnlPayrollContent = New Panel With {.Dock = DockStyle.Fill, .Visible = False, .BackColor = Color.Transparent}

            ' Top Month Selector Bar
            Dim pnlMonthBar As New Panel With {
                .Dock = DockStyle.Top,
                .Height = 65,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(14, 12, 14, 12)
            }

            Dim flowMonth As New FlowLayoutPanel With {
                .Dock = DockStyle.Fill,
                .RightToLeft = RightToLeft.Yes,
                .FlowDirection = FlowDirection.LeftToRight,
                .WrapContents = False
            }

            flowMonth.Controls.Add(New Label With {.Text = "شهر مسير الرواتب:", .Font = KufamFontManager.GetBold(11.0F), .ForeColor = ThemeManager.TextColor, .Width = 140, .TextAlign = ContentAlignment.MiddleRight})
            dtpPayrollMonth = New DateTimePicker With {
                .Width = 160,
                .Font = KufamFontManager.GetRegular(11.0F),
                .CustomFormat = "yyyy-MM",
                .Format = DateTimePickerFormat.Custom,
                .Value = DateTime.Today
            }
            AddHandler dtpPayrollMonth.ValueChanged, Sub() LoadPayrollSummary()

            btnCalcPayroll = New Button With {
                .Width = 220,
                .Height = 38,
                .Text = "احتساب مسير رواتب الشهر",
                .Font = KufamFontManager.GetBold(11.5F),
                .Margin = New Padding(12, 0, 12, 0)
            }
            UIStyleHelper.ApplyPillButton(btnCalcPayroll, ThemeManager.Accent, ThemeManager.TextDarkOnAccent, 50)
            AddHandler btnCalcPayroll.Click, Sub() LoadPayrollSummary()

            flowMonth.Controls.Add(dtpPayrollMonth)
            flowMonth.Controls.Add(btnCalcPayroll)
            pnlMonthBar.Controls.Add(flowMonth)

            ' Split Container: Top Grid = Calculation Summary / Bottom Grid = Paid History
            splitPayroll = New SplitContainer With {
                .Dock = DockStyle.Fill,
                .Orientation = Orientation.Horizontal,
                .SplitterDistance = 270,
                .Panel1MinSize = 160,
                .Panel2MinSize = 130
            }

            ' Panel 1: Monthly Calculation Grid
            Dim pnlP1 As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(0, 10, 0, 0), .BackColor = Color.Transparent}
            lblPayrollTotalSummary = New Label With {
                .Dock = DockStyle.Top,
                .Height = 30,
                .Font = KufamFontManager.GetBold(11.5F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleRight,
                .Text = "إجمالي الرواتب الأساسية: 0 ج.م | إجمالي العمولات: 0 ج.م | السلف المطلوب خصمها: 0 ج.م | صافي الرواتب: 0 ج.م"
            }

            dgvPayrollSummary = New DataGridView With {
                .Dock = DockStyle.Fill,
                .AllowUserToAddRows = False,
                .AllowUserToDeleteRows = False,
                .ReadOnly = True,
                .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                .BackgroundColor = ThemeManager.Background,
                .RightToLeft = RightToLeft.Yes
            }
            UIStyleHelper.ApplyDataGridStyle(dgvPayrollSummary)
            AddHandler dgvPayrollSummary.CellContentClick, AddressOf OnPayrollSummaryCellActionClicked
            AddHandler dgvPayrollSummary.CellPainting, AddressOf OnPayrollSummaryCellPainting

            pnlP1.Controls.Add(dgvPayrollSummary)
            pnlP1.Controls.Add(lblPayrollTotalSummary)
            lblPayrollTotalSummary.SendToBack()
            dgvPayrollSummary.BringToFront()
            splitPayroll.Panel1.Controls.Add(pnlP1)

            ' Panel 2: Paid Payrolls History
            Dim pnlP2 As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(0, 8, 0, 0), .BackColor = Color.Transparent}
            Dim lblHistTitle As New Label With {
                .Dock = DockStyle.Top,
                .Height = 28,
                .Font = KufamFontManager.GetBold(11.5F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleRight,
                .Text = "سجل الرواتب والمستحقات المعتمدة والمصروفة لهذا الشهر:"
            }

            dgvPaidHistory = New DataGridView With {
                .Dock = DockStyle.Fill,
                .AllowUserToAddRows = False,
                .AllowUserToDeleteRows = False,
                .ReadOnly = True,
                .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                .BackgroundColor = ThemeManager.Background,
                .RightToLeft = RightToLeft.Yes
            }
            UIStyleHelper.ApplyDataGridStyle(dgvPaidHistory)
            AddHandler dgvPaidHistory.CellContentClick, AddressOf OnPaidHistoryCellActionClicked
            AddHandler dgvPaidHistory.CellPainting, AddressOf OnPaidHistoryCellPainting

            pnlP2.Controls.Add(dgvPaidHistory)
            pnlP2.Controls.Add(lblHistTitle)
            lblHistTitle.SendToBack()
            dgvPaidHistory.BringToFront()
            splitPayroll.Panel2.Controls.Add(pnlP2)

            ' Explicit Safe Docking Hierarchy
            pnlPayrollContent.Controls.Add(splitPayroll)
            pnlPayrollContent.Controls.Add(pnlMonthBar)
            pnlMonthBar.SendToBack()
            splitPayroll.BringToFront()

            ' Responsive Split Ratio Handler
            AddHandler pnlPayrollContent.Resize, Sub()
                If pnlPayrollContent.Height > 380 Then
                    Try
                        splitPayroll.SplitterDistance = CInt(pnlPayrollContent.Height * 0.48)
                    Catch
                    End Try
                End If
            End Sub

            container.Controls.Add(pnlPayrollContent)
        End Sub

        Private Sub OnPayrollSummaryCellPainting(sender As Object, e As DataGridViewCellPaintingEventArgs)
            If e.RowIndex < 0 Then Return
            If dgvPayrollSummary.Columns(e.ColumnIndex).Name = "ColProcessPay" Then
                e.PaintBackground(e.CellBounds, True)
                Dim btnRect = New Rectangle(e.CellBounds.X + 4, e.CellBounds.Y + 4, e.CellBounds.Width - 8, e.CellBounds.Height - 8)
                Using brBg As New SolidBrush(ThemeManager.Accent),
                      brText As New SolidBrush(ThemeManager.TextDarkOnAccent),
                      sf As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                    Using path = GetRoundedRectPath(btnRect, 4)
                        e.Graphics.FillPath(brBg, path)
                    End Using
                    e.Graphics.DrawString("اعتماد وصرف", KufamFontManager.GetSemiBold(9.5F), brText, btnRect, sf)
                End Using
                e.Handled = True
            End If
        End Sub

        Private Sub OnPaidHistoryCellPainting(sender As Object, e As DataGridViewCellPaintingEventArgs)
            If e.RowIndex < 0 Then Return
            Dim colName = dgvPaidHistory.Columns(e.ColumnIndex).Name
            If colName = "ColPrintSlip" OrElse colName = "ColDeletePay" Then
                e.PaintBackground(e.CellBounds, True)
                Dim btnRect = New Rectangle(e.CellBounds.X + 3, e.CellBounds.Y + 4, e.CellBounds.Width - 6, e.CellBounds.Height - 8)
                Dim bgCol = ThemeManager.SurfaceLight
                Dim fgCol = ThemeManager.AmberGlow
                Dim btnText = "طباعة سند"

                If colName = "ColDeletePay" Then
                    bgCol = ThemeManager.DangerColor
                    fgCol = ThemeManager.TextColor
                    btnText = "تراجع"
                End If

                Using brBg As New SolidBrush(bgCol),
                      brText As New SolidBrush(fgCol),
                      sf As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                    Using path = GetRoundedRectPath(btnRect, 4)
                        e.Graphics.FillPath(brBg, path)
                    End Using
                    e.Graphics.DrawString(btnText, KufamFontManager.GetSemiBold(9.0F), brText, btnRect, sf)
                End Using
                e.Handled = True
            End If
        End Sub

        Private Sub LoadPayrollSummary()
            Dim ym = dtpPayrollMonth.Value.ToString("yyyy-MM")
            Dim summaries = _repo.GetAllEmployeesPayrollSummary(ym)
            Dim paidList = _repo.GetPayrollsForMonth(ym)

            ' 1. Master Calculation Grid
            dgvPayrollSummary.DataSource = Nothing
            dgvPayrollSummary.Columns.Clear()
            dgvPayrollSummary.AutoGenerateColumns = False

            dgvPayrollSummary.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "EmployeeId", .DataPropertyName = "EmployeeId", .HeaderText = "كود", .FillWeight = 40})
            dgvPayrollSummary.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "EmployeeName", .DataPropertyName = "EmployeeName", .HeaderText = "اسم الموظف", .FillWeight = 110})
            dgvPayrollSummary.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "JobTitle", .DataPropertyName = "JobTitle", .HeaderText = "المسمى الوظيفي", .FillWeight = 90})
            dgvPayrollSummary.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "BaseSalary", .DataPropertyName = "BaseSalary", .HeaderText = "الراتب الأساسي", .FillWeight = 85, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0"}})
            dgvPayrollSummary.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "TotalSalesAmount", .DataPropertyName = "TotalSalesAmount", .HeaderText = "مبيعات الموظف", .FillWeight = 85, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0"}})
            dgvPayrollSummary.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "TotalCommissions", .DataPropertyName = "TotalCommissions", .HeaderText = "العمولة المستحقة", .FillWeight = 85, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0"}})
            dgvPayrollSummary.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "TotalPendingAdvances", .DataPropertyName = "TotalPendingAdvances", .HeaderText = "سلف للخصم", .FillWeight = 80, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0"}})
            dgvPayrollSummary.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "SuggestedNetSalary", .DataPropertyName = "SuggestedNetSalary", .HeaderText = "صافي المستحق", .FillWeight = 95, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0", .Font = KufamFontManager.GetBold(11.0F)}})
            dgvPayrollSummary.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "DaysPresent", .DataPropertyName = "DaysPresent", .HeaderText = "حضور", .FillWeight = 50})

            Dim btnPayCol As New DataGridViewButtonColumn With {
                .Name = "ColProcessPay",
                .HeaderText = "إجراء الصرف",
                .Text = "اعتماد وصرف",
                .UseColumnTextForButtonValue = True,
                .FillWeight = 95,
                .FlatStyle = FlatStyle.Flat
            }
            dgvPayrollSummary.Columns.Add(btnPayCol)

            dgvPayrollSummary.DataSource = summaries

            ' Calculate Totals
            Dim totalBase As Double = 0.0
            Dim totalComm As Double = 0.0
            Dim totalAdv As Double = 0.0
            Dim totalNet As Double = 0.0
            For Each s In summaries
                totalBase += s.BaseSalary
                totalComm += s.TotalCommissions
                totalAdv += s.TotalPendingAdvances
                totalNet += s.SuggestedNetSalary
            Next
            lblPayrollTotalSummary.Text = $"الرواتب الأساسية: {totalBase:N0} ج.م  |  العمولات: {totalComm:N0} ج.م  |  سلف للخصم: {totalAdv:N0} ج.م  |  صافي الرواتب المستحقة: {totalNet:N0} ج.م"

            ' 2. Paid History Grid
            dgvPaidHistory.DataSource = Nothing
            dgvPaidHistory.Columns.Clear()
            dgvPaidHistory.AutoGenerateColumns = False

            dgvPaidHistory.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "Id", .DataPropertyName = "Id", .HeaderText = "رقم السند", .FillWeight = 50})
            dgvPaidHistory.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "EmployeeName", .DataPropertyName = "EmployeeName", .HeaderText = "اسم الموظف", .FillWeight = 110})
            dgvPaidHistory.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "PaymentDate", .DataPropertyName = "PaymentDate", .HeaderText = "تاريخ الصرف", .FillWeight = 85})
            dgvPaidHistory.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "BaseSalary", .DataPropertyName = "BaseSalary", .HeaderText = "الأساسي", .FillWeight = 75, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0"}})
            dgvPaidHistory.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "TotalCommission", .DataPropertyName = "TotalCommission", .HeaderText = "العمولة", .FillWeight = 75, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0"}})
            dgvPaidHistory.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "TotalBonuses", .DataPropertyName = "TotalBonuses", .HeaderText = "مكافآت", .FillWeight = 65, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0"}})
            dgvPaidHistory.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "TotalAdvances", .DataPropertyName = "TotalAdvances", .HeaderText = "سلف مخصومة", .FillWeight = 75, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0"}})
            dgvPaidHistory.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "TotalDeductions", .DataPropertyName = "TotalDeductions", .HeaderText = "استقطاعات", .FillWeight = 65, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0"}})
            dgvPaidHistory.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "PaidAmount", .DataPropertyName = "PaidAmount", .HeaderText = "الصافي المصروف", .FillWeight = 90, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "N0", .Font = KufamFontManager.GetBold(11.0F)}})
            dgvPaidHistory.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "PaymentMethod", .DataPropertyName = "PaymentMethod", .HeaderText = "طريقة الصرف", .FillWeight = 80})

            Dim btnPrintCol As New DataGridViewButtonColumn With {
                .Name = "ColPrintSlip",
                .HeaderText = "طباعة",
                .Text = "طباعة سند",
                .UseColumnTextForButtonValue = True,
                .FillWeight = 75,
                .FlatStyle = FlatStyle.Flat
            }
            Dim btnDelPayCol As New DataGridViewButtonColumn With {
                .Name = "ColDeletePay",
                .HeaderText = "إلغاء",
                .Text = "تراجع",
                .UseColumnTextForButtonValue = True,
                .FillWeight = 65,
                .FlatStyle = FlatStyle.Flat
            }
            dgvPaidHistory.Columns.Add(btnPrintCol)
            dgvPaidHistory.Columns.Add(btnDelPayCol)

            dgvPaidHistory.DataSource = paidList
        End Sub

        Private Sub OnPayrollSummaryCellActionClicked(sender As Object, e As DataGridViewCellEventArgs)
            If e.RowIndex < 0 Then Return
            If dgvPayrollSummary.Columns(e.ColumnIndex).Name = "ColProcessPay" Then
                Dim row = dgvPayrollSummary.Rows(e.RowIndex)
                Dim empId = Convert.ToInt32(row.Cells("EmployeeId").Value)
                Dim ym = dtpPayrollMonth.Value.ToString("yyyy-MM-dd").Substring(0, 7)

                Dim emp = _repo.GetEmployeeById(empId)
                Dim summaryList = _repo.GetAllEmployeesPayrollSummary(ym)
                Dim summary = summaryList.Find(Function(x) x.EmployeeId = empId)

                If emp IsNot Nothing AndAlso summary IsNot Nothing Then
                    Using modal As New FrmProcessSalaryModal(emp, summary, ym)
                        If modal.ShowDialog(Me) = DialogResult.OK Then
                            LoadPayrollSummary()
                        End If
                    End Using
                End If
            End If
        End Sub

        Private Sub OnPaidHistoryCellActionClicked(sender As Object, e As DataGridViewCellEventArgs)
            If e.RowIndex < 0 Then Return
            Dim row = dgvPaidHistory.Rows(e.RowIndex)
            Dim pId = Convert.ToInt32(row.Cells("Id").Value)
            Dim ym = dtpPayrollMonth.Value.ToString("yyyy-MM")
            Dim paidList = _repo.GetPayrollsForMonth(ym)
            Dim currentPay = paidList.Find(Function(x) x.Id = pId)
            If currentPay Is Nothing Then Return

            Dim colName = dgvPaidHistory.Columns(e.ColumnIndex).Name
            If colName = "ColPrintSlip" Then
                Dim emp = _repo.GetEmployeeById(currentPay.EmployeeId)
                ReceiptPrinter.PrintSalarySlip(currentPay, emp)
            ElseIf colName = "ColDeletePay" Then
                Dim confirmRes = MessageBox.Show($"هل أنت متأكد من التراجع عن صرف هذا الراتب للموظف ({currentPay.EmployeeName})؟{vbCrLf}سيتم إعادة السلف المخصومة إلى حالة (معلقة).", "تأكيد التراجع", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
                If confirmRes = DialogResult.Yes Then
                    _repo.DeletePayroll(pId)
                    MessageBox.Show("تم التراجع عن صرف الراتب بنجاح.", "تم التراجع", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    LoadPayrollSummary()
                End If
            End If
        End Sub

    
        Private Sub OnDeleteEmployeeClicked(sender As Object, e As EventArgs)
            If Not CanManageEmployees Then
                MessageBox.Show("عفواً، لا تملك صلاحية حذف موظف من الكادر.", "صلاحية غير كافية", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            If _selectedEmpId <= 0 Then
                MessageBox.Show("يرجى تحديد موظف من الجدول لحذفه أولاً.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Dim empName = txtEmpName.Text.Trim()
            Dim res = MessageBox.Show($"هل أنت متأكد من رغبتك في حذف الموظف '{empName}'؟", "تأكيد حذف موظف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
            If res = DialogResult.Yes Then
                Try
                    _repo.DeleteEmployee(_selectedEmpId)
                    MessageBox.Show("تم حذف الموظف بنجاح.", "تم الحذف", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    ClearEmployeeForm(Nothing, EventArgs.Empty)
                    LoadEmployeesGrid()
                Catch ex As Exception
                    MessageBox.Show("حدث خطأ أثناء حذف الموظف: " & ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End If
        End Sub

End Class

End Namespace
