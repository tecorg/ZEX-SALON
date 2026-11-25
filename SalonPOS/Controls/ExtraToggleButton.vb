Imports System
Imports System.Drawing
Imports System.Windows.Forms
Imports SalonPOS.Helpers
Imports SalonPOS.Models

Namespace SalonPOS.Controls

    ''' <summary>
    ''' Luxury Toggle Button for Service Extras in POS.
    ''' Adheres to ZEX SALON dark palette (#1A1A1D surface, #E65100 selected accent with dark contrast text).
    ''' </summary>
    Public Class ExtraToggleButton
        Inherits Button

        Private _extra As ServiceExtra
        Private _isSelected As Boolean = False

        Public Event ToggleChanged(sender As Object, extra As ServiceExtra, isSelected As Boolean)

        Public Sub New()
            Me.FlatStyle = FlatStyle.Flat
            Me.FlatAppearance.BorderSize = 1
            Me.Height = 42
            Me.Margin = New Padding(4)
            Me.Font = KufamFontManager.GetSemiBold(11.0F)
            Me.Cursor = Cursors.Hand
            UpdateToggleStyle()
        End Sub

        Public Property ExtraData As ServiceExtra
            Get
                Return _extra
            End Get
            Set(value As ServiceExtra)
                _extra = value
                If _extra IsNot Nothing Then
                    Me.Text = String.Format("+ {0} ({1:N0} ج.م)", _extra.Name, _extra.Price)
                End If
            End Set
        End Property

        Public Property IsSelected As Boolean
            Get
                Return _isSelected
            End Get
            Set(value As Boolean)
                _isSelected = value
                UpdateToggleStyle()
            End Set
        End Property

        Protected Overrides Sub OnClick(e As EventArgs)
            MyBase.OnClick(e)
            _isSelected = Not _isSelected
            UpdateToggleStyle()
            If _extra IsNot Nothing Then
                RaiseEvent ToggleChanged(Me, _extra, _isSelected)
            End If
        End Sub

        Private Sub UpdateToggleStyle()
            If _isSelected Then
                Me.BackColor = ThemeManager.Accent
                Me.ForeColor = ThemeManager.TextDarkOnAccent ' High contrast on orange
                Me.FlatAppearance.BorderColor = ThemeManager.AmberGlow
            Else
                Me.BackColor = ThemeManager.Surface
                Me.ForeColor = ThemeManager.TextColor
                Me.FlatAppearance.BorderColor = ThemeManager.BorderColor
            End If
        End Sub
    End Class

End Namespace
