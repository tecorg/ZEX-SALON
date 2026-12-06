Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports SalonPOS.Helpers
Imports SalonPOS.Models

Namespace SalonPOS.Controls

    ''' <summary>
    ''' Luxury Service Card Control for ZEX SALON POS Catalog.
    ''' Uses 9-slice service_card surface texture and card_bottom_mask glow.
    ''' Displays service icon, authentic Kufam typography, price, and duration.
    ''' </summary>
    Public Class ServiceCardControl
        Inherits UserControl

        Private _service As ServiceItem
        Private _isHovered As Boolean = False
        Private _iconName As String = "haircut_mask"

        Public Event ServiceClicked(sender As Object, service As ServiceItem)

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.DoubleBuffered = True
            Me.Size = New Size(220, 140)
            Me.Margin = New Padding(8)
            Me.BackColor = Color.Transparent
            Me.Cursor = Cursors.Hand
        End Sub

        Public Property ServiceData As ServiceItem
            Get
                Return _service
            End Get
            Set(value As ServiceItem)
                _service = value
                ResolveServiceIcon()
                Me.Invalidate()
            End Set
        End Property

        Private Sub ResolveServiceIcon()
            If _service Is Nothing Then
                _iconName = "haircut_mask"
                Return
            End If

            Dim text As String = (_service.Name & " " & _service.CategoryName).ToLowerInvariant()

            If text.Contains("ذقن") OrElse text.Contains("لحية") OrElse text.Contains("تحديد") Then
                If text.Contains("حلاقة") Then
                    _iconName = "beard_shave_mask"
                Else
                    _iconName = "beard_trim_mask"
                End If
            ElseIf text.Contains("صبغ") OrElse text.Contains("صبغة") OrElse text.Contains("لون") Then
                _iconName = "hair_dye_mask"
            ElseIf text.Contains("استشوار") OrElse text.Contains("سشوار") OrElse text.Contains("مجفف") Then
                _iconName = "hair_dryer_mask"
            ElseIf text.Contains("حمام") OrElse text.Contains("كريم") OrElse text.Contains("ماسك") Then
                _iconName = "cream_treatment_mask"
            ElseIf text.Contains("بشرة") OrElse text.Contains("تنظيف") OrElse text.Contains("بخار") Then
                _iconName = "skin_care_mask"
            ElseIf text.Contains("تدريج") OrElse text.Contains("ماكينة") Then
                _iconName = "hair_clipper_mask"
            Else
                _iconName = "haircut_mask"
            End If
        End Sub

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
            If _service IsNot Nothing Then
                RaiseEvent ServiceClicked(Me, _service)
            End If
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.TextRenderingHint = Drawing.Text.TextRenderingHint.ClearTypeGridFit

            Dim rect As New Rectangle(0, 0, Me.Width, Me.Height)

            ' 1. Draw rounded luxury card surface
            Using br As New SolidBrush(ThemeManager.Surface)
                Using pth = UIStyleHelper.GetRoundedPath(New Rectangle(1, 1, Me.Width - 2, Me.Height - 2), 16)
                    g.FillPath(br, pth)
                End Using
            End Using

            ' 2. Draw card_bottom_mask glow when hovered
            If _isHovered Then
                Dim bottomMask As Bitmap = ZexAssetManager.GetEffectMask("card_bottom_mask")
                If bottomMask IsNot Nothing AndAlso ThemeManager.GlowEnabled Then
                    ZexAssetManager.DrawTintedEffect(g, bottomMask, rect, ThemeManager.Accent, 0.85F, ZexAssetManager.InsetServiceCard)
                End If
                ' Subtle warm border highlight
                Using p As New Pen(ThemeManager.AmberGlow, 1.5F)
                    g.DrawRectangle(p, 1, 1, Me.Width - 2, Me.Height - 2)
                End Using
            Else
                Using p As New Pen(ThemeManager.BorderColor, 1.0F)
                    g.DrawRectangle(p, 1, 1, Me.Width - 2, Me.Height - 2)
                End Using
            End If

            ' 3. Render Service Icon
            Dim iconSize As Integer = 28
            Dim iconX As Integer = Me.Width - iconSize - 16
            Dim iconY As Integer = 14
            Dim iconColor As Color = If(_isHovered, ThemeManager.AmberGlow, ThemeManager.TextMuted)
            Dim iconBmp As Bitmap = ZexAssetManager.GetTintedIcon(_iconName, iconColor, iconSize)
            If iconBmp IsNot Nothing Then
                g.DrawImage(iconBmp, iconX, iconY, iconSize, iconSize)
            End If

            ' 4. Render Service Name (Kufam SemiBold)
            Dim name As String = If(_service IsNot Nothing, _service.Name, "خدمة")
            Dim nameRect As New RectangleF(14, 14, Me.Width - iconSize - 36, 42)
            Using fName As Font = KufamFontManager.GetSemiBold(12.5F)
                Using brName As New SolidBrush(ThemeManager.TextColor)
                    Dim sf As New StringFormat With {
                        .Alignment = StringAlignment.Far,
                        .LineAlignment = StringAlignment.Near,
                        .Trimming = StringTrimming.EllipsisWord
                    }
                    g.DrawString(name, fName, brName, nameRect, sf)
                End Using
            End Using

            ' 5. Separator line
            Using pSep As New Pen(ThemeManager.BorderColor, 1.0F)
                g.DrawLine(pSep, 12, 62, Me.Width - 12, 62)
            End Using

            ' 6. Price & Duration Row
            Dim priceStr As String = If(_service IsNot Nothing, String.Format("{0:N0} ج.م", _service.Price), "0 ج.م")
            Dim durationVal As Integer = If(_service IsNot Nothing, _service.DurationMinutes, 15)
            Dim durationStr As String = String.Format("⏳ {0} دقيقة", durationVal)

            ' Price on Right / Center
            Using fPrice As Font = KufamFontManager.GetBold(16.0F)
                Using brPrice As New SolidBrush(ThemeManager.AmberGlow)
                    Dim sfPrice As New StringFormat With {
                        .Alignment = StringAlignment.Center,
                        .LineAlignment = StringAlignment.Center
                    }
                    g.DrawString(priceStr, fPrice, brPrice, New RectangleF(12, 68, Me.Width - 24, 34), sfPrice)
                End Using
            End Using

            ' Duration on Bottom
            Using fDur As Font = KufamFontManager.GetRegular(10.0F)
                Using brDur As New SolidBrush(ThemeManager.TextMuted)
                    Dim sfDur As New StringFormat With {
                        .Alignment = StringAlignment.Center,
                        .LineAlignment = StringAlignment.Center
                    }
                    g.DrawString(durationStr, fDur, brDur, New RectangleF(12, 104, Me.Width - 24, 24), sfDur)
                End Using
            End Using
        End Sub

    End Class

End Namespace
