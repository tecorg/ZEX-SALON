Imports System
Imports System.Drawing
Imports System.Windows.Forms
Imports SalonPOS.Helpers
Imports SalonPOS.Licensing
Imports SalonPOS.Models
Imports SalonPOS.Services

Namespace SalonPOS.Forms

    Public Class FrmMain
        Inherits Form

        ' Top Executive Header
        Private pnlHeader As Panel
        Private lblSalonTitle As Label
        Private lblDateTime As Label
        Private lblUserInfo As Label
        Private lblLicenseBadge As Label
        Private pnlGoldBorder As Panel

        ' Navigation Bar
        Private pnlNav As Panel
        Private btnPOS As Button
        Private btnCustomers As Button
        Private btnExpenses As Button
        Private btnReports As Button
        Private btnEmployees As Button
        Private btnAdmin As Button
        Private btnShiftToggle As Button

        ' Content Container & Clock
        Private pnlContent As Panel
        Private timerClock As Timer
        Private currentSubForm As Form = Nothing

        Public Sub New()
            UIStyleHelper.ApplyFormDefaults(Me)
            Me.Text = "ZEX SALON — نظام إدارة وتشغيل الصالونات"
            Me.WindowState = FormWindowState.Maximized

            InitializeLayout()
            StartClockTimer()
            UpdateShiftButtonState()
            UpdateLicenseBadgeState()

            ' Open POS as initial dashboard
            If AuthService.HasPermission("POS") Then
                OnPosClicked(Nothing, Nothing)
            ElseIf AuthService.HasPermission("Admin") Then
                OnAdminClicked(Nothing, Nothing)
            End If
        End Sub

        Private Sub InitializeLayout()
            Me.Controls.Clear()

            ' 1. Executive Top Header Panel (#1A1A1D Surface)
            pnlHeader = New Panel With {
                .Dock = DockStyle.Top,
                .Height = 56,
                .BackColor = ThemeManager.Surface,
                .RightToLeft = RightToLeft.Yes,
                .Padding = New Padding(15, 0, 15, 0)
            }

            lblSalonTitle = New Label With {
                .Dock = DockStyle.Right,
                .AutoSize = False,
                .Width = 160,
                .Font = KufamFontManager.GetBold(15.0F),
                .ForeColor = ThemeManager.AmberGlow,
                .Text = "ZEX SALON",
                .TextAlign = ContentAlignment.MiddleRight
            }

            Dim picLogo As New PictureBox With {
                .Dock = DockStyle.Right,
                .Width = 46,
                .SizeMode = PictureBoxSizeMode.Zoom,
                .Padding = New Padding(4, 4, 8, 4),
                .Image = ZexAssetManager.GetBrandAsset("zex_logo")
            }

            lblDateTime = New Label With {
                .Dock = DockStyle.Left,
                .AutoSize = False,
                .Width = 240,
                .Font = KufamFontManager.GetRegular(10.5F),
                .ForeColor = ThemeManager.TextMuted,
                .TextAlign = ContentAlignment.MiddleLeft
            }

            lblLicenseBadge = New Label With {
                .Dock = DockStyle.Left,
                .AutoSize = False,
                .Width = 320,
                .Font = KufamFontManager.GetSemiBold(10.5F),
                .TextAlign = ContentAlignment.MiddleCenter,
                .Cursor = Cursors.Hand
            }
            AddHandler lblLicenseBadge.Click, AddressOf OnLicenseBadgeClicked

            lblUserInfo = New Label With {
                .Dock = DockStyle.Fill,
                .Font = KufamFontManager.GetSemiBold(11.0F),
                .ForeColor = ThemeManager.TextColor,
                .TextAlign = ContentAlignment.MiddleCenter
            }

            If AuthService.CurrentUser IsNot Nothing Then
                lblUserInfo.Text = $"المستخدم الحالي: {AuthService.CurrentUser.DisplayName} ({AuthService.CurrentUser.RoleArabic})"
            End If

            Dim btnMobileSync As New Button With {
                .Dock = DockStyle.Left,
                .Width = 190,
                .Text = "📱 مزامنة الجوال (متصل)",
                .Font = KufamFontManager.GetSemiBold(10.0F),
                .Cursor = Cursors.Hand
            }
            UIStyleHelper.ApplyButtonFlatWithBorder(btnMobileSync, ThemeManager.SurfaceLight, ThemeManager.AmberGlow, ThemeManager.Accent, 1)
            AddHandler btnMobileSync.Click, AddressOf OnMobileSyncClicked

            btnCloudSync = New Button With {
                .Dock = DockStyle.Left,
                .Width = 210,
                .Font = KufamFontManager.GetSemiBold(10.0F),
                .Cursor = Cursors.Hand
            }
            UIStyleHelper.ApplyButtonFlatWithBorder(btnCloudSync, ThemeManager.SurfaceLight, ThemeManager.TextColor, ThemeManager.BorderColor, 1)
            AddHandler btnCloudSync.Click, Sub()
                                               Using f As New FrmZexSync()
                                                   f.ShowDialog(Me)
                                               End Using
                                           End Sub
            AddHandler SalonPOS.Sync.ZexSyncService.StatusChanged, AddressOf OnCloudSyncStatus
            AddHandler Me.FormClosed, Sub() RemoveHandler SalonPOS.Sync.ZexSyncService.StatusChanged, AddressOf OnCloudSyncStatus
            RenderCloudSync()

            pnlHeader.Controls.Add(lblUserInfo)
            pnlHeader.Controls.Add(btnCloudSync)
            pnlHeader.Controls.Add(btnMobileSync)
            pnlHeader.Controls.Add(lblLicenseBadge)
            pnlHeader.Controls.Add(lblDateTime)
            pnlHeader.Controls.Add(lblSalonTitle)
            pnlHeader.Controls.Add(picLogo)

            ' Top Header Orange Border Accent (#E65100)
            pnlGoldBorder = New Panel With {
                .Dock = DockStyle.Top,
                .Height = 2,
                .BackColor = ThemeManager.Accent
            }

            ' 2. Clean Executive Navigation Bar (#1A1A1D)
            pnlNav = New Panel With {
                .Dock = DockStyle.Top,
                .Height = 52,
                .BackColor = ThemeManager.Surface,
                .RightToLeft = RightToLeft.Yes,
                .Padding = New Padding(10, 5, 10, 5)
            }

            btnShiftToggle = New Button With {
                .Dock = DockStyle.Left,
                .Width = 160,
                .Height = 42,
                .Margin = New Padding(5, 0, 5, 0),
                .Font = KufamFontManager.GetSemiBold(11.5F)
            }
            AddHandler btnShiftToggle.Click, AddressOf OnShiftToggleClicked

            Dim flowNav As New FlowLayoutPanel With {
                .Dock = DockStyle.Fill,
                .RightToLeft = RightToLeft.Yes,
                .FlowDirection = FlowDirection.LeftToRight,
                .AutoScroll = False,
                .Padding = New Padding(0)
            }

            btnPOS = CreateNavButton("نقطة البيع (F1)", AddressOf OnPosClicked)
            btnCustomers = CreateNavButton("العملاء (F2)", AddressOf OnCustomersClicked)
            btnExpenses = CreateNavButton("المصروفات (F3)", AddressOf OnExpensesClicked)
            btnReports = CreateNavButton("التقارير (F4)", AddressOf OnReportsClicked)
            btnEmployees = CreateNavButton("الموظفين والرواتب (F5)", AddressOf OnEmployeesClicked)
            btnAdmin = CreateNavButton("الإدارة والإعدادات", AddressOf OnAdminClicked)

            flowNav.Controls.Add(btnPOS)
            flowNav.Controls.Add(btnCustomers)
            flowNav.Controls.Add(btnExpenses)
            flowNav.Controls.Add(btnReports)
            flowNav.Controls.Add(btnEmployees)
            flowNav.Controls.Add(btnAdmin)

            pnlNav.Controls.Add(flowNav)
            pnlNav.Controls.Add(btnShiftToggle)

            ' 3. Main Content Panel (#0B0B0B Background with Luxury Celestial Orbits)
            pnlContent = New Panel With {
                .Dock = DockStyle.Fill,
                .BackColor = ThemeManager.Background
            }

            Me.Controls.Add(pnlContent)
            Me.Controls.Add(pnlNav)
            Me.Controls.Add(pnlGoldBorder)
            Me.Controls.Add(pnlHeader)

            ' Global Keyboard Shortcuts
            Me.KeyPreview = True
            AddHandler Me.KeyDown, AddressOf OnFormKeyDown

            ' Start Embedded Mobile API & Synchronization Server (Port 5050)
            SalonPOS.Server.ZexApiServer.StartServer(5050)
            AddHandler Me.FormClosing, Sub()
                                           SalonPOS.Server.ZexApiServer.StopServer()
                                       End Sub
        End Sub

        Private btnCloudSync As Button

        Private Sub OnCloudSyncStatus(sender As Object, e As EventArgs)
            If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return
            Try
                Me.BeginInvoke(New MethodInvoker(AddressOf RenderCloudSync))
            Catch
            End Try
        End Sub

        ''' <summary>شارة المزامنة في الهيدر: نص + رمز (مش لون بس)</summary>
        Private Sub RenderCloudSync()
            If btnCloudSync Is Nothing Then Return
            Dim svc = SalonPOS.Sync.ZexSyncService.State
            Dim n = SalonPOS.Sync.ZexSyncService.PendingCount
            Select Case svc
                Case SalonPOS.Sync.SyncState.NotLinked
                    btnCloudSync.Text = "☁ ربط بـ ZEX أونلاين"
                    btnCloudSync.ForeColor = ThemeManager.TextMuted
                Case SalonPOS.Sync.SyncState.Online
                    btnCloudSync.Text = "☁ ✓ متزامن"
                    btnCloudSync.ForeColor = ThemeManager.Accent
                Case SalonPOS.Sync.SyncState.Pending
                    btnCloudSync.Text = If(n > 0, $"☁ ⟳ بيرفع ({n})", "☁ ⟳ بيتصل…")
                    btnCloudSync.ForeColor = ThemeManager.AmberGlow
                Case SalonPOS.Sync.SyncState.Offline
                    btnCloudSync.Text = $"☁ ○ أوفلاين ({n})"
                    btnCloudSync.ForeColor = ThemeManager.TextMuted
                Case Else
                    btnCloudSync.Text = "☁ ⚠ المزامنة واقفة"
                    btnCloudSync.ForeColor = ThemeManager.DangerColor
            End Select
        End Sub

        Private Sub OnMobileSyncClicked(sender As Object, e As EventArgs)
            Dim ips = SalonPOS.Server.ZexApiServer.GetLocalIpAddresses()
            Dim ipsText As String = String.Join(vbCrLf & "• http://", ips)
            If Not String.IsNullOrEmpty(ipsText) Then ipsText = "• http://" & ipsText & ":5050/api/"

            Dim msg As String = "📱 محرك مزامنة جوال المشغلين (ZEX Mobile Stylist Station):" & vbCrLf & vbCrLf &
                                "الحالة: متصل ويعمل بنجاح (Online)" & vbCrLf &
                                "المنفذ المحلي: 5050" & vbCrLf & vbCrLf &
                                "عناوين الاتصال على شبكة الواي فاي للصالون:" & vbCrLf &
                                ipsText & vbCrLf & vbCrLf &
                                "أدخل هذا العنوان في تطبيق الجوال (Flutter) أو امسح الباركود للاتصال اللحظي مع شاشة الكاشير."

            MessageBox.Show(msg, "مزامنة جوال المشغلين - ZEX SALON", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End Sub

        Public Sub UpdateLicenseBadgeState()
            Dim valRes = LicenseValidator.ValidateCurrentLicense()
            If valRes.Status = LicenseStatus.ACTIVE Then
                Dim custName As String = If(valRes.License IsNot Nothing AndAlso Not String.IsNullOrEmpty(valRes.License.CustomerName), valRes.License.CustomerName, "مرخص رسمياً")
                lblLicenseBadge.Text = $"✦ ترخيص نشط: {custName}"
                lblLicenseBadge.ForeColor = ThemeManager.AmberGlow
            Else
                lblLicenseBadge.Text = $"⚠ غير مفعل (انقر هنا للتفعيل)"
                lblLicenseBadge.ForeColor = ThemeManager.DangerColor
            End If
        End Sub

        Private Sub OnLicenseBadgeClicked(sender As Object, e As EventArgs)
            If Not AuthService.HasPermission("Admin") Then
                MessageBox.Show("عفواً، شاشة تفعيل الترخيص مقتصرة على مدير النظام والمخول لهم فقط.", "تنبيه الصلاحيات", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim frmAdmin As New FrmAdminManagement()
            frmAdmin.SelectAboutTab()
            OpenSubForm(frmAdmin)
            HighlightNavButton(btnAdmin)
        End Sub

        Public Sub UpdateShiftButtonState()
            If AuthService.CurrentShift IsNot Nothing AndAlso AuthService.CurrentShift.Status = ShiftStatus.OPEN Then
                btnShiftToggle.Text = "🔒 إغلاق الوردية"
                UIStyleHelper.ApplyButtonFlatWithBorder(btnShiftToggle, ThemeManager.DangerColor, ThemeManager.TextColor, ThemeManager.DangerColor, 1)
            Else
                btnShiftToggle.Text = "🔑 بدء وردية جديدة"
                UIStyleHelper.ApplyButtonFlatWithBorder(btnShiftToggle, ThemeManager.Accent, ThemeManager.TextDarkOnAccent, ThemeManager.AmberGlow, 1)
            End If
        End Sub

        Private Function CreateNavButton(text As String, handler As EventHandler) As Button
            Dim btn As New Button With {
                .Text = text,
                .Width = 160,
                .Height = 42,
                .Margin = New Padding(4, 0, 4, 0),
                .Font = KufamFontManager.GetSemiBold(11.5F)
            }
            UIStyleHelper.ApplyButtonFlatWithBorder(btn, ThemeManager.Surface, ThemeManager.TextMuted, ThemeManager.BorderColor, 1)
            AddHandler btn.Click, Sub(s, e)
                                      handler.Invoke(s, e)
                                  End Sub
            Return btn
        End Function

        Private Sub HighlightNavButton(selectedBtn As Button)
            Dim navBtns = New Button() {btnPOS, btnCustomers, btnExpenses, btnReports, btnEmployees, btnAdmin}
            For Each btn As Button In navBtns
                If btn IsNot Nothing Then
                    UIStyleHelper.ApplyButtonFlatWithBorder(btn, ThemeManager.Surface, ThemeManager.TextMuted, ThemeManager.BorderColor, 1)
                End If
            Next
            If selectedBtn IsNot Nothing Then
                UIStyleHelper.ApplyButtonFlatWithBorder(selectedBtn, ThemeManager.SurfaceLight, ThemeManager.AmberGlow, ThemeManager.Accent, 2)
            End If
        End Sub

        Private Sub StartClockTimer()
            timerClock = New Timer With {.Interval = 1000}
            AddHandler timerClock.Tick, Sub()
                                            lblDateTime.Text = DateTime.Now.ToString("dd/MM/yyyy - hh:mm:ss tt")
                                        End Sub
            timerClock.Start()
        End Sub

        Public Sub OpenSubForm(childForm As Form)
            If currentSubForm IsNot Nothing Then
                currentSubForm.Close()
                currentSubForm.Dispose()
            End If

            currentSubForm = childForm
            childForm.TopLevel = False
            childForm.FormBorderStyle = FormBorderStyle.None
            childForm.Dock = DockStyle.Fill
            pnlContent.Controls.Add(childForm)
            pnlContent.Tag = childForm
            childForm.Show()
        End Sub

        ' Navigation Click Events with Strict Permission Checks
        Private Sub OnPosClicked(sender As Object, e As EventArgs)
            If Not AuthService.HasPermission("POS") Then
                MessageBox.Show("عفواً، ليس لديك صلاحية للدخول إلى شاشة نقطة البيع (POS).", "تنبيه الصلاحيات", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            OpenSubForm(New FrmPOS(Me, Nothing))
            HighlightNavButton(btnPOS)
        End Sub

        Private Sub OnCustomersClicked(sender As Object, e As EventArgs)
            If Not AuthService.HasPermission("Customers") Then
                MessageBox.Show("عفواً، ليس لديك صلاحية للدخول إلى شاشة إدارة العملاء.", "تنبيه الصلاحيات", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            OpenSubForm(New FrmCustomers())
            HighlightNavButton(btnCustomers)
        End Sub

        Private Sub OnExpensesClicked(sender As Object, e As EventArgs)
            If Not AuthService.HasPermission("Expenses") Then
                MessageBox.Show("عفواً، ليس لديك صلاحية للدخول إلى شاشة المصروفات.", "تنبيه الصلاحيات", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            OpenSubForm(New FrmExpenses())
            HighlightNavButton(btnExpenses)
        End Sub

        Private Sub OnReportsClicked(sender As Object, e As EventArgs)
            If Not AuthService.HasPermission("Reports") Then
                MessageBox.Show("عفواً، ليس لديك صلاحية للدخول إلى التقارير المالية والورديات.", "تنبيه الصلاحيات", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            OpenSubForm(New FrmReports())
            HighlightNavButton(btnReports)
        End Sub

        Private Sub OnEmployeesClicked(sender As Object, e As EventArgs)
            Dim canAccess = AuthService.HasPermission("Admin") OrElse AuthService.HasPermission("Employees") OrElse AuthService.HasPermission("Attendance") OrElse AuthService.HasPermission("ManageEmployees") OrElse AuthService.HasPermission("Payroll")
            If Not canAccess Then
                MessageBox.Show("عفواً، هذه الشاشة مقتصرة على مدير النظام والمخول لهم بإدارة شؤون الموظفين والرواتب أو تسجيل الحضور.", "تنبيه الصلاحيات", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            OpenSubForm(New FrmEmployeesAndPayroll())
            HighlightNavButton(btnEmployees)
        End Sub

        Private Sub OnAdminClicked(sender As Object, e As EventArgs)
            If Not AuthService.HasPermission("Admin") Then
                MessageBox.Show("عفواً، هذه الشاشة مقتصرة على مدير النظام والمخول لهم فقط.", "تنبيه الصلاحيات", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            OpenSubForm(New FrmAdminManagement())
            HighlightNavButton(btnAdmin)
        End Sub

        Private Sub OnShiftToggleClicked(sender As Object, e As EventArgs)
            If Not AuthService.HasPermission("Shifts") Then
                MessageBox.Show("عفواً، ليس لديك صلاحية لفتح أو إغلاق الورديات.", "تنبيه الصلاحيات", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            If AuthService.CurrentShift IsNot Nothing AndAlso AuthService.CurrentShift.Status = ShiftStatus.OPEN Then
                Dim modalClose As New FrmShiftCloseModal()
                modalClose.ShowDialog(Me)
            Else
                Dim modalStart As New FrmStartShiftModal()
                modalStart.ShowDialog(Me)
            End If
            UpdateShiftButtonState()
        End Sub

        Private Sub OnFormKeyDown(sender As Object, e As KeyEventArgs)
            Select Case e.KeyCode
                Case Keys.F1
                    OnPosClicked(Nothing, Nothing)
                    e.Handled = True
                Case Keys.F2
                    OnCustomersClicked(Nothing, Nothing)
                    e.Handled = True
                Case Keys.F3
                    OnExpensesClicked(Nothing, Nothing)
                    e.Handled = True
                Case Keys.F4
                    OnReportsClicked(Nothing, Nothing)
                    e.Handled = True
                Case Keys.F5
                    OnEmployeesClicked(Nothing, Nothing)
                    e.Handled = True
            End Select
        End Sub
    End Class

End Namespace
