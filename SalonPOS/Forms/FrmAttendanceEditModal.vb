Imports System
Imports System.Drawing
Imports System.Windows.Forms
Imports SalonPOS.Data.Repositories
Imports SalonPOS.Helpers
Imports SalonPOS.Models

Namespace SalonPOS.Forms

    Public Class FrmAttendanceEditModal
        Inherits Form

        Private _att As EmployeeAttendance
        Private _repo As New EmployeeHRRepository()

        Private lblEmpInfo As Label
        Private cboStatus As ComboBox
        Private chkCheckIn As CheckBox
        Private dtpCheckIn As DateTimePicker
        Private chkCheckOut As CheckBox
        Private dtpCheckOut As DateTimePicker
        Private txtWorkHours As TextBox
        Private btnCalcHours As Button
        Private txtNotes As TextBox
        Private btnSave As Button
        Private btnDelete As Button
        Private btnCancel As Button

        Public Sub New(att As EmployeeAttendance)
            _att = att
            UIStyleHelper.ApplyFormDefaults(Me)
            Me.Text = "تعديل سجل الحضور والانصراف"
            Me.Size = New Size(540, 560)
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.StartPosition = FormStartPosition.CenterParent
            Me.BackColor = ThemeManager.Background

            InitializeLayout()
            LoadData()
        End Sub

        Private Sub InitializeLayout()
            Me.Controls.Clear()

            ' 1. Header Banner
            Dim pnlHeader As New Panel With {
                .Dock = DockStyle.Top,
                .Height = 70,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(16, 12, 16, 12)
            }

            lblEmpInfo = New Label With {
                .Dock = DockStyle.Fill,
                .Font = KufamFontManager.GetBold(12.5F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleRight,
                .Text = $"الموظف: {_att.EmployeeName}  |  التاريخ: {_att.AttendanceDate}"
            }
            pnlHeader.Controls.Add(lblEmpInfo)

            ' Divider
            Dim pnlDivider As New Panel With {
                .Dock = DockStyle.Top,
                .Height = 2,
                .BackColor = ThemeManager.BorderColor
            }

            ' 2. Form Body
            Dim pnlBody As New Panel With {
                .Dock = DockStyle.Fill,
                .Padding = New Padding(24, 18, 24, 18),
                .BackColor = ThemeManager.Background
            }

            Dim y As Integer = 10

            ' A. Status
            Dim lblStatusTitle As New Label With {
                .Text = "حالة الحضور:",
                .Font = KufamFontManager.GetBold(10.5F),
                .ForeColor = ThemeManager.TextColor,
                .Location = New Point(360, y),
                .Size = New Size(130, 26),
                .TextAlign = ContentAlignment.MiddleRight
            }
            cboStatus = New ComboBox With {
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .Font = KufamFontManager.GetBold(11.0F),
                .Location = New Point(30, y),
                .Size = New Size(320, 32),
                .BackColor = ThemeManager.Surface,
                .ForeColor = ThemeManager.TextColor,
                .FlatStyle = FlatStyle.Flat
            }
            cboStatus.Items.AddRange(New Object() {"حاضر", "متأخر", "غائب", "إجازة", "لم يسجل"})
            pnlBody.Controls.Add(lblStatusTitle)
            pnlBody.Controls.Add(cboStatus)
            y += 48

            ' B. Check-in Time
            chkCheckIn = New CheckBox With {
                .Text = "وقت الحضور:",
                .Font = KufamFontManager.GetBold(10.5F),
                .ForeColor = ThemeManager.TextColor,
                .Location = New Point(360, y),
                .Size = New Size(130, 26),
                .Checked = True
            }
            dtpCheckIn = New DateTimePicker With {
                .Format = DateTimePickerFormat.Custom,
                .CustomFormat = "hh:mm tt",
                .ShowUpDown = True,
                .Font = KufamFontManager.GetRegular(11.0F),
                .Location = New Point(30, y),
                .Size = New Size(320, 30),
                .CalendarMonthBackground = ThemeManager.Surface,
                .CalendarForeColor = ThemeManager.TextColor
            }
            AddHandler chkCheckIn.CheckedChanged, Sub() dtpCheckIn.Enabled = chkCheckIn.Checked
            pnlBody.Controls.Add(chkCheckIn)
            pnlBody.Controls.Add(dtpCheckIn)
            y += 48

            ' C. Check-out Time
            chkCheckOut = New CheckBox With {
                .Text = "وقت الانصراف:",
                .Font = KufamFontManager.GetBold(10.5F),
                .ForeColor = ThemeManager.TextColor,
                .Location = New Point(360, y),
                .Size = New Size(130, 26),
                .Checked = True
            }
            dtpCheckOut = New DateTimePicker With {
                .Format = DateTimePickerFormat.Custom,
                .CustomFormat = "hh:mm tt",
                .ShowUpDown = True,
                .Font = KufamFontManager.GetRegular(11.0F),
                .Location = New Point(30, y),
                .Size = New Size(320, 30),
                .CalendarMonthBackground = ThemeManager.Surface,
                .CalendarForeColor = ThemeManager.TextColor
            }
            AddHandler chkCheckOut.CheckedChanged, Sub() dtpCheckOut.Enabled = chkCheckOut.Checked
            pnlBody.Controls.Add(chkCheckOut)
            pnlBody.Controls.Add(dtpCheckOut)
            y += 48

            ' D. Work Hours & Auto Calculate
            Dim lblHoursTitle As New Label With {
                .Text = "ساعات العمل:",
                .Font = KufamFontManager.GetBold(10.5F),
                .ForeColor = ThemeManager.TextColor,
                .Location = New Point(360, y),
                .Size = New Size(130, 26),
                .TextAlign = ContentAlignment.MiddleRight
            }
            txtWorkHours = New TextBox With {
                .Font = KufamFontManager.GetBold(11.0F),
                .Location = New Point(180, y),
                .Size = New Size(170, 30),
                .BackColor = ThemeManager.Surface,
                .ForeColor = ThemeManager.TextColor,
                .BorderStyle = BorderStyle.FixedSingle,
                .Text = "0.0",
                .TextAlign = HorizontalAlignment.Center
            }
            UIStyleHelper.AttachEnglishDigitsNormalizer(txtWorkHours)

            btnCalcHours = New Button With {
                .Text = "احتساب الساعات",
                .Font = KufamFontManager.GetBold(9.5F),
                .Location = New Point(30, y),
                .Size = New Size(140, 30),
                .BackColor = ThemeManager.SurfaceElevated,
                .ForeColor = ThemeManager.TextColor,
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnCalcHours.FlatAppearance.BorderSize = 1
            btnCalcHours.FlatAppearance.BorderColor = ThemeManager.BorderColor
            AddHandler btnCalcHours.Click, AddressOf OnCalcHoursClicked

            pnlBody.Controls.Add(lblHoursTitle)
            pnlBody.Controls.Add(txtWorkHours)
            pnlBody.Controls.Add(btnCalcHours)
            y += 48

            ' E. Notes
            Dim lblNotesTitle As New Label With {
                .Text = "ملاحظات وتفاصيل:",
                .Font = KufamFontManager.GetBold(10.5F),
                .ForeColor = ThemeManager.TextColor,
                .Location = New Point(360, y),
                .Size = New Size(130, 26),
                .TextAlign = ContentAlignment.MiddleRight
            }
            txtNotes = New TextBox With {
                .Font = KufamFontManager.GetRegular(10.5F),
                .Location = New Point(30, y),
                .Size = New Size(320, 56),
                .Multiline = True,
                .BackColor = ThemeManager.Surface,
                .ForeColor = ThemeManager.TextColor,
                .BorderStyle = BorderStyle.FixedSingle
            }
            pnlBody.Controls.Add(lblNotesTitle)
            pnlBody.Controls.Add(txtNotes)
            y += 70

            ' 3. Action Buttons Panel (Bottom)
            Dim pnlButtons As New Panel With {
                .Dock = DockStyle.Bottom,
                .Height = 65,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(16, 12, 16, 12)
            }

            btnSave = New Button With {
                .Text = "حفظ التعديل",
                .Font = KufamFontManager.GetBold(11.0F),
                .Size = New Size(150, 40),
                .Location = New Point(350, 12),
                .Cursor = Cursors.Hand
            }
            UIStyleHelper.ApplyPillButton(btnSave, ThemeManager.Accent, Color.White, 50)
            AddHandler btnSave.Click, AddressOf OnSaveClicked

            btnDelete = New Button With {
                .Text = "مسح التسجيل",
                .Font = KufamFontManager.GetBold(10.5F),
                .Size = New Size(140, 40),
                .Location = New Point(190, 12),
                .Cursor = Cursors.Hand
            }
            UIStyleHelper.ApplyPillButton(btnDelete, ThemeManager.DangerColor, Color.White, 50)
            AddHandler btnDelete.Click, AddressOf OnDeleteClicked

            btnCancel = New Button With {
                .Text = "إلغاء",
                .Font = KufamFontManager.GetSemiBold(10.5F),
                .Size = New Size(100, 40),
                .Location = New Point(30, 12),
                .Cursor = Cursors.Hand
            }
            UIStyleHelper.ApplyPillButton(btnCancel, ThemeManager.SurfaceElevated, ThemeManager.TextColor, 50)
            AddHandler btnCancel.Click, Sub() Me.Close()

            pnlButtons.Controls.Add(btnSave)
            pnlButtons.Controls.Add(btnDelete)
            pnlButtons.Controls.Add(btnCancel)

            Me.Controls.Add(pnlBody)
            Me.Controls.Add(pnlButtons)
            Me.Controls.Add(pnlDivider)
            Me.Controls.Add(pnlHeader)
        End Sub

        Private Sub LoadData()
            If _att Is Nothing Then Return

            Dim st = If(String.IsNullOrWhiteSpace(_att.Status), "حاضر", _att.Status)
            Dim idx = cboStatus.FindStringExact(st)
            If idx >= 0 Then
                cboStatus.SelectedIndex = idx
            Else
                cboStatus.SelectedIndex = 0
            End If

            ' Parse Check-in
            If Not String.IsNullOrWhiteSpace(_att.CheckInTime) Then
                chkCheckIn.Checked = True
                dtpCheckIn.Enabled = True
                Dim parsedIn As DateTime
                If DateTime.TryParse(_att.CheckInTime, parsedIn) Then
                    dtpCheckIn.Value = parsedIn
                Else
                    dtpCheckIn.Value = DateTime.Today.AddHours(10)
                End If
            Else
                chkCheckIn.Checked = False
                dtpCheckIn.Enabled = False
                dtpCheckIn.Value = DateTime.Today.AddHours(10)
            End If

            ' Parse Check-out
            If Not String.IsNullOrWhiteSpace(_att.CheckOutTime) Then
                chkCheckOut.Checked = True
                dtpCheckOut.Enabled = True
                Dim parsedOut As DateTime
                If DateTime.TryParse(_att.CheckOutTime, parsedOut) Then
                    dtpCheckOut.Value = parsedOut
                Else
                    dtpCheckOut.Value = DateTime.Today.AddHours(20)
                End If
            Else
                chkCheckOut.Checked = False
                dtpCheckOut.Enabled = False
                dtpCheckOut.Value = DateTime.Today.AddHours(20)
            End If

            txtWorkHours.Text = _att.WorkHours.ToString("N1")
            txtNotes.Text = If(_att.Notes, "")

            ' If there's no existing database record, hide delete button
            If _att.Id = 0 Then
                btnDelete.Visible = False
            End If
        End Sub

        Private Sub OnCalcHoursClicked(sender As Object, e As EventArgs)
            If Not chkCheckIn.Checked OrElse Not chkCheckOut.Checked Then
                MessageBox.Show("يرجى التأكد من تفعيل وقت الحضور والانصراف أولاً لاحتساب الساعات.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim timeIn = dtpCheckIn.Value
            Dim timeOut = dtpCheckOut.Value

            Dim diffHours As Double = (timeOut - timeIn).TotalHours
            If diffHours < 0 Then
                ' In case of overnight work shift
                diffHours += 24.0
            End If

            txtWorkHours.Text = Math.Round(diffHours, 1).ToString("N1")
        End Sub

        Private Sub OnSaveClicked(sender As Object, e As EventArgs)
            Dim hrs As Double = 0.0
            Double.TryParse(txtWorkHours.Text, hrs)

            _att.Status = cboStatus.Text
            _att.CheckInTime = If(chkCheckIn.Checked, dtpCheckIn.Value.ToString("hh:mm tt"), "")
            _att.CheckOutTime = If(chkCheckOut.Checked, dtpCheckOut.Value.ToString("hh:mm tt"), "")
            _att.WorkHours = hrs
            _att.Notes = txtNotes.Text.Trim()

            Try
                _repo.SaveAttendance(_att)
                Me.DialogResult = DialogResult.OK
                Me.Close()
            Catch ex As Exception
                MessageBox.Show("حدث خطأ أثناء حفظ التعديلات: " & ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub OnDeleteClicked(sender As Object, e As EventArgs)
            Dim res = MessageBox.Show($"هل ترغب في مسح تسجيل حضور/انصراف الموظف '{_att.EmployeeName}' لتاريخ {_att.AttendanceDate}؟", "تأكيد المسح", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            If res = DialogResult.Yes Then
                Try
                    _repo.DeleteAttendanceByEmpAndDate(_att.EmployeeId, _att.AttendanceDate)
                    Me.DialogResult = DialogResult.OK
                    Me.Close()
                Catch ex As Exception
                    MessageBox.Show("حدث خطأ أثناء مسح السجل: " & ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End If
        End Sub

    End Class

End Namespace
