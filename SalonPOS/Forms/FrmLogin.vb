Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports SalonPOS.Controls
Imports SalonPOS.Data.Repositories
Imports SalonPOS.Helpers
Imports SalonPOS.Models
Imports SalonPOS.Services

Namespace SalonPOS.Forms

    Public Class FrmLogin
        Inherits Form

        Private Class LoginUserItem
            Public Property Username As String
            Public Property DisplayName As String
            Public Property RoleArabic As String

            Public Overrides Function ToString() As String
                If String.IsNullOrWhiteSpace(DisplayName) OrElse DisplayName.Equals(Username, StringComparison.OrdinalIgnoreCase) Then
                    Return Username
                End If
                Return $"{DisplayName}  -  {Username}"
            End Function
        End Class

        ' Repositories
        Private userRepo As New UserRepository()
        Private shiftRepo As New ShiftRepository()

        ' Split Panels
        Private pnlLeftHero As Panel
        Private pnlRightContainer As Panel
        Private pnlCard As Panel

        ' Form Controls
        Private cboUsername As ZexComboBox
        Private txtPassword As TextBox
        Private btnEyeToggle As Button
        Private btnLogin As Button
        Private pnlErrorAlert As Panel
        Private lblErrorAlert As Label

        ' Input Container Panels for Focus Bordering
        Private pnlPassContainer As Panel

        Public Sub New()
            UIStyleHelper.ApplyFormDefaults(Me)
            Me.Text = "ZEX SALON — تسجيل الدخول"
            Me.Size = New Size(1280, 768)
            Me.MinimumSize = New Size(1024, 700)
            Me.WindowState = FormWindowState.Maximized
            Me.BackColor = ThemeManager.Background

            InitializeLayout()
            LoadRegisteredUsers()
        End Sub

        Protected Overrides Sub OnShown(e As EventArgs)
            MyBase.OnShown(e)
            If cboUsername IsNot Nothing AndAlso cboUsername.SelectedIndex >= 0 Then
                txtPassword.Focus()
            ElseIf cboUsername IsNot Nothing Then
                cboUsername.Focus()
            End If
        End Sub

        Private Sub InitializeLayout()
            Me.Controls.Clear()

            ' 1. Left Visual Hero Area (55% Width) - Custom Painted Luxury Salon Ambient
            pnlLeftHero = New Panel With {
                .Dock = DockStyle.Fill,
                .BackColor = ThemeManager.Background
            }
            AddHandler pnlLeftHero.Paint, AddressOf OnPaintLeftHero

            ' 2. Right Login Container (45% Width ~540px)
            pnlRightContainer = New Panel With {
                .Dock = DockStyle.Right,
                .Width = 540,
                .BackColor = ThemeManager.Background,
                .Padding = New Padding(20)
            }
            AddHandler pnlRightContainer.Resize, Sub() CenterLoginCard()

            ' 3. Centered White Login Card
            pnlCard = New Panel With {
                .Width = 450,
                .Height = 560,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(30, 25, 30, 25)
            }
            AddHandler pnlCard.Paint, AddressOf OnPaintLoginCard

            BuildLoginCardContent()

            pnlRightContainer.Controls.Add(pnlCard)
            Me.Controls.Add(pnlLeftHero)
            Me.Controls.Add(pnlRightContainer)

            CenterLoginCard()
            Me.AcceptButton = btnLogin
        End Sub

        Private Sub CenterLoginCard()
            If pnlRightContainer IsNot Nothing AndAlso pnlCard IsNot Nothing Then
                Dim topPos As Integer = Math.Max(20, (pnlRightContainer.Height - pnlCard.Height) \ 2)
                Dim leftPos As Integer = Math.Max(20, (pnlRightContainer.Width - pnlCard.Width) \ 2)
                pnlCard.Location = New Point(leftPos, topPos)
            End If
        End Sub

        Private Sub BuildLoginCardContent()
            pnlCard.Controls.Clear()

            ' A. Brand Title Header
            Dim lblBrand As New Label With {
                .Dock = DockStyle.Top,
                .Height = 42,
                .Text = "ZEX SALON",
                .Font = KufamFontManager.GetBold(22.0F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleCenter
            }

            Dim lblSubBrand As New Label With {
                .Dock = DockStyle.Top,
                .Height = 25,
                .Text = "نظام إدارة وتشغيل الصالونات",
                .Font = KufamFontManager.GetSemiBold(11.0F),
                .ForeColor = ThemeManager.Accent,
                .TextAlign = ContentAlignment.MiddleCenter
            }

            ' Divider
            Dim pnlDivider As New Panel With {
                .Dock = DockStyle.Top,
                .Height = 2,
                .BackColor = ThemeManager.Accent,
                .Margin = New Padding(0, 5, 0, 15)
            }

            ' B. Login Greeting & Subtitle
            Dim lblHeading As New Label With {
                .Dock = DockStyle.Top,
                .Height = 35,
                .Text = "تسجيل الدخول",
                .Font = KufamFontManager.GetBold(15.0F),
                .ForeColor = ThemeManager.TextColor,
                .TextAlign = ContentAlignment.MiddleRight
            }

            Dim lblSubHeading As New Label With {
                .Dock = DockStyle.Top,
                .Height = 25,
                .Text = "أدخل بيانات حسابك للمتابعة",
                .Font = KufamFontManager.GetRegular(10.5F),
                .ForeColor = ThemeManager.TextMuted,
                .TextAlign = ContentAlignment.MiddleRight
            }

            ' Space
            Dim pnlSpace1 As New Panel With {.Dock = DockStyle.Top, .Height = 15}

            ' C. Username Field Group (Selectable dropdown of registered active users)
            Dim lblUsernameLabel As New Label With {
                .Dock = DockStyle.Top,
                .Height = 25,
                .Text = "اسم المستخدم",
                .Font = KufamFontManager.GetBold(11.0F),
                .ForeColor = ThemeManager.TextColor,
                .TextAlign = ContentAlignment.MiddleRight
            }

            cboUsername = New ZexComboBox With {
                .Dock = DockStyle.Top,
                .Height = 48,
                .CornerRadius = 6,
                .Placeholder = "اختر المستخدم..."
            }
            AddHandler cboUsername.SelectedIndexChanged, Sub()
                                                             HideError()
                                                             If txtPassword IsNot Nothing AndAlso Me.Visible Then
                                                                 txtPassword.Focus()
                                                             End If
                                                         End Sub

            ' Space
            Dim pnlSpace2 As New Panel With {.Dock = DockStyle.Top, .Height = 12}

            ' D. Password Field Group
            Dim lblPasswordLabel As New Label With {
                .Dock = DockStyle.Top,
                .Height = 25,
                .Text = "كلمة المرور",
                .Font = KufamFontManager.GetBold(11.0F),
                .ForeColor = ThemeManager.TextColor,
                .TextAlign = ContentAlignment.MiddleRight
            }

            pnlPassContainer = New Panel With {
                .Dock = DockStyle.Top,
                .Height = 46,
                .BackColor = ThemeManager.SurfaceElevated,
                .Padding = New Padding(5)
            }
            AddHandler pnlPassContainer.Paint, Sub(s, pe) DrawInputContainerBorder(pnlPassContainer, pe.Graphics, txtPassword.Focused)

            ' Lock Icon
            Dim pnlLockIcon As New Panel With {.Dock = DockStyle.Right, .Width = 40}
            AddHandler pnlLockIcon.Paint, AddressOf OnPaintLockIcon

            ' Eye Toggle Button
            btnEyeToggle = New Button With {
                .Dock = DockStyle.Left,
                .Width = 40,
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnEyeToggle.FlatAppearance.BorderSize = 0
            btnEyeToggle.FlatAppearance.MouseDownBackColor = Color.Transparent
            btnEyeToggle.FlatAppearance.MouseOverBackColor = Color.Transparent
            AddHandler btnEyeToggle.Paint, AddressOf OnPaintEyeIcon
            AddHandler btnEyeToggle.Click, AddressOf OnEyeToggleClicked

            txtPassword = New TextBox With {
                .Dock = DockStyle.Fill,
                .Font = KufamFontManager.GetRegular(11.0F),
                .BorderStyle = BorderStyle.None,
                .BackColor = ThemeManager.SurfaceElevated,
                .ForeColor = ThemeManager.TextColor,
                .UseSystemPasswordChar = True,
                .Text = ""
            }
            AddHandler txtPassword.GotFocus, Sub() pnlPassContainer.Invalidate()
            AddHandler txtPassword.LostFocus, Sub() pnlPassContainer.Invalidate()

            pnlPassContainer.Controls.Add(txtPassword)
            pnlPassContainer.Controls.Add(btnEyeToggle)
            pnlPassContainer.Controls.Add(pnlLockIcon)

            ' Space
            Dim pnlSpace3 As New Panel With {.Dock = DockStyle.Top, .Height = 10}

            ' E. Recover Password Link
            Dim lnkRecoverPassword As New LinkLabel With {
                .Dock = DockStyle.Top,
                .Height = 30,
                .Text = "هل نسيت كلمة المرور؟ استرجاع كلمة المرور",
                .Font = KufamFontManager.GetBold(9.5F),
                .LinkColor = ThemeManager.AmberGlow,
                .ActiveLinkColor = ThemeManager.Accent,
                .VisitedLinkColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleRight,
                .Cursor = Cursors.Hand
            }
            AddHandler lnkRecoverPassword.LinkClicked, AddressOf OnRecoverPasswordClicked

            ' Space
            Dim pnlSpace4 As New Panel With {.Dock = DockStyle.Top, .Height = 10}

            ' F. Inline Error Alert Banner
            pnlErrorAlert = New Panel With {
                .Dock = DockStyle.Top,
                .Height = 36,
                .BackColor = Color.FromArgb(254, 242, 242),
                .Visible = False,
                .Padding = New Padding(5)
            }
            lblErrorAlert = New Label With {
                .Dock = DockStyle.Fill,
                .Font = KufamFontManager.GetBold(10.0F),
                .ForeColor = ThemeManager.DangerColor,
                .TextAlign = ContentAlignment.MiddleCenter,
                .Text = "اسم المستخدم أو كلمة المرور غير صحيحة"
            }
            pnlErrorAlert.Controls.Add(lblErrorAlert)

            ' Space
            Dim pnlSpace5 As New Panel With {.Dock = DockStyle.Top, .Height = 15}

            ' G. Login Button
            btnLogin = New Button With {
                .Dock = DockStyle.Top,
                .Height = 52,
                .Text = "تسجيل الدخول",
                .Font = KufamFontManager.GetBold(12.5F),
                .ForeColor = Color.White,
                .BackColor = ThemeManager.Accent,
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnLogin.FlatAppearance.BorderSize = 0
            AddHandler btnLogin.Click, AddressOf OnLoginClicked

            ' H. Bottom Support Footer Info Inside Card (Support only, no public default credentials)
            Dim pnlCardFooter As New Panel With {
                .Dock = DockStyle.Bottom,
                .Height = 46,
                .BackColor = Color.Transparent
            }

            Dim lblSupport As New Label With {
                .Dock = DockStyle.Top,
                .Height = 22,
                .Text = "الدعم الفني: 01022422010 | 01096060003",
                .Font = KufamFontManager.GetBold(9.0F),
                .ForeColor = ThemeManager.TextMuted,
                .TextAlign = ContentAlignment.MiddleCenter
            }

            Dim currentYear As Integer = DateTime.Now.Year
            Dim lblCopyright As New Label With {
                .Dock = DockStyle.Bottom,
                .Height = 20,
                .Text = $"Powered by ZEX  •  Nowzex.com  •  © {currentYear}",
                .Font = KufamFontManager.GetRegular(8.0F),
                .ForeColor = ThemeManager.TextMuted,
                .TextAlign = ContentAlignment.MiddleCenter
            }

            pnlCardFooter.Controls.Add(lblSupport)
            pnlCardFooter.Controls.Add(lblCopyright)

            ' Add controls in Top-to-Bottom order
            pnlCard.Controls.Add(pnlCardFooter)
            pnlCard.Controls.Add(btnLogin)
            pnlCard.Controls.Add(pnlSpace5)
            pnlCard.Controls.Add(pnlErrorAlert)
            pnlCard.Controls.Add(pnlSpace4)
            pnlCard.Controls.Add(lnkRecoverPassword)
            pnlCard.Controls.Add(pnlSpace3)
            pnlCard.Controls.Add(pnlPassContainer)
            pnlCard.Controls.Add(lblPasswordLabel)
            pnlCard.Controls.Add(pnlSpace2)
            pnlCard.Controls.Add(cboUsername)
            pnlCard.Controls.Add(lblUsernameLabel)
            pnlCard.Controls.Add(pnlSpace1)
            pnlCard.Controls.Add(lblSubHeading)
            pnlCard.Controls.Add(lblHeading)
            pnlCard.Controls.Add(pnlDivider)
            pnlCard.Controls.Add(lblSubBrand)
            pnlCard.Controls.Add(lblBrand)
        End Sub

        Private Sub LoadRegisteredUsers()
            If cboUsername Is Nothing Then Return
            cboUsername.Items.Clear()
            Try
                Dim users = userRepo.GetAllUsers()
                For Each u In users
                    If u.IsActive Then
                        cboUsername.Items.Add(New LoginUserItem With {
                            .Username = u.Username,
                            .DisplayName = u.DisplayName,
                            .RoleArabic = u.RoleArabic
                        })
                    End If
                Next
                If cboUsername.Items.Count > 0 Then
                    cboUsername.SelectedIndex = 0
                End If
            Catch
                ' Fallback if DB read fails transiently
            End Try
        End Sub

        ' =========================================================================
        ' DRAWING & GDI+ HELPERS FOR HIGH-END COMMERCIAL LOOK
        ' =========================================================================

        Private Sub OnPaintLeftHero(sender As Object, e As PaintEventArgs)
            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias

            Dim rect As Rectangle = pnlLeftHero.ClientRectangle
            If rect.Width <= 0 OrElse rect.Height <= 0 Then Return

            ' Deep Dark Gradient Background (#0B0B0B to #1A1A1D)
            Using br As New LinearGradientBrush(rect, ThemeManager.Background, ThemeManager.Surface, LinearGradientMode.ForwardDiagonal)
                g.FillRectangle(br, rect)
            End Using

            ' Subtle Warm Amber Ambient Light Rings
            Using penGlow As New Pen(Color.FromArgb(28, ThemeManager.AmberGlow), 2.5F)
                g.DrawEllipse(penGlow, rect.Width - 300, -100, 500, 500)
                g.DrawEllipse(penGlow, rect.Width - 250, -50, 400, 400)
                g.DrawEllipse(penGlow, -100, rect.Height - 350, 450, 450)
            End Using

            ' Watermark & Brand Showcase Text
            Dim drawFontTitle As Font = KufamFontManager.GetBold(36.0F)
            Dim drawFontSub As Font = KufamFontManager.GetMedium(15.0F)
            Dim drawFontDesc As Font = KufamFontManager.GetRegular(11.5F)

            Dim formatRtl As New StringFormat With {
                .Alignment = StringAlignment.Center,
                .LineAlignment = StringAlignment.Center
            }

            Dim centerY As Integer = rect.Height \ 2 - 40
            Dim centerX As Integer = rect.Width \ 2

            ' Draw Large Brand Title
            Using brGold As New SolidBrush(ThemeManager.AmberGlow)
                g.DrawString("ZEX SALON", drawFontTitle, brGold, New PointF(centerX, centerY - 40), formatRtl)
            End Using

            ' Draw Subtitle
            Using brWhite As New SolidBrush(ThemeManager.TextColor)
                g.DrawString("النظام الذكي لإدارة الصالونات ومراكز التجميل", drawFontSub, brWhite, New PointF(centerX, centerY + 30), formatRtl)
            End Using

            ' Draw Commercial Tagline
            Using brMuted As New SolidBrush(ThemeManager.TextMuted)
                g.DrawString("Smart, Fast & Premium Salon Operations", drawFontDesc, brMuted, New PointF(centerX, centerY + 75), formatRtl)
            End Using
        End Sub

        Private Sub OnPaintLoginCard(sender As Object, e As PaintEventArgs)
            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias

            Dim rect As Rectangle = pnlCard.ClientRectangle
            rect.Width -= 1
            rect.Height -= 1

            ' Subtle Card Border
            Using pen As New Pen(ThemeManager.BorderColor, 1.5F)
                g.DrawRectangle(pen, rect)
            End Using

            ' Top Accent Border Line
            Using penAccent As New Pen(ThemeManager.Accent, 4.0F)
                g.DrawLine(penAccent, 0, 2, rect.Width, 2)
            End Using
        End Sub

        Private Sub DrawInputContainerBorder(pnl As Panel, g As Graphics, isFocused As Boolean)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim rect As Rectangle = pnl.ClientRectangle
            rect.Width -= 1
            rect.Height -= 1

            Dim borderClr As Color = If(isFocused, ThemeManager.Accent, ThemeManager.BorderColor)
            Dim borderWidth As Single = If(isFocused, 2.0F, 1.0F)

            Using pen As New Pen(borderClr, borderWidth)
                g.DrawRectangle(pen, rect)
            End Using
        End Sub

        Private Sub OnPaintLockIcon(sender As Object, e As PaintEventArgs)
            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using pen As New Pen(UIStyleHelper.ZexTextMuted, 2.0F)
                ' Lock shackle
                g.DrawArc(pen, 13, 10, 12, 14, 180, 180)
                ' Lock body
                g.DrawRectangle(pen, 10, 18, 18, 14)
            End Using
        End Sub

        Private Sub OnPaintEyeIcon(sender As Object, e As PaintEventArgs)
            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim eyeClr As Color = If(txtPassword.UseSystemPasswordChar, UIStyleHelper.ZexTextMuted, UIStyleHelper.ZexNavy)
            Using pen As New Pen(eyeClr, 2.0F)
                ' Eye outline
                g.DrawArc(pen, 8, 14, 22, 16, 30, 120)
                g.DrawArc(pen, 8, 8, 22, 16, 210, 120)
                ' Pupil
                Using br As New SolidBrush(eyeClr)
                    g.FillEllipse(br, 16, 17, 6, 6)
                End Using
            End Using
        End Sub

        Private Sub OnEyeToggleClicked(sender As Object, e As EventArgs)
            txtPassword.UseSystemPasswordChar = Not txtPassword.UseSystemPasswordChar
            btnEyeToggle.Invalidate()
        End Sub

        ' =========================================================================
        ' AUTHENTICATION & LOGIN LOGIC
        ' =========================================================================

        Private Sub ShowError(msg As String)
            lblErrorAlert.Text = msg
            pnlErrorAlert.Visible = True
        End Sub

        Private Sub HideError()
            pnlErrorAlert.Visible = False
        End Sub

        Private Sub OnLoginClicked(sender As Object, e As EventArgs)
            HideError()

            Dim selectedItem = TryCast(cboUsername.SelectedItem, LoginUserItem)
            Dim username As String = If(selectedItem IsNot Nothing, selectedItem.Username.Trim(), "")
            Dim password As String = txtPassword.Text

            If String.IsNullOrEmpty(username) Then
                ShowError("يرجى اختيار اسم المستخدم أولاً")
                cboUsername.Focus()
                Return
            End If

            If String.IsNullOrEmpty(password) Then
                ShowError("يرجى إدخال كلمة المرور")
                txtPassword.Focus()
                Return
            End If

            ' UI Feedback: Disabling button during authentication
            btnLogin.Enabled = False
            btnLogin.Text = "جاري تسجيل الدخول..."
            Application.DoEvents()

            Try
                Dim user = userRepo.Authenticate(username, password)
                If user IsNot Nothing Then
                    AuthService.CurrentUser = user
                    ActivityLogRepository.Log(user.Id, user.DisplayName, "تسجيل دخول", "تم تسجيل الدخول إلى النظام بنجاح")

                    Dim activeShift = shiftRepo.GetActiveShift(user.Id)
                    If activeShift Is Nothing Then
                        activeShift = shiftRepo.OpenShift(user.Id, 0.0)
                    End If
                    AuthService.CurrentShift = activeShift

                    Me.Hide()
                    Dim mainForm As New FrmMain()
                    mainForm.ShowDialog()
                    Me.Close()
                Else
                    ShowError("اسم المستخدم أو كلمة المرور غير صحيحة")
                    btnLogin.Enabled = True
                    btnLogin.Text = "تسجيل الدخول"
                    txtPassword.SelectAll()
                    txtPassword.Focus()
                End If
            Catch ex As Exception
                ShowError($"تعذر تسجيل الدخول: {ex.Message}")
                btnLogin.Enabled = True
                btnLogin.Text = "تسجيل الدخول"
            End Try
        End Sub

        Private Sub OnRecoverPasswordClicked(sender As Object, e As LinkLabelLinkClickedEventArgs)
            Dim msg As String = "هل ترغب في استرجاع كلمة مرور المسؤول (admin) إلى كلمة المرور الافتراضية؟"
            If MessageBox.Show(msg, "استرجاع كلمة المرور", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
                Try
                    userRepo.ResetAdminPassword("01096060003")
                    LoadRegisteredUsers()
                    For i As Integer = 0 To cboUsername.Items.Count - 1
                        Dim item = TryCast(cboUsername.Items(i), LoginUserItem)
                        If item IsNot Nothing AndAlso item.Username.Equals("admin", StringComparison.OrdinalIgnoreCase) Then
                            cboUsername.SelectedIndex = i
                            Exit For
                        End If
                    Next
                    txtPassword.Text = ""
                    pnlErrorAlert.Visible = False
                    MessageBox.Show("تم استرجاع كلمة مرور المسؤول بنجاح:" & vbCrLf & "اسم المستخدم: admin" & vbCrLf & "كلمة المرور: 01096060003", "تم الاسترجاع", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    txtPassword.Focus()
                Catch ex As Exception
                    MessageBox.Show("حدث خطأ أثناء استرجاع كلمة المرور: " & ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End If
        End Sub

End Class

End Namespace
