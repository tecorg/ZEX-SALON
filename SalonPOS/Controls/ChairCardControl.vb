Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports SalonPOS.Helpers
Imports SalonPOS.Models

Namespace SalonPOS.Controls

    ''' <summary>
    ''' Luxury Executive Chair Card Control for ZEX SALON.
    ''' Uses 9-slice chair surface texture and chair_selected_mask glow.
    ''' Conveys status via text + symbol + contrast (Available: ○ Neutral, Busy: ⏳ Amber, Selected: ★ Orange).
    ''' </summary>
    Public Class ChairCardControl
        Inherits UserControl

        Private _chair As Chair
        Private _isSelected As Boolean = False
        Private _isHovered As Boolean = False

        Public Event ChairClicked(sender As Object, chair As Chair)

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.DoubleBuffered = True
            Me.Size = New Size(220, 150)
            Me.Margin = New Padding(8)
            Me.BackColor = Color.Transparent
            Me.Cursor = Cursors.Hand
        End Sub

        Public Property ChairData As Chair
            Get
                Return _chair
            End Get
            Set(value As Chair)
                _chair = value
                Me.Invalidate()
            End Set
        End Property

        Public Property IsSelected As Boolean
            Get
                Return _isSelected
            End Get
            Set(value As Boolean)
                _isSelected = value
                Me.Invalidate()
            End Set
        End Property

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            MyBase.OnMouseEnter(e)
            _isHovered = True
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            MyBase.OnMouseLeave(e)
            _isHovered = False
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnClick(e As EventArgs)
            MyBase.OnClick(e)
            If _chair IsNot Nothing Then
                RaiseEvent ChairClicked(Me, _chair)
            End If
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.TextRenderingHint = Drawing.Text.TextRenderingHint.ClearTypeGridFit

            Dim rect As New Rectangle(0, 0, Me.Width, Me.Height)

            ' 1. Draw rounded luxury chair surface
            Using br As New SolidBrush(ThemeManager.Surface)
                Using pth = UIStyleHelper.GetRoundedPath(New Rectangle(1, 1, Me.Width - 2, Me.Height - 2), 16)
                    g.FillPath(br, pth)
                End Using
            End Using

            ' 2. Determine state & status
            Dim statusText As String = "○ متاح"
            Dim statusColor As Color = ThemeManager.TextMuted
            Dim isOccupied As Boolean = False

            If _chair IsNot Nothing Then
                If _chair.CurrentStatus = ChairStatus.IN_SERVICE Then
                    isOccupied = True
                    statusText = "⏳ مشغول"
                    statusColor = ThemeManager.AmberGlow
                ElseIf _chair.CurrentStatus = ChairStatus.WAITING_PAYMENT Then
                    isOccupied = True
                    statusText = "● في انتظار الدفع"
                    statusColor = ThemeManager.Accent
                Else
                    statusText = "○ متاح للخدمة"
                    statusColor = ThemeManager.TextMuted
                End If
            End If

            ' 3. Draw Selected / Hover effect
            If _isSelected Then
                Dim selMask As Bitmap = ZexAssetManager.GetEffectMask("chair_selected_mask")
                If selMask IsNot Nothing AndAlso ThemeManager.GlowEnabled Then
                    ZexAssetManager.DrawTintedEffect(g, selMask, rect, ThemeManager.Accent, 0.9F, ZexAssetManager.InsetChair)
                End If
                ' Orange border
                Using p As New Pen(ThemeManager.Accent, 2.0F)
                    g.DrawRectangle(p, 1, 1, Me.Width - 2, Me.Height - 2)
                End Using
            ElseIf _isHovered Then
                Using p As New Pen(ThemeManager.AmberGlow, 1.5F)
                    g.DrawRectangle(p, 1, 1, Me.Width - 2, Me.Height - 2)
                End Using
            End If

            ' 4. Draw Content Text using Kufam
            Dim chairName As String = If(_chair IsNot Nothing, _chair.Name, "كرسي")
            Dim rightMargin As Integer = 14
            Dim leftMargin As Integer = 14

            ' Chair Name & Status Header Row
            Using fChairName As Font = KufamFontManager.GetBold(13.0F)
                Dim nameSize As SizeF = g.MeasureString(chairName, fChairName)
                Dim nameRect As New RectangleF(Me.Width - rightMargin - nameSize.Width, 12, nameSize.Width, nameSize.Height)
                Using brName As New SolidBrush(ThemeManager.TextColor)
                    g.DrawString(chairName, fChairName, brName, nameRect)
                End Using
            End Using

            Using fStatus As Font = KufamFontManager.GetSemiBold(10.5F)
                Dim statusSize As SizeF = g.MeasureString(statusText, fStatus)
                Dim statusRect As New RectangleF(leftMargin, 13, statusSize.Width, statusSize.Height)
                Using brStatus As New SolidBrush(statusColor)
                    g.DrawString(statusText, fStatus, brStatus, statusRect)
                End Using
            End Using

            ' Separator line
            Using pSep As New Pen(ThemeManager.BorderColor, 1.0F)
                g.DrawLine(pSep, 12, 38, Me.Width - 12, 38)
            End Using

            ' Details: Employee, Customer, Time / Total
            If isOccupied Then
                Dim empName As String = If(String.IsNullOrWhiteSpace(_chair.CurrentEmployeeName), "المشغل: غير محدد", "المشغل: " & _chair.CurrentEmployeeName)
                Dim custName As String = If(String.IsNullOrWhiteSpace(_chair.CurrentCustomerName), "عميل نقدي", _chair.CurrentCustomerName)
                Dim elapsedMinutes As Integer = 0
                If _chair.ServiceStartedAt.HasValue Then
                    elapsedMinutes = CInt(Math.Max(0, (DateTime.Now - _chair.ServiceStartedAt.Value).TotalMinutes))
                End If
                Dim timeStr As String = String.Format("الوقت: {0} دقيقة", elapsedMinutes)
                Dim totalStr As String = String.Format("{0:N0} ج.م", _chair.ActiveTotalAmount)

                Using fDetails As Font = KufamFontManager.GetRegular(10.5F)
                    Using brMuted As New SolidBrush(ThemeManager.TextMuted)
                        ' Employee
                        g.DrawString(empName, fDetails, brMuted, New RectangleF(12, 45, Me.Width - 24, 20), New StringFormat With {.Alignment = StringAlignment.Far})
                        ' Customer
                        g.DrawString("العميل: " & custName, fDetails, brMuted, New RectangleF(12, 68, Me.Width - 24, 20), New StringFormat With {.Alignment = StringAlignment.Far})
                        ' Time
                        g.DrawString(timeStr, fDetails, brMuted, New RectangleF(12, 92, Me.Width - 24, 20), New StringFormat With {.Alignment = StringAlignment.Far})
                    End Using
                End Using

                ' Total Amount Badge
                Using fTotal As Font = KufamFontManager.GetBold(13.0F)
                    Using brAccent As New SolidBrush(ThemeManager.AmberGlow)
                        g.DrawString(totalStr, fTotal, brAccent, New RectangleF(12, 115, Me.Width - 24, 24), New StringFormat With {.Alignment = StringAlignment.Near})
                    End Using
                End Using
            Else
                ' Available idle state
                Using fEmpty As Font = KufamFontManager.GetRegular(11.0F)
                    Using brMuted As New SolidBrush(ThemeManager.TextMuted)
                        Dim emptyFormat As New StringFormat With {
                            .Alignment = StringAlignment.Center,
                            .LineAlignment = StringAlignment.Center
                        }
                        g.DrawString("الكرسي شاغر وجاهز للاستقبال" & vbCrLf & "اضغط للبدء", fEmpty, brMuted, New RectangleF(12, 45, Me.Width - 24, 85), emptyFormat)
                    End Using
                End Using
            End If
        End Sub

    End Class

End Namespace
