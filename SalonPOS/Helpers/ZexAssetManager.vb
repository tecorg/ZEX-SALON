Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Windows.Forms

Namespace SalonPOS.Helpers

    ''' <summary>
    ''' High-performance GDI+ Asset and 9-Slice Rendering Engine for ZEX SALON Luxury UI.
    ''' Loads neutral PNG surfaces, applies runtime RGB color tinting to alpha masks,
    ''' renders 9-slice non-distorting panels/buttons, and maintains an in-memory bitmap cache.
    ''' </summary>
    Public NotInheritable Class ZexAssetManager

        Private Shared ReadOnly _baseAssetPath As String
        Private Shared ReadOnly _surfaceCache As New Dictionary(Of String, Bitmap)(StringComparer.OrdinalIgnoreCase)
        Private Shared ReadOnly _maskCache As New Dictionary(Of String, Bitmap)(StringComparer.OrdinalIgnoreCase)
        Private Shared ReadOnly _tintedBitmapCache As New Dictionary(Of String, Bitmap)(StringComparer.OrdinalIgnoreCase)
        Private Shared ReadOnly _compositeBgCache As New Dictionary(Of String, Bitmap)(StringComparer.OrdinalIgnoreCase)
        Private Shared ReadOnly _syncLock As New Object()

        ' 9-Slice insets as defined in manifest.json
        Public Shared ReadOnly InsetServiceCard As Integer = 28
        Public Shared ReadOnly InsetButton As Integer = 20
        Public Shared ReadOnly InsetPanel As Integer = 26
        Public Shared ReadOnly InsetInput As Integer = 16
        Public Shared ReadOnly InsetTableHeader As Integer = 14
        Public Shared ReadOnly InsetTableRow As Integer = 12
        Public Shared ReadOnly InsetChair As Integer = 18
        Public Shared ReadOnly InsetSummaryCard As Integer = 24
        Public Shared ReadOnly InsetDialog As Integer = 26

        Shared Sub New()
            _baseAssetPath = ResolveAssetRoot()
        End Sub

        Private Shared Function ResolveAssetRoot() As String
            Dim candidates As String() = {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Assets", "ZEX"),
                Path.Combine(Application.StartupPath, "Resources", "Assets", "ZEX"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "Resources", "Assets", "ZEX"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "SalonPOS", "Resources", "Assets", "ZEX"),
                "D:\DEVELOPER\VPNET\SALON\SalonPOS\Resources\Assets\ZEX",
                "D:\DEVELOPER\VPNET\SALON\ZEX-SALON-UI-Kit\ZEX-SALON-UI-Kit"
            }

            For Each c In candidates
                If Directory.Exists(c) Then
                    Return Path.GetFullPath(c)
                End If
            Next
            Return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Assets", "ZEX")
        End Function

        Public Shared ReadOnly Property AssetBasePath As String
            Get
                Return _baseAssetPath
            End Get
        End Property

        ''' <summary>
        ''' Clears and safely disposes all tinted/scaled bitmap caches.
        ''' </summary>
        Public Shared Sub ClearCache()
            SyncLock _syncLock
                For Each kvp In _tintedBitmapCache
                    If kvp.Value IsNot Nothing Then
                        kvp.Value.Dispose()
                    End If
                Next
                _tintedBitmapCache.Clear()

                For Each kvp In _compositeBgCache
                    If kvp.Value IsNot Nothing Then
                        kvp.Value.Dispose()
                    End If
                Next
                _compositeBgCache.Clear()
            End SyncLock
        End Sub

        ''' <summary>
        ''' Loads or retrieves a raw surface image (neutral PNG).
        ''' </summary>
        Public Shared Function GetSurface(surfaceName As String) As Bitmap
            Dim key As String = surfaceName.ToLowerInvariant()
            If Not key.EndsWith(".png") Then key &= ".png"

            SyncLock _syncLock
                If _surfaceCache.ContainsKey(key) Then
                    Return _surfaceCache(key)
                End If

                Dim filePath As String = Path.Combine(_baseAssetPath, "surfaces", key)
                If File.Exists(filePath) Then
                    Using rawImg As Image = Image.FromFile(filePath)
                        Dim bmp As New Bitmap(rawImg)
                        _surfaceCache(key) = bmp
                        Return bmp
                    End Using
                End If
            End SyncLock
            Return Nothing
        End Function

        ''' <summary>
        ''' Loads or retrieves an effect mask image (effects/*.png).
        ''' </summary>
        Public Shared Function GetEffectMask(maskName As String) As Bitmap
            Dim key As String = maskName.ToLowerInvariant()
            If Not key.EndsWith(".png") Then key &= ".png"

            SyncLock _syncLock
                If _maskCache.ContainsKey(key) Then
                    Return _maskCache(key)
                End If

                Dim filePath As String = Path.Combine(_baseAssetPath, "effects", key)
                If File.Exists(filePath) Then
                    Using rawImg As Image = Image.FromFile(filePath)
                        Dim bmp As New Bitmap(rawImg)
                        _maskCache(key) = bmp
                        Return bmp
                    End Using
                End If
            End SyncLock
            Return Nothing
        End Function

        ''' <summary>
        ''' Loads or retrieves an icon mask image (icons/*_mask.png).
        ''' </summary>
        Public Shared Function GetIconMask(iconName As String) As Bitmap
            Dim key As String = iconName.ToLowerInvariant()
            If Not key.EndsWith(".png") Then
                If Not key.EndsWith("_mask") Then key &= "_mask"
                key &= ".png"
            End If

            SyncLock _syncLock
                If _maskCache.ContainsKey(key) Then
                    Return _maskCache(key)
                End If

                Dim filePath As String = Path.Combine(_baseAssetPath, "icons", key)
                If File.Exists(filePath) Then
                    Using rawImg As Image = Image.FromFile(filePath)
                        Dim bmp As New Bitmap(rawImg)
                        _maskCache(key) = bmp
                        Return bmp
                    End Using
                End If
            End SyncLock
            Return Nothing
        End Function

        ''' <summary>
        ''' Loads brand assets (zex_logo.png or zex_salon_icon.png).
        ''' </summary>
        Public Shared Function GetBrandAsset(brandName As String) As Bitmap
            Dim key As String = "brand_" & brandName.ToLowerInvariant()
            If Not key.EndsWith(".png") Then key &= ".png"

            SyncLock _syncLock
                If _surfaceCache.ContainsKey(key) Then
                    Return _surfaceCache(key)
                End If

                Dim filePath As String = Path.Combine(_baseAssetPath, "brand", brandName)
                If Not filePath.EndsWith(".png") Then filePath &= ".png"
                If File.Exists(filePath) Then
                    Using rawImg As Image = Image.FromFile(filePath)
                        Dim bmp As New Bitmap(rawImg)
                        _surfaceCache(key) = bmp
                        Return bmp
                    End Using
                End If
            End SyncLock
            Return Nothing
        End Function

        ''' <summary>
        ''' Retrieves the official application icon from brand/zex_salon.ico or LOGOSALON.png.
        ''' </summary>
        Public Shared Function GetAppIcon() As Icon
            Try
                Dim icoPath As String = Path.Combine(_baseAssetPath, "brand", "zex_salon.ico")
                If File.Exists(icoPath) Then
                    Return New Icon(icoPath)
                End If

                Dim logoBmp As Bitmap = GetBrandAsset("zex_logo")
                If logoBmp IsNot Nothing Then
                    Return Icon.FromHandle(logoBmp.GetHicon())
                End If
            Catch
            End Try
            Return Nothing
        End Function

        ''' <summary>
        ''' Loads the general app background (backgrounds/app_base.png).
        ''' </summary>
        Public Shared Function GetAppBaseBackground() As Bitmap
            Dim key As String = "background_app_base"
            SyncLock _syncLock
                If _surfaceCache.ContainsKey(key) Then
                    Return _surfaceCache(key)
                End If

                Dim filePath As String = Path.Combine(_baseAssetPath, "backgrounds", "app_base.png")
                If File.Exists(filePath) Then
                    Using rawImg As Image = Image.FromFile(filePath)
                        Dim bmp As New Bitmap(rawImg)
                        _surfaceCache(key) = bmp
                        Return bmp
                    End Using
                End If
            End SyncLock
            Return Nothing
        End Function

        ''' <summary>
        ''' Generates and caches the high-resolution composite dark luxury background:
        ''' backgrounds/app_base.png + ambient_orbits_mask.png (18%) + planet_horizon_mask.png (22%) + light_streak_mask.png (14%).
        ''' Strictly adheres to luxury identity: #0B0B0B background with subtle amber/accent cosmic radiance in empty spaces.
        ''' </summary>
        Public Shared Function GetCompositeAppBackground() As Bitmap
            Dim cacheKey As String = $"composite_bg_{ThemeManager.Accent.ToArgb()}_{ThemeManager.AmberGlow.ToArgb()}"
            SyncLock _syncLock
                If _compositeBgCache.ContainsKey(cacheKey) Then
                    Return _compositeBgCache(cacheKey)
                End If
            End SyncLock

            Dim baseImg As Bitmap = GetAppBaseBackground()
            If baseImg Is Nothing Then Return Nothing

            Dim compBmp As New Bitmap(1920, 1080, PixelFormat.Format32bppPArgb)
            Using g As Graphics = Graphics.FromImage(compBmp)
                g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
                g.DrawImage(baseImg, 0, 0, 1920, 1080)

                ' 1. Ambient celestial orbits at 18% opacity
                Dim orbitsMask As Bitmap = GetEffectMask("ambient_orbits_mask")
                If orbitsMask IsNot Nothing Then
                    Dim tintedOrbits As Bitmap = CreateTintedMask(orbitsMask, ThemeManager.AmberGlow, 0.18F)
                    If tintedOrbits IsNot Nothing Then
                        g.DrawImage(tintedOrbits, 0, 0, 1920, 1080)
                    End If
                End If

                ' 2. Planet horizon glow along bottom edge at 22% opacity
                Dim horizonMask As Bitmap = GetEffectMask("planet_horizon_mask")
                If horizonMask IsNot Nothing Then
                    Dim tintedHorizon As Bitmap = CreateTintedMask(horizonMask, ThemeManager.Accent, 0.22F)
                    If tintedHorizon IsNot Nothing Then
                        g.DrawImage(tintedHorizon, 0, 1080 - 260, 540, 260)
                    End If
                End If

                ' 3. Light streak mask across top right at 14% opacity
                Dim streakMask As Bitmap = GetEffectMask("light_streak_mask")
                If streakMask IsNot Nothing Then
                    Dim tintedStreak As Bitmap = CreateTintedMask(streakMask, ThemeManager.AmberGlow, 0.14F)
                    If tintedStreak IsNot Nothing Then
                        g.DrawImage(tintedStreak, 1920 - 640, 0, 640, 96)
                    End If
                End If
            End Using

            SyncLock _syncLock
                _compositeBgCache(cacheKey) = compBmp
            End SyncLock

            Return compBmp
        End Function

        ''' <summary>
        ''' Converts a white RGB transparent alpha mask into a runtime colored bitmap:
        ''' RGB = targetColor.RGB, Alpha = maskAlpha * opacity.
        ''' </summary>
        Public Shared Function CreateTintedMask(maskBmp As Bitmap, tintColor As Color, Optional opacity As Single = 1.0F) As Bitmap
            If maskBmp Is Nothing Then Return Nothing

            Dim w As Integer = maskBmp.Width
            Dim h As Integer = maskBmp.Height
            Dim cacheKey As String = String.Format("mask_{0}_{1}_{2}x{3}_{4}", maskBmp.GetHashCode(), tintColor.ToArgb(), w, h, CInt(opacity * 100))

            SyncLock _syncLock
                If _tintedBitmapCache.ContainsKey(cacheKey) Then
                    Return _tintedBitmapCache(cacheKey)
                End If
            End SyncLock

            Dim result As New Bitmap(w, h, PixelFormat.Format32bppPArgb)
            Dim rect As New Rectangle(0, 0, w, h)

            Dim srcData As BitmapData = maskBmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb)
            Dim dstData As BitmapData = result.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb)

            Try
                Dim bytesCount As Integer = srcData.Stride * h
                Dim srcBytes(bytesCount - 1) As Byte
                Dim dstBytes(bytesCount - 1) As Byte

                System.Runtime.InteropServices.Marshal.Copy(srcData.Scan0, srcBytes, 0, bytesCount)

                Dim r As Byte = tintColor.R
                Dim g As Byte = tintColor.G
                Dim b As Byte = tintColor.B
                Dim factor As Single = Math.Max(0.0F, Math.Min(1.0F, opacity))

                ' Process pixel by pixel: BGRA format in 32bpp
                For i As Integer = 0 To bytesCount - 4 Step 4
                    Dim srcAlpha As Byte = srcBytes(i + 3)
                    If srcAlpha = 0 Then
                        dstBytes(i) = 0
                        dstBytes(i + 1) = 0
                        dstBytes(i + 2) = 0
                        dstBytes(i + 3) = 0
                    Else
                        Dim finalAlpha As Single = (srcAlpha / 255.0F) * factor
                        Dim aByte As Byte = CByte(finalAlpha * 255.0F)

                        ' Premultiplied alpha for Format32bppPArgb
                        dstBytes(i) = CByte((b / 255.0F) * finalAlpha * 255.0F)      ' Blue
                        dstBytes(i + 1) = CByte((g / 255.0F) * finalAlpha * 255.0F)  ' Green
                        dstBytes(i + 2) = CByte((r / 255.0F) * finalAlpha * 255.0F)  ' Red
                        dstBytes(i + 3) = aByte                                       ' Alpha
                    End If
                Next

                System.Runtime.InteropServices.Marshal.Copy(dstBytes, 0, dstData.Scan0, bytesCount)
            Finally
                maskBmp.UnlockBits(srcData)
                result.UnlockBits(dstData)
            End Try

            SyncLock _syncLock
                _tintedBitmapCache(cacheKey) = result
            End SyncLock

            Return result
        End Function

        ''' <summary>
        ''' Retrieves a tinted icon bitmap at requested target square dimensions.
        ''' </summary>
        Public Shared Function GetTintedIcon(iconName As String, tintColor As Color, Optional targetSize As Integer = 24) As Bitmap
            Dim mask As Bitmap = GetIconMask(iconName)
            If mask Is Nothing Then Return Nothing

            Dim cacheKey As String = String.Format("icon_{0}_{1}_{2}", iconName.ToLowerInvariant(), tintColor.ToArgb(), targetSize)

            SyncLock _syncLock
                If _tintedBitmapCache.ContainsKey(cacheKey) Then
                    Return _tintedBitmapCache(cacheKey)
                End If
            End SyncLock

            Dim tintedRaw As Bitmap = CreateTintedMask(mask, tintColor, 1.0F)
            If tintedRaw Is Nothing Then Return Nothing

            Dim scaled As New Bitmap(targetSize, targetSize, PixelFormat.Format32bppPArgb)
            Using g As Graphics = Graphics.FromImage(scaled)
                g.InterpolationMode = InterpolationMode.HighQualityBicubic
                g.SmoothingMode = SmoothingMode.AntiAlias
                g.PixelOffsetMode = PixelOffsetMode.HighQuality
                g.DrawImage(tintedRaw, New Rectangle(0, 0, targetSize, targetSize), New Rectangle(0, 0, tintedRaw.Width, tintedRaw.Height), GraphicsUnit.Pixel)
            End Using

            SyncLock _syncLock
                _tintedBitmapCache(cacheKey) = scaled
            End SyncLock

            Return scaled
        End Function

        ''' <summary>
        ''' Performs 9-Slice rendering onto destination Graphics context without corner distortion.
        ''' </summary>
        Public Shared Sub Draw9Slice(g As Graphics, surfaceImg As Image, destRect As Rectangle, inset As Integer)
            If g Is Nothing OrElse surfaceImg Is Nothing OrElse destRect.Width <= 0 OrElse destRect.Height <= 0 Then Return

            Dim sw As Integer = surfaceImg.Width
            Dim sh As Integer = surfaceImg.Height

            Dim l As Integer = Math.Min(inset, Math.Min(destRect.Width \ 2, sw \ 2))
            Dim r As Integer = l
            Dim t As Integer = Math.Min(inset, Math.Min(destRect.Height \ 2, sh \ 2))
            Dim b As Integer = t

            Dim dx As Integer = destRect.X
            Dim dy As Integer = destRect.Y
            Dim dw As Integer = destRect.Width
            Dim dh As Integer = destRect.Height

            ' 4 Corners (1:1 preservation)
            ' Top-Left
            g.DrawImage(surfaceImg, New Rectangle(dx, dy, l, t), New Rectangle(0, 0, l, t), GraphicsUnit.Pixel)
            ' Top-Right
            g.DrawImage(surfaceImg, New Rectangle(dx + dw - r, dy, r, t), New Rectangle(sw - r, 0, r, t), GraphicsUnit.Pixel)
            ' Bottom-Left
            g.DrawImage(surfaceImg, New Rectangle(dx, dy + dh - b, l, b), New Rectangle(0, sh - b, l, b), GraphicsUnit.Pixel)
            ' Bottom-Right
            g.DrawImage(surfaceImg, New Rectangle(dx + dw - r, dy + dh - b, r, b), New Rectangle(sw - r, sh - b, r, b), GraphicsUnit.Pixel)

            ' 4 Edges
            ' Top edge
            If dw > (l + r) Then
                g.DrawImage(surfaceImg, New Rectangle(dx + l, dy, dw - l - r, t), New Rectangle(l, 0, sw - l - r, t), GraphicsUnit.Pixel)
            End If
            ' Bottom edge
            If dw > (l + r) Then
                g.DrawImage(surfaceImg, New Rectangle(dx + l, dy + dh - b, dw - l - r, b), New Rectangle(l, sh - b, sw - l - r, b), GraphicsUnit.Pixel)
            End If
            ' Left edge
            If dh > (t + b) Then
                g.DrawImage(surfaceImg, New Rectangle(dx, dy + t, l, dh - t - b), New Rectangle(0, t, l, sh - t - b), GraphicsUnit.Pixel)
            End If
            ' Right edge
            If dh > (t + b) Then
                g.DrawImage(surfaceImg, New Rectangle(dx + dw - r, dy + t, r, dh - t - b), New Rectangle(sw - r, t, r, sh - t - b), GraphicsUnit.Pixel)
            End If

            ' Center fill
            If dw > (l + r) AndAlso dh > (t + b) Then
                g.DrawImage(surfaceImg, New Rectangle(dx + l, dy + t, dw - l - r, dh - t - b), New Rectangle(l, t, sw - l - r, sh - t - b), GraphicsUnit.Pixel)
            End If
        End Sub

        ''' <summary>
        ''' Renders an effect mask on top of a surface using 9-slice or scaled coverage.
        ''' </summary>
        Public Shared Sub DrawTintedEffect(g As Graphics, maskImg As Bitmap, destRect As Rectangle, tintColor As Color, opacity As Single, Optional inset As Integer = 0)
            If g Is Nothing OrElse maskImg Is Nothing OrElse destRect.Width <= 0 OrElse destRect.Height <= 0 Then Return

            Dim tinted As Bitmap = CreateTintedMask(maskImg, tintColor, opacity)
            If tinted Is Nothing Then Return

            If inset > 0 Then
                Draw9Slice(g, tinted, destRect, inset)
            Else
                g.DrawImage(tinted, destRect, New Rectangle(0, 0, tinted.Width, tinted.Height), GraphicsUnit.Pixel)
            End If
        End Sub

    End Class

End Namespace
