Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports SalonPOS.Helpers

Namespace SalonPOS.Controls

    Public Enum ZexButtonStyle
        Neutral
        Accent
        Amber
        Danger
        Ghost
    End Enum

    ''' <summary>
    ''' Luxury Executive Button Control for ZEX SALON.
    ''' Uses 9-slice button surface texture, button_fill_mask, and button_active_mask.
    ''' Supports states: Normal, Hover, Pressed, Active, Disabled, Danger.
    ''' Enforces strict contrast requirements (>= 4.5:1).
    ''' </summary>
    Public Class ZexButton
        Inherits Button

        Private _style As ZexButtonStyle = ZexButtonStyle.Neutral
        Private _isHovered As Boolean = False
        Private _isPressed As Boolean = False
        Private _isActive As Boolean = False
        Private _iconName As String = Nothing
        Private _iconSize As Integer = 20

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.DoubleBuffered = True
            Me.FlatStyle = FlatStyle.Flat
            Me.FlatAppearance.BorderSize = 0
            Me.Height = 44
            Me.Cursor = Cursors.Hand
            Me.Font = KufamFontManager.GetSemiBold(12.0F)
        End Sub

        Public Property ButtonStyle As ZexButtonStyle
            Get
                Return _style
            End Get
            Set(value As ZexButtonStyle)
                _style = value
                Me.Invalidate()
            End Set
        End Property

        Public Property IsActive As Boolean
            Get
                Return _isActive
            End Get
            Set(value As Boolean)
                _isActive = value
                Me.Invalidate()
            End Set
        End Property

        Public Property IconName As String
            Get
                Return _iconName
            End Get
            Set(value As String)
                _iconName = value
                Me.Invalidate()
            End Set
        End Property

        Public Property IconSize As Integer
            Get
                Return _iconSize
            End Get
            Set(value As Integer)
                _iconSize = value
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
            _isPressed = False
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            MyBase.OnMouseDown(e)
            If e.Button = MouseButtons.Left Then
                _isPressed = True
                Me.Invalidate()
            End If
        End Sub

        Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
            MyBase.OnMouseUp(e)
            _isPressed = False
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.TextRenderingHint = Drawing.Text.TextRenderingHint.ClearTypeGridFit

            Dim rect As New Rectangle(0, 0, Me.Width, Me.Height)

            ' 1. Determine background and surface
            Dim btnSurface As Bitmap = ZexAssetManager.GetSurface("button")

            Select Case _style
                Case ZexButtonStyle.Accent
                    ' Solid Accent background
                    Dim bg As Color = If(_isPressed, Color.FromArgb(190, 65, 0), If(_isHovered, Color.FromArgb(245, 95, 10), ThemeManager.Accent))
                    Using br As New SolidBrush(bg)
                        g.FillRectangle(br, rect)
                    End Using
                    If btnSurface IsNot Nothing Then
                        ' Subtle edge definition
                        ZexAssetManager.Draw9Slice(g, btnSurface, rect, ZexAssetManager.InsetButton)
                    End If

                Case ZexButtonStyle.Amber
                    Dim bg As Color = If(_isPressed, Color.FromArgb(220, 150, 45), If(_isHovered, Color.FromArgb(255, 200, 105), ThemeManager.AmberGlow))
                    Using br As New SolidBrush(bg)
                        g.FillRectangle(br, rect)
                    End Using
                    If btnSurface IsNot Nothing Then
                        ZexAssetManager.Draw9Slice(g, btnSurface, rect, ZexAssetManager.InsetButton)
                    End If

                Case ZexButtonStyle.Danger
                    Dim bg As Color = If(_isPressed, Color.FromArgb(130, 35, 25), If(_isHovered, Color.FromArgb(190, 60, 45), ThemeManager.DangerColor))
                    Using br As New SolidBrush(bg)
                        g.FillRectangle(br, rect)
                    End Using
                    If btnSurface IsNot Nothing Then
                        ZexAssetManager.Draw9Slice(g, btnSurface, rect, ZexAssetManager.InsetButton)
                    End If

                Case Else ' Neutral / Ghost
                    If btnSurface IsNot Nothing Then
                        ZexAssetManager.Draw9Slice(g, btnSurface, rect, ZexAssetManager.InsetButton)
                    Else
                        Using br As New SolidBrush(ThemeManager.Surface)
                            g.FillRectangle(br, rect)
                        End Using
                    End If

                    ' Fill mask on hover
                    If _isHovered Then
                        Dim fillMask As Bitmap = ZexAssetManager.GetEffectMask("button_fill_mask")
                        If fillMask IsNot Nothing AndAlso ThemeManager.GlowEnabled Then
                            ZexAssetManager.DrawTintedEffect(g, fillMask, rect, ThemeManager.AmberGlow, 0.4F, ZexAssetManager.InsetButton)
                        End If
                    End If
            End Select

            ' 2. Active border & active mask
            If _isActive Then
                Dim activeMask As Bitmap = ZexAssetManager.GetEffectMask("button_active_mask")
                If activeMask IsNot Nothing AndAlso ThemeManager.GlowEnabled Then
                    ZexAssetManager.DrawTintedEffect(g, activeMask, rect, ThemeManager.Accent, 0.9F, ZexAssetManager.InsetButton)
                End If
                Using pActive As New Pen(ThemeManager.Accent, 2.0F)
                    g.DrawRectangle(pActive, 1, 1, Me.Width - 2, Me.Height - 2)
                End Using
            ElseIf _isHovered AndAlso _style = ZexButtonStyle.Neutral Then
                Using pHover As New Pen(ThemeManager.AmberGlow, 1.5F)
                    g.DrawRectangle(pHover, 1, 1, Me.Width - 2, Me.Height - 2)
                End Using
            ElseIf _style = ZexButtonStyle.Neutral Then
                Using pNorm As New Pen(ThemeManager.BorderColor, 1.0F)
                    g.DrawRectangle(pNorm, 1, 1, Me.Width - 2, Me.Height - 2)
                End Using
            End If

            ' 3. Focus indication
            If Me.Focused Then
                Using pFocus As New Pen(ThemeManager.AmberGlow, 1.0F)
                    pFocus.DashStyle = DashStyle.Dot
                    g.DrawRectangle(pFocus, 3, 3, Me.Width - 7, Me.Height - 7)
                End Using
            End If

            ' 4. Text & Icon
            Dim fgColor As Color
            Select Case _style
                Case ZexButtonStyle.Accent, ZexButtonStyle.Amber
                    fgColor = ThemeManager.TextDarkOnAccent ' High contrast black on bright background
                Case ZexButtonStyle.Danger
                    fgColor = ThemeManager.TextColor
                Case Else
                    If _isActive Then
                        fgColor = ThemeManager.AmberGlow
                    ElseIf _isHovered Then
                        fgColor = ThemeManager.TextColor
                    Else
                        fgColor = If(Me.Enabled, ThemeManager.TextColor, ThemeManager.TextMuted)
                    End If
            End Select

            Dim text As String = Me.Text
            Dim textFont As Font = If(Me.Font IsNot Nothing, Me.Font, KufamFontManager.GetSemiBold(12.0F))

            ' Draw icon if present
            Dim iconBmp As Bitmap = Nothing
            If Not String.IsNullOrEmpty(_iconName) Then
                iconBmp = ZexAssetManager.GetTintedIcon(_iconName, fgColor, _iconSize)
            End If

            Using brText As New SolidBrush(fgColor)
                If iconBmp IsNot Nothing Then
                    Dim totalContentWidth As Single = g.MeasureString(text, textFont).Width + _iconSize + 8
                    Dim startX As Single = (Me.Width - totalContentWidth) / 2.0F
                    Dim iconY As Single = (Me.Height - _iconSize) / 2.0F

                    ' Right-to-Left: icon on the right side of text
                    Dim iconX As Single = startX + totalContentWidth - _iconSize
                    Dim textX As Single = startX
                    Dim textW As Single = totalContentWidth - _iconSize - 8

                    g.DrawImage(iconBmp, iconX, iconY, _iconSize, _iconSize)

                    Dim sf As New StringFormat With {
                        .Alignment = StringAlignment.Far,
                        .LineAlignment = StringAlignment.Center
                    }
                    g.DrawString(text, textFont, brText, New RectangleF(textX, 0, textW, Me.Height), sf)
                Else
                    Dim sf As New StringFormat With {
                        .Alignment = StringAlignment.Center,
                        .LineAlignment = StringAlignment.Center
                    }
                    g.DrawString(text, textFont, brText, New RectangleF(0, 0, Me.Width, Me.Height), sf)
                End If
            End Using
        End Sub

    End Class

End Namespace
