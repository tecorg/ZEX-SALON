Imports System
Imports System.Drawing
Imports System.Windows.Forms
Imports SalonPOS.Helpers
Imports SalonPOS.Sync

Namespace SalonPOS.Forms

    ''' <summary>
    ''' شاشة الربط والمزامنة مع ZEX أونلاين: عنوان ZEX + كود الربط (من إعدادات المواعيد ← أجهزة الديسك توب)،
    ''' حالة المزامنة، الحركات المستنية، آخر رفض وسببه، واختيار أول مرة للخدمات/الحلاقين اللي موجودين هنا بس.
    ''' </summary>
    Public Class FrmZexSync
        Inherits Form

        Private txtUrl As TextBox
        Private txtCode As TextBox
        Private btnPair As Button
        Private pnlLink As Panel
        Private pnlStatus As Panel
        Private lblState As Label
        Private lblInfo As Label
        Private lblErrors As Label
        Private pnlLocalOnly As Panel
        Private lblLocalOnly As Label
        Private WithEvents refreshTimer As Timer

        Public Sub New()
            Me.Text = "المزامنة مع ZEX أونلاين"
            Me.RightToLeft = RightToLeft.Yes
            Me.RightToLeftLayout = True
            Me.StartPosition = FormStartPosition.CenterParent
            Me.FormBorderStyle = FormBorderStyle.Sizable
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.ClientSize = New Size(640, 600)
            Me.MinimumSize = New Size(560, 460)
            Me.BackColor = ThemeManager.Background
            Me.Font = KufamFontManager.GetRegular(10.5F)
            Me.KeyPreview = True
            Build()
            RenderState()
            refreshTimer = New Timer With {.Interval = 1500}
            refreshTimer.Start()
            AddHandler ZexSyncService.StatusChanged, AddressOf OnStatus
        End Sub

        Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
            RemoveHandler ZexSyncService.StatusChanged, AddressOf OnStatus
            refreshTimer.Stop()
            MyBase.OnFormClosed(e)
        End Sub

        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            If e.KeyCode = Keys.Escape Then Me.Close()
            MyBase.OnKeyDown(e)
        End Sub

        Private Function MakeButton(text As String, primary As Boolean) As Button
            Dim b As New Button With {.Text = text, .Height = 44, .AutoSize = False, .Width = 180, .Cursor = Cursors.Hand,
                .Font = KufamFontManager.GetSemiBold(11.0F), .Margin = New Padding(6)}
            If primary Then
                UIStyleHelper.ApplyButtonFlat(b, ThemeManager.Accent, ThemeManager.TextDarkOnAccent)
            Else
                UIStyleHelper.ApplyButtonFlatWithBorder(b, ThemeManager.Surface, ThemeManager.TextColor, ThemeManager.BorderColor, 1)
            End If
            Return b
        End Function

        ''' <summary>تخطيط مرن (من غير إحداثيات ثابتة): بيتظبط مع RTL والـ DPI وحجم الخط</summary>
        Private Function Stack() As FlowLayoutPanel
            Return New FlowLayoutPanel With {.FlowDirection = FlowDirection.TopDown, .WrapContents = False, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                .Dock = DockStyle.Top, .Padding = New Padding(18, 10, 18, 12), .RightToLeft = RightToLeft.Yes}
        End Function

        Private Function Row() As FlowLayoutPanel
            Return New FlowLayoutPanel With {.FlowDirection = FlowDirection.RightToLeft, .WrapContents = True, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                .Margin = New Padding(0, 4, 0, 4), .RightToLeft = RightToLeft.No}
        End Function

        Private Function Caption(text As String, Optional bold As Boolean = True, Optional muted As Boolean = False) As Label
            Return New Label With {.Text = text, .AutoSize = True, .MaximumSize = New Size(560, 0), .Margin = New Padding(0, 6, 0, 2),
                .Font = If(bold, KufamFontManager.GetSemiBold(10.5F), KufamFontManager.GetRegular(9.5F)), .ForeColor = If(muted, ThemeManager.TextMuted, ThemeManager.TextColor)}
        End Function

        Private Sub Build()
            Me.AutoScaleMode = AutoScaleMode.Dpi
            Me.AutoScroll = True
            Dim root = Stack()
            root.Padding = New Padding(18, 12, 18, 12)

            Dim title As New Label With {.Text = "☁  المزامنة مع ZEX أونلاين", .AutoSize = True, .Font = KufamFontManager.GetBold(17.0F), .ForeColor = ThemeManager.Accent, .Margin = New Padding(0, 0, 0, 4)}
            Dim sub1 = Caption("البيع هنا شغال دايماً حتى من غير نت. الفواتير والمصروفات وقفل الورديات بتترفع لوحدها لما النت يرجع، والخدمات والأسعار والحلاقين بينزلوا من ZEX.", False, True)
            root.Controls.AddRange(New Control() {title, sub1})

            ' -------- الربط
            pnlLink = Stack()
            pnlLink.BackColor = ThemeManager.Surface
            pnlLink.Margin = New Padding(0, 10, 0, 0)
            txtUrl = New TextBox With {.Width = 540, .Font = KufamFontManager.GetMedium(11.0F), .RightToLeft = RightToLeft.No, .Margin = New Padding(0, 2, 0, 6),
                .Text = If(String.IsNullOrEmpty(ZexSyncService.ServerUrl), "https://", ZexSyncService.ServerUrl)}
            txtCode = New TextBox With {.Width = 240, .Font = KufamFontManager.GetBold(15.0F), .RightToLeft = RightToLeft.No, .CharacterCasing = CharacterCasing.Upper,
                .MaxLength = 11, .TextAlign = HorizontalAlignment.Center, .Margin = New Padding(0, 6, 12, 0)}
            btnPair = MakeButton("ربط الجهاز", True)
            AddHandler btnPair.Click, AddressOf OnPair
            Dim codeRow = Row()
            codeRow.Controls.AddRange(New Control() {txtCode, btnPair})
            pnlLink.Controls.AddRange(New Control() {Caption("عنوان ZEX"), txtUrl, Caption("كود الربط (من ZEX: إعدادات المواعيد ← أجهزة الديسك توب)"), codeRow,
                Caption("الكود صالح 15 دقيقة ولمرة واحدة. المزامنة بتبدأ من لحظة الربط؛ الحركات القديمة على الجهاز مابتترفعش للحسابات.", False, True)})

            ' -------- الحالة
            pnlStatus = Stack()
            pnlStatus.Margin = New Padding(0, 10, 0, 0)
            lblState = New Label With {.AutoSize = True, .MaximumSize = New Size(560, 0), .Font = KufamFontManager.GetBold(14.0F), .Margin = New Padding(0, 0, 0, 6)}
            lblInfo = New Label With {.AutoSize = True, .MaximumSize = New Size(560, 0), .Font = KufamFontManager.GetRegular(10.5F), .ForeColor = ThemeManager.TextColor}
            lblErrors = New Label With {.AutoSize = True, .MaximumSize = New Size(560, 0), .Font = KufamFontManager.GetRegular(9.5F), .ForeColor = ThemeManager.DangerColor, .Margin = New Padding(0, 6, 0, 6)}
            Dim btnSync = MakeButton("زامن دلوقتي", True)
            AddHandler btnSync.Click, Sub() ZexSyncService.SyncNow(True)
            Dim btnUnlink = MakeButton("فك الربط", False)
            btnUnlink.ForeColor = ThemeManager.DangerColor
            AddHandler btnUnlink.Click, AddressOf OnUnlink
            Dim actRow = Row()
            actRow.Controls.AddRange(New Control() {btnSync, btnUnlink})
            pnlStatus.Controls.AddRange(New Control() {lblState, lblInfo, lblErrors, actRow})

            ' -------- خدمات/حلاقين موجودين هنا بس (أول ربط)
            pnlLocalOnly = Stack()
            pnlLocalOnly.BackColor = ThemeManager.SurfaceLight
            pnlLocalOnly.Margin = New Padding(0, 10, 0, 0)
            pnlLocalOnly.Visible = False
            lblLocalOnly = New Label With {.AutoSize = True, .MaximumSize = New Size(540, 0), .Font = KufamFontManager.GetSemiBold(10.5F), .ForeColor = ThemeManager.TextColor}
            Dim btnUp = MakeButton("ارفعهم أونلاين", True)
            btnUp.Width = 200
            AddHandler btnUp.Click, Sub()
                                        ZexSyncService.ResolveLocalOnly(True)
                                        RenderState()
                                    End Sub
            Dim btnOff = MakeButton("اقفلهم على الجهاز", False)
            btnOff.Width = 200
            AddHandler btnOff.Click, Sub()
                                         If MessageBox.Show("الخدمات والحلاقين اللي مش موجودين في ZEX هيتقفلوا على الجهاز (الفواتير القديمة مش هتتأثر). متأكد؟", "تأكيد",
                                                            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, MessageBoxOptions.RightAlign Or MessageBoxOptions.RtlReading) = DialogResult.Yes Then
                                             ZexSyncService.ResolveLocalOnly(False)
                                             RenderState()
                                         End If
                                     End Sub
            Dim locRow = Row()
            locRow.Controls.AddRange(New Control() {btnUp, btnOff})
            pnlLocalOnly.Controls.AddRange(New Control() {lblLocalOnly, locRow})

            root.Controls.AddRange(New Control() {pnlLink, pnlStatus, pnlLocalOnly})
            Me.Controls.Add(root)
            Me.AcceptButton = btnPair
        End Sub

        Private Sub OnStatus(sender As Object, e As EventArgs)
            If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return
            Try
                Me.BeginInvoke(New MethodInvoker(AddressOf RenderState))
            Catch
            End Try
        End Sub

        Private Sub refreshTimer_Tick(sender As Object, e As EventArgs) Handles refreshTimer.Tick
            RenderState()
        End Sub

        Private Sub RenderState()
            Dim linked = ZexSyncService.IsLinked()
            pnlLink.Visible = Not linked
            pnlStatus.Visible = linked
            If Not linked Then
                pnlLocalOnly.Visible = False
                Return
            End If
            Dim st = ZexSyncService.State
            Select Case st
                Case SyncState.Online
                    lblState.Text = "✓ متزامن — كل الحركات اترفعت"
                    lblState.ForeColor = ThemeManager.Accent
                Case SyncState.Pending
                    lblState.Text = $"⟳ بيرفع… ({ZexSyncService.PendingCount} حركة مستنية)"
                    lblState.ForeColor = ThemeManager.AmberGlow
                Case SyncState.Offline
                    lblState.Text = $"○ أوفلاين — {ZexSyncService.PendingCount} حركة هتترفع لما النت يرجع"
                    lblState.ForeColor = ThemeManager.TextMuted
                Case Else
                    lblState.Text = "⚠ المزامنة واقفة — شوف السبب تحت"
                    lblState.ForeColor = ThemeManager.DangerColor
            End Select
            lblInfo.Text = $"النشاط: {ZexSyncService.LinkedBusiness}    •    الجهاز: {ZexSyncService.LinkedDevice}" & vbCrLf &
                           $"السيرفر: {ZexSyncService.ServerUrl}" & vbCrLf &
                           $"آخر مزامنة ناجحة: {If(String.IsNullOrEmpty(ZexSyncService.LastOkAt), "لسه", ZexSyncService.LastOkAt)}"
            Dim errs = ZexSyncService.LastFailures(3)
            If st = SyncState.Failed OrElse st = SyncState.Offline Then
                Dim lines As New List(Of String)()
                If Not String.IsNullOrEmpty(ZexSyncService.LastMessage) Then lines.Add(ZexSyncService.LastMessage)
                If st = SyncState.Failed Then lines.AddRange(errs)
                lblErrors.Text = String.Join(vbCrLf, lines)
            Else
                lblErrors.Text = ""
            End If
            If String.IsNullOrEmpty(ZexSyncService.PushNewCatalog) Then
                Dim c = ZexSyncService.LocalOnlyCounts()
                pnlLocalOnly.Visible = c(0) + c(1) > 0
                lblLocalOnly.Text = $"فيه {c(0)} خدمة و{c(1)} حلاق على الجهاز بس (مش موجودين في ZEX بنفس الاسم). ترفعهم أونلاين ولا تقفلهم على الجهاز وتشتغل بكتالوج ZEX؟"
            Else
                pnlLocalOnly.Visible = False
            End If
        End Sub

        Private Sub OnPair(sender As Object, e As EventArgs)
            btnPair.Enabled = False
            btnPair.Text = "بيربط…"
            Dim url = txtUrl.Text
            Dim code = txtCode.Text
            Dim worker As New System.ComponentModel.BackgroundWorker()
            Dim err As String = Nothing
            AddHandler worker.DoWork, Sub() err = ZexSyncService.Pair(url, code)
            AddHandler worker.RunWorkerCompleted, Sub()
                                                      btnPair.Enabled = True
                                                      btnPair.Text = "ربط الجهاز"
                                                      If err IsNot Nothing Then
                                                          MessageBox.Show(err, "الربط", MessageBoxButtons.OK, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1, MessageBoxOptions.RightAlign Or MessageBoxOptions.RtlReading)
                                                      Else
                                                          txtCode.Text = ""
                                                          RenderState()
                                                      End If
                                                  End Sub
            worker.RunWorkerAsync()
        End Sub

        Private Sub OnUnlink(sender As Object, e As EventArgs)
            Dim pending = ZexSyncService.PendingCount
            Dim msg = "فك ربط الجهاز من ZEX؟" & If(pending > 0, vbCrLf & $"فيه {pending} حركة لسه ماترفعتش؛ هتفضل على الجهاز لحد ما تربطه تاني.", "")
            If MessageBox.Show(msg, "فك الربط", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2, MessageBoxOptions.RightAlign Or MessageBoxOptions.RtlReading) = DialogResult.Yes Then
                ZexSyncService.Unlink()
                RenderState()
            End If
        End Sub

    End Class

End Namespace
