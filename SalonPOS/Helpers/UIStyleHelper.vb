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
                Return ThemeManager.Surface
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
            Try
                Dim prop = GetType(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic)
                If prop IsNot Nothing Then prop.SetValue(form, True, Nothing)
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
            dgv.ColumnHeadersDefaultCellStyle.BackColor = ThemeManager.Surface
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = ThemeManager.AmberGlow
            dgv.ColumnHeadersDefaultCellStyle.Font = KufamFontManager.GetSemiBold(12.0F)
            dgv.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            ' Default Cell Style (#1A1A1D / Alternating #222225)
            dgv.DefaultCellStyle.BackColor = ThemeManager.Surface
            dgv.DefaultCellStyle.ForeColor = ThemeManager.TextColor
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(55, 35, 20)
            dgv.DefaultCellStyle.SelectionForeColor = ThemeManager.AmberGlow
            dgv.DefaultCellStyle.Font = KufamFontManager.GetRegular(11.0F)
            dgv.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(30, 30, 34)
            dgv.AlternatingRowsDefaultCellStyle.ForeColor = ThemeManager.TextColor
            dgv.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(55, 35, 20)
            dgv.AlternatingRowsDefaultCellStyle.SelectionForeColor = ThemeManager.AmberGlow
        End Sub

    End Class

End Namespace
