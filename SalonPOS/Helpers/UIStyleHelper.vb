Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Namespace SalonPOS.Helpers

    ''' <summary>
    ''' Unified Visual Style & Branding Helper for ZEX SALON Luxury Dark UI.
    ''' Coordinates color palette, typography (Kufam), and control stylings.
    ''' Strictly enforces NO blue and NO green rule across all screens.
    ''' </summary>
    Public Class UIStyleHelper

        ' Palette mapped to centralized ThemeManager
        Public Shared ReadOnly Property PrimaryColor As Color
            Get
                Return ThemeManager.Accent
            End Get
        End Property

        Public Shared ReadOnly Property DarkHeaderColor As Color
            Get
                Return ThemeManager.Surface
            End Get
        End Property

        Public Shared ReadOnly Property LightBgColor As Color
            Get
                Return ThemeManager.Background
            End Get
        End Property

        Public Shared ReadOnly Property CardBorderColor As Color
            Get
                Return ThemeManager.BorderColor
            End Get
        End Property

        Public Shared ReadOnly Property ZexNavy As Color
            Get
                Return ThemeManager.TextColor
            End Get
        End Property

        Public Shared ReadOnly Property ZexGold As Color
            Get
                Return ThemeManager.AmberGlow
            End Get
        End Property

        Public Shared ReadOnly Property ZexTextDark As Color
            Get
                Return ThemeManager.TextColor
            End Get
        End Property

        Public Shared ReadOnly Property ZexTextMuted As Color
            Get
                Return ThemeManager.TextMuted
            End Get
        End Property

        Public Shared ReadOnly Property ZexBorder As Color
            Get
                Return ThemeManager.BorderColor
            End Get
        End Property

        ' Status Colors for Chairs & Badges (Neutral, Amber, Orange - ZERO Green, ZERO Blue)
        Public Shared ReadOnly Property ColorAvailable As Color
            Get
                Return Color.FromArgb(70, 70, 75) ' Neutral dark gray
            End Get
        End Property

        Public Shared ReadOnly Property ColorInService As Color
            Get
                Return ThemeManager.AmberGlow ' Warm Amber #FFB84D
            End Get
        End Property

        Public Shared ReadOnly Property ColorWaitingPayment As Color
            Get
                Return ThemeManager.Accent ' Executive Orange #E65100
            End Get
        End Property

        ' Actions (Zero Green, Zero Blue)
        Public Shared ReadOnly Property ActionGreen As Color
            Get
                Return ThemeManager.Accent ' Replaced with Accent Orange
            End Get
        End Property

        Public Shared ReadOnly Property ActionRed As Color
            Get
                Return ThemeManager.DangerColor ' Dark Red #A83224
            End Get
        End Property

        ' Typography: Kufam Font Engine
        Public Shared Function GetFont(size As Single, Optional style As FontStyle = FontStyle.Regular) As Font
            If style = FontStyle.Bold Then
                Return KufamFontManager.GetBold(size)
            Else
                Return KufamFontManager.GetRegular(size)
            End If
        End Function

        Public Shared ReadOnly Property FontTitle As Font
            Get
                Return KufamFontManager.GetBold(18.0F)
            End Get
        End Property

        Public Shared ReadOnly Property FontSubtitle As Font
            Get
                Return KufamFontManager.GetSemiBold(13.5F)
            End Get
        End Property

        Public Shared ReadOnly Property FontCardTitle As Font
            Get
                Return KufamFontManager.GetSemiBold(14.0F)
            End Get
        End Property

        Public Shared ReadOnly Property FontRegular As Font
            Get
                Return KufamFontManager.GetRegular(11.5F)
            End Get
        End Property

        Public Shared ReadOnly Property FontBold As Font
            Get
                Return KufamFontManager.GetBold(11.5F)
            End Get
        End Property

        Public Shared ReadOnly Property FontPrice As Font
            Get
                Return KufamFontManager.GetBold(16.0F)
            End Get
        End Property

        Public Shared Sub ApplyFormDefaults(form As Form)
            form.RightToLeft = RightToLeft.Yes
            form.RightToLeftLayout = False
            form.Font = FontRegular
            form.BackColor = ThemeManager.Background
            form.ForeColor = ThemeManager.TextColor
            form.StartPosition = FormStartPosition.CenterScreen
            form.AutoScaleMode = AutoScaleMode.Dpi

            ' Apply official application icon
            Try
                form.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath)
            Catch
            End Try

            ' Luxury clean light beige background (no black celestial image)
            form.BackgroundImage = Nothing

            Try
                Dim prop = GetType(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic)
                If prop IsNot Nothing Then prop.SetValue(form, True, Nothing)
            Catch
            End Try
            Try
                Dim appIcon = ZexAssetManager.GetAppIcon()
                If appIcon IsNot Nothing Then form.Icon = appIcon
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' Recursively applies dark luxury styling and Kufam typography to all child controls in a container.
        ''' Eliminates light panels, white backgrounds, and hardcoded blue/green artifacts.
        ''' </summary>
        Public Shared Sub StyleControlHierarchy(parent As Control)
            If parent Is Nothing Then Return

            For Each c As Control In parent.Controls
                If TypeOf c Is GroupBox Then
                    Dim grp As GroupBox = DirectCast(c, GroupBox)
                    grp.BackColor = ThemeManager.Surface
                    grp.ForeColor = ThemeManager.TextColor
                    grp.Font = FontBold
                    StyleControlHierarchy(grp)
                ElseIf TypeOf c Is Panel Then
                    Dim pnl As Panel = DirectCast(c, Panel)
                    ' Keep panels with specific custom colors if they are header/accent; otherwise use Surface/Background
                    If pnl.BackColor = Color.White OrElse pnl.BackColor = Color.FromArgb(240, 244, 248) OrElse pnl.BackColor = Color.FromArgb(247, 248, 250) OrElse pnl.BackColor = Color.FromArgb(235, 240, 245) OrElse pnl.BackColor = Color.FromArgb(240, 248, 240) Then
                        pnl.BackColor = ThemeManager.Surface
                    End If
                    pnl.ForeColor = ThemeManager.TextColor
                    StyleControlHierarchy(pnl)
                ElseIf TypeOf c Is TextBox Then
                    Dim txt As TextBox = DirectCast(c, TextBox)
                    txt.BackColor = ThemeManager.SurfaceElevated
                    txt.ForeColor = ThemeManager.TextColor
                    txt.Font = FontRegular
                    AttachEnglishDigitsNormalizer(txt)
                ElseIf TypeOf c Is ComboBox Then
                    Dim cbo As ComboBox = DirectCast(c, ComboBox)
                    cbo.BackColor = ThemeManager.SurfaceElevated
                    cbo.ForeColor = ThemeManager.TextColor
                    cbo.Font = FontRegular
                    cbo.FlatStyle = FlatStyle.Flat
                ElseIf TypeOf c Is CheckBox Then
                    Dim chk As CheckBox = DirectCast(c, CheckBox)
                    chk.ForeColor = ThemeManager.TextColor
                    chk.Font = FontRegular
                ElseIf TypeOf c Is RadioButton Then
                    Dim rdo As RadioButton = DirectCast(c, RadioButton)
                    rdo.ForeColor = ThemeManager.TextColor
                    rdo.Font = FontRegular
                ElseIf TypeOf c Is Label Then
                    Dim lbl As Label = DirectCast(c, Label)
                    If lbl.ForeColor = Color.Black OrElse lbl.ForeColor = Color.DimGray OrElse lbl.ForeColor = Color.Gray Then
                        lbl.ForeColor = ThemeManager.TextMuted
                    ElseIf lbl.ForeColor = Color.FromArgb(44, 62, 80) Then
                        lbl.ForeColor = ThemeManager.TextColor
                    End If
                ElseIf TypeOf c Is DataGridView Then
                    ApplyDataGridStyle(DirectCast(c, DataGridView))
                ElseIf c.HasChildren Then
                    StyleControlHierarchy(c)
                End If
            Next
        End Sub

        Public Shared Sub ApplyButtonFlat(btn As Button, bg As Color, fg As Color)
            btn.FlatStyle = FlatStyle.Flat
            btn.FlatAppearance.BorderSize = 0
            btn.BackColor = bg
            btn.ForeColor = fg
            btn.Font = KufamFontManager.GetSemiBold(12.0F)
            btn.Cursor = Cursors.Hand
        End Sub

        Public Shared Sub ApplyButtonFlatWithBorder(btn As Button, bg As Color, fg As Color, borderColor As Color, borderWidth As Integer)
            btn.FlatStyle = FlatStyle.Flat
            btn.FlatAppearance.BorderSize = borderWidth
            btn.FlatAppearance.BorderColor = borderColor
            btn.BackColor = bg
            btn.ForeColor = fg
            btn.Font = KufamFontManager.GetSemiBold(12.0F)
            btn.Cursor = Cursors.Hand
        End Sub

        ''' <summary>
        ''' Applies luxury pill shape (CornerRadius = 50px) to button with smooth hover glow and anti-aliased curves.
        ''' </summary>
        Public Shared Sub ApplyPillButton(btn As Button, bg As Color, fg As Color, Optional cornerRadius As Integer = 50)
            btn.FlatStyle = FlatStyle.Flat
            btn.FlatAppearance.BorderSize = 0
            btn.BackColor = Color.Transparent
            btn.ForeColor = fg
            btn.Cursor = Cursors.Hand
            btn.Font = KufamFontManager.GetSemiBold(11.5F)

            Dim isHovered As Boolean = False
            AddHandler btn.MouseEnter, Sub()
                                           isHovered = True
                                           btn.Invalidate()
                                       End Sub
            AddHandler btn.MouseLeave, Sub()
                                           isHovered = False
                                           btn.Invalidate()
                                       End Sub

            AddHandler btn.Paint, Sub(s, e)
                                      Dim g = e.Graphics
                                      g.SmoothingMode = SmoothingMode.AntiAlias
                                      Dim glowMargin = 2
                                      Dim drawRect = New Rectangle(glowMargin, glowMargin, btn.Width - (glowMargin * 2) - 1, btn.Height - (glowMargin * 2) - 1)
                                      Dim rad = Math.Min(cornerRadius, drawRect.Height \ 2)

                                      Using path = GetRoundedPath(drawRect, rad)
                                          Dim fillCol = If(isHovered, Color.FromArgb(Math.Min(255, bg.R + 25), Math.Min(255, bg.G + 25), Math.Min(255, bg.B + 25)), bg)
                                          Using brFill As New SolidBrush(fillCol)
                                              g.FillPath(brFill, path)
                                          End Using

                                          If isHovered Then
                                              Using pGlow As New Pen(Color.FromArgb(90, ThemeManager.AmberGlow), 2.5F)
                                                  g.DrawPath(pGlow, path)
                                              End Using
                                          Else
                                              Using pBorder As New Pen(Color.FromArgb(60, 60, 68), 1.0F)
                                                  g.DrawPath(pBorder, path)
                                              End Using
                                          End If

                                          Using brText As New SolidBrush(fg),
                                                sf As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                                              g.DrawString(btn.Text, btn.Font, brText, drawRect, sf)
                                          End Using
                                      End Using
                                  End Sub
        End Sub

        ''' <summary>
        ''' Applies luxury pill shape (CornerRadius = 50px), blurred neon glow on hover,
        ''' and persistent neon glow when active/focused.
        ''' </summary>
        Public Shared Sub ApplyPillContainerStyle(pnl As Panel, Optional cornerRadius As Integer = 50)
            pnl.BorderStyle = BorderStyle.None
            pnl.BackColor = Color.Transparent
            Try
                Dim prop = GetType(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic)
                If prop IsNot Nothing Then prop.SetValue(pnl, True, Nothing)
            Catch
            End Try

            Dim isHovered As Boolean = False
            Dim isFocused As Boolean = False

            AddHandler pnl.MouseEnter, Sub()
                                           isHovered = True
                                           pnl.Invalidate()
                                       End Sub
            AddHandler pnl.MouseLeave, Sub()
                                           If Not pnl.ClientRectangle.Contains(pnl.PointToClient(Cursor.Position)) Then
                                               isHovered = False
                                               pnl.Invalidate()
                                           End If
                                       End Sub

            For Each ctrl As Control In pnl.Controls
                AddHandler ctrl.MouseEnter, Sub()
                                                isHovered = True
                                                pnl.Invalidate()
                                            End Sub
                AddHandler ctrl.MouseLeave, Sub()
                                                If Not pnl.ClientRectangle.Contains(pnl.PointToClient(Cursor.Position)) Then
                                                    isHovered = False
                                                    pnl.Invalidate()
                                                End If
                                            End Sub
                AddHandler ctrl.GotFocus, Sub()
                                              isFocused = True
                                              pnl.Invalidate()
                                          End Sub
                AddHandler ctrl.LostFocus, Sub()
                                               isFocused = False
                                               pnl.Invalidate()
                                           End Sub
            Next

            AddHandler pnl.Paint, Sub(s, e)
                                      Dim g = e.Graphics
                                      g.SmoothingMode = SmoothingMode.AntiAlias
                                      Dim glowMargin = 3
                                      Dim drawRect = New Rectangle(glowMargin, glowMargin, pnl.Width - (glowMargin * 2) - 1, pnl.Height - (glowMargin * 2) - 1)
                                      Dim rad = Math.Min(cornerRadius, drawRect.Height \ 2)

                                      Using path = GetRoundedPath(drawRect, rad)
                                          Using brFill As New SolidBrush(ThemeManager.Surface)
                                              g.FillPath(brFill, path)
                                          End Using

                                          If isFocused Then
                                              Using pBlur1 As New Pen(Color.FromArgb(45, ThemeManager.Accent), 6.0F)
                                                  g.DrawPath(pBlur1, path)
                                              End Using
                                              Using pBlur2 As New Pen(Color.FromArgb(110, ThemeManager.AmberGlow), 3.0F)
                                                  g.DrawPath(pBlur2, path)
                                              End Using
                                              Using pSharp As New Pen(ThemeManager.Accent, 1.8F)
                                                  g.DrawPath(pSharp, path)
                                              End Using
                                          ElseIf isHovered Then
                                              Using pBlur1 As New Pen(Color.FromArgb(35, ThemeManager.Accent), 5.0F)
                                                  g.DrawPath(pBlur1, path)
                                              End Using
                                              Using pBlur2 As New Pen(Color.FromArgb(85, ThemeManager.AmberGlow), 2.5F)
                                                  g.DrawPath(pBlur2, path)
                                              End Using
                                              Using pEdge As New Pen(Color.FromArgb(220, ThemeManager.Accent), 1.2F)
                                                  g.DrawPath(pEdge, path)
                                              End Using
                                          Else
                                              Using pNormal As New Pen(ThemeManager.BorderColor, 1.0F)
                                                  g.DrawPath(pNormal, path)
                                              End Using
                                          End If
                                      End Using
                                  End Sub
        End Sub

        Public Shared Function GetRoundedPath(rect As Rectangle, radius As Integer) As GraphicsPath
            Dim path As New GraphicsPath()
            Dim d As Integer = radius * 2
            If d > rect.Height Then d = rect.Height
            If d > rect.Width Then d = rect.Width

            path.AddArc(rect.X, rect.Y, d, d, 180, 90)
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90)
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90)
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90)
            path.CloseFigure()
            Return path
        End Function

        ''' <summary>
        ''' Applies executive ZEX SALON luxury dark styling to DataGridView controls across all screens.
        ''' </summary>
        Public Shared Sub ApplyDataGridStyle(dgv As DataGridView)
            dgv.EnableHeadersVisualStyles = False
            dgv.RightToLeft = RightToLeft.Yes
            dgv.Font = KufamFontManager.GetRegular(11.0F)
            dgv.BackgroundColor = ThemeManager.Background
            dgv.BorderStyle = BorderStyle.None
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
            dgv.GridColor = ThemeManager.BorderColor
            dgv.RowHeadersVisible = False
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect
            dgv.MultiSelect = False
            dgv.RowTemplate.Height = 40
            dgv.AllowUserToResizeRows = False

            ' Executive Header Style (#1A1A1D) with Kufam Bold and Warm Light text
            dgv.ColumnHeadersHeight = 44
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
            dgv.ColumnHeadersDefaultCellStyle.BackColor = ThemeManager.SurfaceElevated
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = ThemeManager.TextColor
            dgv.ColumnHeadersDefaultCellStyle.Font = KufamFontManager.GetSemiBold(12.0F)
            dgv.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            ' Default Cell Style (#1A1A1D / Alternating #222225)
            dgv.DefaultCellStyle.BackColor = ThemeManager.Surface
            dgv.DefaultCellStyle.ForeColor = ThemeManager.TextColor
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 237, 213)
            dgv.DefaultCellStyle.SelectionForeColor = Color.FromArgb(194, 65, 12)
            dgv.DefaultCellStyle.Font = KufamFontManager.GetRegular(11.0F)
            dgv.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 244, 238)
            dgv.AlternatingRowsDefaultCellStyle.ForeColor = ThemeManager.TextColor
            dgv.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 237, 213)
            dgv.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.FromArgb(194, 65, 12)

            ' Watermark hint on empty tables to eliminate pitch black voids
            AddHandler dgv.Paint, Sub(s As Object, pe As PaintEventArgs)
                                      If dgv.Rows.Count = 0 Then
                                          Dim hint As String = "لا توجد سجلات لعرضها حالياً"
                                          Dim sf As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                                          Dim textRect As New Rectangle(0, dgv.ColumnHeadersHeight, dgv.Width, Math.Max(60, dgv.Height - dgv.ColumnHeadersHeight))
                                          Using br As New SolidBrush(Color.FromArgb(140, ThemeManager.TextMuted.R, ThemeManager.TextMuted.G, ThemeManager.TextMuted.B))
                                              pe.Graphics.DrawString(hint, KufamFontManager.GetRegular(11.0F), br, textRect, sf)
                                          End Using
                                      End If
                                  End Sub
        End Sub

    
        Public Shared Sub AttachEnglishDigitsNormalizer(txt As TextBox)
            If txt Is Nothing Then Return
            AddHandler txt.KeyPress, Sub(s As Object, e As KeyPressEventArgs)
                Dim ch = e.KeyChar
                If ch >= ChrW(&H0660) AndAlso ch <= ChrW(&H0669) Then
                    e.KeyChar = ChrW(AscW("0"c) + (AscW(ch) - &H0660))
                ElseIf ch >= ChrW(&H06F0) AndAlso ch <= ChrW(&H06F9) Then
                    e.KeyChar = ChrW(AscW("0"c) + (AscW(ch) - &H06F0))
                End If
            End Sub
            AddHandler txt.TextChanged, Sub(s As Object, e As EventArgs)
                Dim t = TryCast(s, TextBox)
                If t Is Nothing OrElse String.IsNullOrEmpty(t.Text) Then Return
                Dim norm = NormalizeToEnglishDigits(t.Text)
                If norm <> t.Text Then
                    Dim sel = t.SelectionStart
                    t.Text = norm
                    t.SelectionStart = Math.Min(sel, t.Text.Length)
                End If
            End Sub
        End Sub

        Public Shared Function NormalizeToEnglishDigits(input As String) As String
            If String.IsNullOrEmpty(input) Then Return input
            Dim sb As New System.Text.StringBuilder(input.Length)
            For Each ch In input
                If ch >= ChrW(&H0660) AndAlso ch <= ChrW(&H0669) Then
                    sb.Append(ChrW(AscW("0"c) + (AscW(ch) - &H0660)))
                ElseIf ch >= ChrW(&H06F0) AndAlso ch <= ChrW(&H06F9) Then
                    sb.Append(ChrW(AscW("0"c) + (AscW(ch) - &H06F0)))
                Else
                    sb.Append(ch)
                End If
            Next
            Return sb.ToString()
        End Function

End Class

End Namespace
