Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Runtime.InteropServices
Imports System.Windows.Forms
Imports SalonPOS.Helpers

Namespace SalonPOS.Controls

    ''' <summary>
    ''' Luxury Pill-Shaped / Rounded Input Box for ZEX SALON.
    ''' Features: Visible contrast background, crisp rounded borders,
    ''' blurred neon orange glow on mouse hover and active focus,
    ''' native Windows RTL CueBanner (placeholder), and strict Arabic Right-To-Left text alignment.
    ''' </summary>
    Public Class ZexInputBox
        Inherits UserControl

        Private WithEvents _innerBox As TextBox
        Private _isHovered As Boolean = False
        Private _isFocused As Boolean = False
        Private _cornerRadius As Integer = 10
        Private _placeholder As String = ""
        Private _glowColor As Color = Color.FromArgb(230, 81, 0)
        Private _amberColor As Color = Color.FromArgb(255, 184, 77)

        <DllImport("user32.dll", CharSet:=CharSet.Auto)>
        Private Shared Function SendMessage(hWnd As IntPtr, msg As Integer, wParam As Integer, <MarshalAs(UnmanagedType.LPWStr)> lParam As String) As Int32
        End Function
        Private Const ECM_FIRST As Integer = &H1500
        Private Const EM_SETCUEBANNER As Integer = ECM_FIRST + 1

        Public Event InputTextChanged As EventHandler
        Public Event InputKeyDown As KeyEventHandler

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.DoubleBuffered = True
            Me.Height = 40
            Me.Width = 200
            Me.BackColor = Color.Transparent
            Me.RightToLeft = RightToLeft.Yes
            Me.Padding = New Padding(12, 6, 12, 6)

            _innerBox = New TextBox With {
                .BorderStyle = BorderStyle.None,
                .BackColor = ThemeManager.Surface,
                .ForeColor = ThemeManager.TextColor,
                .Font = KufamFontManager.GetRegular(10.5F),
                .RightToLeft = RightToLeft.Yes,
                .TextAlign = HorizontalAlignment.Left,
                .Dock = DockStyle.Fill
            }

            AddHandler _innerBox.MouseEnter, AddressOf OnInnerMouseEnter
            AddHandler _innerBox.MouseLeave, AddressOf OnInnerMouseLeave
            AddHandler _innerBox.GotFocus, AddressOf OnInnerGotFocus
            AddHandler _innerBox.LostFocus, AddressOf OnInnerLostFocus
            AddHandler _innerBox.TextChanged, AddressOf OnInnerTextChanged
            AddHandler _innerBox.KeyDown, AddressOf OnInnerKeyDown
            AddHandler _innerBox.KeyPress, AddressOf OnInnerKeyPress
            AddHandler _innerBox.HandleCreated, AddressOf OnInnerHandleCreated

            Me.Controls.Add(_innerBox)
        End Sub

        Private Sub OnInnerHandleCreated(sender As Object, e As EventArgs)
            ApplyPlaceholder()
        End Sub

        Private Sub ApplyPlaceholder()
            If _innerBox.IsHandleCreated AndAlso Not String.IsNullOrEmpty(_placeholder) Then
                ' wParam = 1 means show cue even when focused if empty
                SendMessage(_innerBox.Handle, EM_SETCUEBANNER, 1, _placeholder)
            End If
        End Sub

        Public Property CornerRadius As Integer
            Get
                Return _cornerRadius
            End Get
            Set(value As Integer)
                _cornerRadius = Math.Max(4, value)
                Me.Invalidate()
            End Set
        End Property

        Public Overrides Property Text As String
            Get
                Return _innerBox.Text
            End Get
            Set(value As String)
                _innerBox.Text = ConvertToArabicIndicToWestern(value)
                Me.Invalidate()
            End Set
        End Property

        Public Property Placeholder As String
            Get
                Return _placeholder
            End Get
            Set(value As String)
                _placeholder = value
                ApplyPlaceholder()
                Me.Invalidate()
            End Set
        End Property

        Public Property ReadOnlyBox As Boolean
            Get
                Return _innerBox.ReadOnly
            End Get
            Set(value As Boolean)
                _innerBox.ReadOnly = value
            End Set
        End Property

        Public ReadOnly Property InnerTextBox As TextBox
            Get
                Return _innerBox
            End Get
        End Property

        Public Sub Clear()
            _innerBox.Clear()
        End Sub

        Public Shadows Sub Focus()
            _innerBox.Focus()
        End Sub

        Public Sub SelectAll()
            _innerBox.SelectAll()
        End Sub

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            MyBase.OnMouseEnter(e)
            _isHovered = True
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            MyBase.OnMouseLeave(e)
            If Not Me.ClientRectangle.Contains(Me.PointToClient(Cursor.Position)) Then
                _isHovered = False
                Me.Invalidate()
            End If
        End Sub

        Private Sub OnInnerMouseEnter(sender As Object, e As EventArgs)
            _isHovered = True
            Me.Invalidate()
        End Sub

        Private Sub OnInnerMouseLeave(sender As Object, e As EventArgs)
            If Not Me.ClientRectangle.Contains(Me.PointToClient(Cursor.Position)) Then
                _isHovered = False
                Me.Invalidate()
            End If
        End Sub

        Private Sub OnInnerGotFocus(sender As Object, e As EventArgs)
            _isFocused = True
            Me.Invalidate()
        End Sub

        Private Sub OnInnerLostFocus(sender As Object, e As EventArgs)
            _isFocused = False
            Me.Invalidate()
        End Sub

        Private _isNormalizing As Boolean = False
        Private Sub OnInnerTextChanged(sender As Object, e As EventArgs)
            If _isNormalizing Then Return
            Dim norm = ConvertToArabicIndicToWestern(_innerBox.Text)
            If norm <> _innerBox.Text Then
                _isNormalizing = True
                Dim sel = _innerBox.SelectionStart
                _innerBox.Text = norm
                _innerBox.SelectionStart = Math.Min(sel, _innerBox.Text.Length)
                _isNormalizing = False
            End If
            RaiseEvent InputTextChanged(Me, EventArgs.Empty)
            Me.Invalidate()
        End Sub

        Private Sub OnInnerKeyDown(sender As Object, e As KeyEventArgs)
            RaiseEvent InputKeyDown(Me, e)
        End Sub

        Protected Overrides Sub OnResize(e As EventArgs)
            MyBase.OnResize(e)
            If _innerBox Is Nothing Then Return
            ' Maintain balanced horizontal & vertical inner padding so Arabic text is centered and never clipped
            Dim hPad = Math.Min(14, Math.Max(10, Me.Height \ 3))
            Dim vPad = Math.Max(4, (Me.Height - _innerBox.PreferredHeight) \ 2)
            Me.Padding = New Padding(hPad, vPad, hPad, Math.Max(3, vPad - 1))
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Dim g = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.PixelOffsetMode = PixelOffsetMode.HighQuality

            Dim glowMargin = 2
            Dim drawRect = New Rectangle(glowMargin, glowMargin, Me.Width - (glowMargin * 2) - 1, Me.Height - (glowMargin * 2) - 1)
            Dim rad = Math.Min(_cornerRadius, drawRect.Height \ 2)

            Using path = GetRoundedPath(drawRect, rad)
                ' 1. Clear visible surface background (so box stands out clearly against dark form)
                Using brFill As New SolidBrush(ThemeManager.Surface)
                    g.FillPath(brFill, path)
                End Using

                ' 2. Border & Neon Illumination
                If _isFocused Then
                    ' حالة التثبيت: تثبيت النيون البرتقالي عالي السطوع
                    Using pBlur As New Pen(Color.FromArgb(80, _glowColor), 3.0F)
                        g.DrawPath(pBlur, path)
                    End Using
                    Using pSharp As New Pen(_glowColor, 1.6F)
                        g.DrawPath(pSharp, path)
                    End Using

                ElseIf _isHovered Then
                    ' مرور الماوس: إضاءة برتقالية ناعمة بتمويه (Blur Glow)
                    Using pBlur As New Pen(Color.FromArgb(50, _amberColor), 2.5F)
                        g.DrawPath(pBlur, path)
                    End Using
                    Using pEdge As New Pen(_amberColor, 1.2F)
                        g.DrawPath(pEdge, path)
                    End Using

                Else
                    ' الوضع الطبيعي: ستروك مرئي وواضح
                    Using pNormal As New Pen(ThemeManager.BorderColor, 1.0F)
                        g.DrawPath(pNormal, path)
                    End Using
                End If
            End Using
        End Sub

        Private Function GetRoundedPath(rect As Rectangle, radius As Integer) As GraphicsPath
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

    
        Public Shared Function ConvertToArabicIndicToWestern(input As String) As String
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


        Private Sub OnInnerKeyPress(sender As Object, e As KeyPressEventArgs)
            Dim ch = e.KeyChar
            If ch >= ChrW(&H0660) AndAlso ch <= ChrW(&H0669) Then
                e.KeyChar = ChrW(AscW("0"c) + (AscW(ch) - &H0660))
            ElseIf ch >= ChrW(&H06F0) AndAlso ch <= ChrW(&H06F9) Then
                e.KeyChar = ChrW(AscW("0"c) + (AscW(ch) - &H06F0))
            End If
        End Sub

End Class

End Namespace
