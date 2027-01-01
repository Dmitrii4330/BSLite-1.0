Imports System.CodeDom.Compiler
Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Text.RegularExpressions

Public Class Form1

    <DllImport("user32.dll")>
    Private Shared Function ReleaseCapture() As Boolean
    End Function

    <DllImport("user32.dll")>
    Private Shared Function SendMessage(hWnd As IntPtr, Msg As Integer, wParam As Integer, lParam As Integer) As Integer
    End Function

    Private Const WM_NCLBUTTONDOWN As Integer = &HA1
    Private Const HTCAPTION As Integer = 2
    Private Const WM_SETREDRAW As Integer = &HB

    ' Константы для изменения размера окна за края и углы (WM_NCHITTEST)
    Private Const WM_NCHITTEST As Integer = &H84
    Private Const HTLEFT As Integer = 10
    Private Const HTRIGHT As Integer = 11
    Private Const HTTOP As Integer = 12
    Private Const HTTOPLEFT As Integer = 13
    Private Const HTTOPRIGHT As Integer = 14
    Private Const HTBOTTOM As Integer = 15
    Private Const HTBOTTOMLEFT As Integer = 16
    Private Const HTBOTTOMRIGHT As Integer = 17
    Private Const RESIZE_BORDER As Integer = 6

    Private isMenuExpanded As Boolean = False
    Private Const MENU_MAX_WIDTH As Integer = 200
    Private tabCounter As Integer = 0
    Private activeTab As Panel = Nothing

    Private tabsStripContainer As Panel
    Private tabScrollbar As ThinTabScrollbar

    ' Глобальные настройки редактора
    Private currentFontFamily As String = "Consolas"
    Private currentFontSize As Single = 11.5F
    Private currentWordWrap As Boolean = False
    Private isDarkTheme As Boolean = True

    ' Встроенные панели Поиска/Замены, Настроек, Quick Info, Обозревателя и IntelliSense
    Private panelFindReplace As Panel
    Private txtFind As TextBox
    Private txtReplace As TextBox
    Private panelSettings As Panel
    Private intelliPopup As IntelliSensePopup
    Private solutionExplorer As SolutionExplorerPanel
    Private btnExplorer As Button

    ' Всплывающая подсказка Quick Info при наведении мыши
    Private panelQuickInfo As Panel
    Private lblQuickSig As Label
    Private lblQuickDesc As Label
    Private hoverTimer As Timer
    Private lastHoverCharIndex As Integer = -1
    Private hoverEditor As RichTextBox = Nothing

    ' Кнопки сборки в шапке и нижняя панель (Список ошибок + Вывод + Отладка Win32/CLR)
    Private btnBuild As Button
    Private btnRun As Button
    Private btnDebugRun As Button
    Private panelBottomDock As Panel
    Private btnTabErrors As Button
    Private btnTabOutput As Button
    Private btnTabDebug As Button
    Private dgvErrors As DataGridView
    Private txtOutputLog As RichTextBox
    Private dgvDebugEvents As DataGridView
    Private hybridDebugger As HybridDebugger

    ' Базовый словарь ключевых слов (подсвечиваются синим)
    Private Shared ReadOnly BaseVocabulary As String() = {
        "Public", "Private", "Protected", "Friend", "Shared", "Overrides", "Overloads",
        "Sub", "Function", "End", "Class", "Module", "Structure", "Interface", "Enum", "Delegate",
        "Property", "Get", "Set", "Dim", "As", "New", "If", "Then", "Else", "ElseIf",
        "Select", "Case", "For", "Each", "In", "To", "Step", "Next", "While", "Do",
        "Loop", "Until", "Return", "Exit", "Try", "Catch", "Finally", "Throw", "Imports",
        "Inherits", "Implements", "With", "Using", "ByVal", "ByRef", "Optional", "Const",
        "ReadOnly", "WriteOnly", "Not", "And", "Or", "AndAlso", "OrElse", "Xor", "Is",
        "IsNot", "Nothing", "True", "False", "Me", "MyBase", "String", "Integer", "Long",
        "Double", "Single", "Decimal", "Boolean", "Byte", "Object", "Void", "Handles", "AddHandler",
        "Main", "Console", "WriteLine", "ReadLine", "MessageBox", "Show"
    }

    Private Shared ReadOnly RxKeywords As New Regex("\b(" & String.Join("|", BaseVocabulary) & ")\b", RegexOptions.IgnoreCase Or RegexOptions.Compiled)
    Private Shared ReadOnly RxNumbers As New Regex("\b\d+(\.\d+)?[FSDL]?\b", RegexOptions.IgnoreCase Or RegexOptions.Compiled)
    Private Shared ReadOnly RxStrings As New Regex("""[^""]*""", RegexOptions.Compiled)
    Private Shared ReadOnly RxComments As New Regex("('|//).*$", RegexOptions.Multiline Or RegexOptions.Compiled)
    Private Shared ReadOnly RxIdentifiers As New Regex("\b[A-Za-z_][A-Za-z0-9_]{2,}\b", RegexOptions.Compiled)

    ' Регулярные выражения для поиска объявлений семантических имён
    Private Shared ReadOnly RxDeclTealTypes As New Regex("\b(?:Class|Module|Delegate(?:\s+(?:Sub|Function))?)\s+(?<Name>[A-Za-z_][A-Za-z0-9_]*)", RegexOptions.IgnoreCase Or RegexOptions.Compiled)
    Private Shared ReadOnly RxDeclDarkGreenStructs As New Regex("\bStructure\s+(?<Name>[A-Za-z_][A-Za-z0-9_]*)", RegexOptions.IgnoreCase Or RegexOptions.Compiled)
    Private Shared ReadOnly RxDeclMethods As New Regex("\b(?:Sub|Function)\s+(?<Name>[A-Za-z_][A-Za-z0-9_]*)", RegexOptions.IgnoreCase Or RegexOptions.Compiled)
    Private Shared ReadOnly RxCallMethods As New Regex("\b(?<Name>[A-Za-z_][A-Za-z0-9_]*)(?=\s*\()", RegexOptions.IgnoreCase Or RegexOptions.Compiled)
    Private Shared ReadOnly RxDeclFields As New Regex("\b(?:Dim|Private|Public|Friend|Protected|Const|ReadOnly)\s+(?:Shared\s+|ReadOnly\s+|WithEvents\s+)*(?<Name>[A-Za-z_][A-Za-z0-9_]*)\b(?!\s*\()", RegexOptions.IgnoreCase Or RegexOptions.Compiled)

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.AllowDrop = True
        PanelContent.AllowDrop = True
        AddHandler Me.DragEnter, AddressOf OnFileDragEnter
        AddHandler Me.DragDrop, AddressOf OnFileDragDrop
        AddHandler PanelContent.DragEnter, AddressOf OnFileDragEnter
        AddHandler PanelContent.DragDrop, AddressOf OnFileDragDrop

        ' 1. Иконка и фирменное 3D-лого 256x256
        SetupTitleBarIcon()
        SetupMenuBottomLogo()
        AddHandler PanelMenu.Resize, AddressOf AlignMenuBottomLogo

        ' 2. Кнопка Обозревателя решений (X = 82) и сдвиг ленты вкладок
        btnExplorer = New Button() With {
            .Text = "🗂",
            .Location = New Point(82, 0),
            .Size = New Size(36, 35),
            .FlatStyle = FlatStyle.Flat,
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI Symbol", 11.0F),
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnExplorer.FlatAppearance.BorderSize = 0
        btnExplorer.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 60, 65)
        AddHandler btnExplorer.Click, Sub()
                                          If solutionExplorer IsNot Nothing Then
                                              solutionExplorer.Visible = Not solutionExplorer.Visible
                                              If solutionExplorer.Visible Then solutionExplorer.BringToFront()
                                          End If
                                      End Sub
        PanelTitleBar.Controls.Add(btnExplorer)
        PanelTabs.Left += 36
        PanelTabs.Width -= 36

        ' 3. Кнопки "Скомпилировать" и "Запустить" в TitleBar
        InitBuildRunToolbar()

        ' 4. Тонкие разделители 1 px в стиле VS Code
        AddHandler PanelTitleBar.Paint, Sub(s, pe)
                                            Dim lineColor = If(isDarkTheme, Color.FromArgb(45, 45, 48), Color.FromArgb(215, 215, 220))
                                            Using pen As New Pen(lineColor, 1)
                                                pe.Graphics.DrawLine(pen, 0, PanelTitleBar.Height - 1, PanelTitleBar.Width, PanelTitleBar.Height - 1)
                                            End Using
                                        End Sub

        AddHandler PanelMenu.Paint, Sub(s, pe)
                                        Dim lineColor = If(isDarkTheme, Color.FromArgb(45, 45, 48), Color.FromArgb(215, 215, 220))
                                        Using pen As New Pen(lineColor, 1)
                                            pe.Graphics.DrawLine(pen, PanelMenu.Width - 1, 0, PanelMenu.Width - 1, PanelMenu.Height)
                                        End Using
                                    End Sub

        ' 5. Внутренняя лента вкладок
        tabsStripContainer = New Panel() With {
            .Location = New Point(0, 0),
            .Height = PanelTabs.Height,
            .Width = 0,
            .BackColor = Color.Transparent
        }
        AddHandler tabsStripContainer.MouseDown, AddressOf PanelTitleBar_MouseDown
        AddHandler tabsStripContainer.MouseDoubleClick, Sub() btnMaximize.PerformClick()
        AddHandler tabsStripContainer.MouseWheel, AddressOf OnPanelTabsMouseWheel
        PanelTabs.Controls.Add(tabsStripContainer)

        ' 6. Тонкий горизонтальный скроллбар вкладок
        tabScrollbar = New ThinTabScrollbar() With {
            .Location = New Point(PanelTabs.Left, PanelTitleBar.Height - 4),
            .Width = PanelTabs.Width,
            .Height = 3,
            .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
            .Visible = False
        }
        PanelTitleBar.Controls.Add(tabScrollbar)
        tabScrollbar.BringToFront()

        AddHandler tabScrollbar.ScrollChanged, AddressOf OnTabScrollChanged
        AddHandler PanelTabs.SizeChanged, Sub() UpdateTabScrollbar()
        AddHandler PanelTabs.MouseWheel, AddressOf OnPanelTabsMouseWheel
        AddHandler PanelTitleBar.MouseDoubleClick, Sub() btnMaximize.PerformClick()

        ' 7. Оформляем кнопки бокового меню
        For Each btn As Button In PanelMenu.Controls.OfType(Of Button)()
            btn.Width = MENU_MAX_WIDTH - 1
            btn.Height = 42
            btn.Margin = New Padding(0)
            btn.Padding = New Padding(16, 0, 0, 0)
            btn.FlatStyle = FlatStyle.Flat
            btn.FlatAppearance.BorderSize = 0
            btn.ForeColor = Color.White
            btn.Font = New Font("Segoe UI", 10.0F, FontStyle.Regular)
            btn.TextAlign = ContentAlignment.MiddleLeft
            btn.Cursor = Cursors.Hand

            If btn IsNot btnMenuExit Then
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 60, 65)
            End If

            AddHandler btn.Click, AddressOf CloseMenuOnItemClick
        Next

        AlignMenuBottomLogo()
        PanelMenu.Width = 0
        PanelMenu.Visible = False

        ' 8. Инициализируем Обозреватель решений, нижнюю панель, Поиск, Настройки, Quick Info и IntelliSense
        solutionExplorer = New SolutionExplorerPanel()
        AddHandler solutionExplorer.FileOpenRequested, Sub(pathStr)
                                                           Dim txt = File.ReadAllText(pathStr, Encoding.UTF8)
                                                           CreateNewTab(Path.GetFileName(pathStr), pathStr, txt)
                                                       End Sub
        PanelContent.Controls.Add(solutionExplorer)

        InitBottomErrorsAndOutputPanel()
        InitFindReplaceWidget()
        InitSettingsWidget()
        InitQuickInfoWidget()
        intelliPopup = New IntelliSensePopup()
        PanelContent.Controls.Add(intelliPopup)

        ' 9. Открываем файлы из командной строки или восстанавливаем сохранённую сессию
        Dim cmdArgs As String() = Environment.GetCommandLineArgs().Skip(1).ToArray()
        Dim openedAnyFile As Boolean = False

        For Each argPath As String In cmdArgs
            If File.Exists(argPath) Then
                Try
                    Dim fileText As String = File.ReadAllText(argPath, Encoding.UTF8)
                    CreateNewTab(Path.GetFileName(argPath), argPath, fileText)
                    openedAnyFile = True
                Catch
                End Try
            End If
        Next

        If Not openedAnyFile Then
            Dim savedTabs = SessionManager.LoadSession()
            If savedTabs.Count > 0 Then
                For Each st In savedTabs
                    CreateNewTab(st.Title, st.FilePath, st.Content)
                    Dim data = GetActiveTabData()
                    If data IsNot Nothing AndAlso st.IsModified Then
                        data.IsModified = True
                        UpdateTabTitleVisual(activeTab)
                    End If
                Next
                openedAnyFile = True
            End If
        End If

        If Not openedAnyFile Then
            Dim starterCode As String =
                "Imports System" & vbCrLf &
                "Imports System.Windows.Forms" & vbCrLf & vbCrLf &
                "Module Program" & vbCrLf &
                "    Sub Main()" & vbCrLf &
                "        MessageBox.Show(""Привет из BSLite 2027!"", ""BSLite Build"")" & vbCrLf &
                "    End Sub" & vbCrLf &
                "End Module"
            CreateNewTab("Program.vb", "", starterCode)
        End If
    End Sub

    ' === КНОПКИ СБОРКИ И ЗАПУСКА В ЗАГОЛОВКЕ ===

    Private Sub InitBuildRunToolbar()
        ' Вычисляем позиции строго от левого края кнопки "Свернуть" (btnMinimize)
        Dim rightEdge As Integer = btnMinimize.Left - 8

        btnRun = New Button() With {
            .Text = "▶ Запустить",
            .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
            .Size = New Size(96, 28),
            .Location = New Point(rightEdge - 96, 4),
            .FlatStyle = FlatStyle.Flat,
            .BackColor = Color.FromArgb(22, 130, 93),
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnRun.FlatAppearance.BorderSize = 0
        btnRun.FlatAppearance.MouseOverBackColor = Color.FromArgb(28, 155, 112)

        btnBuild = New Button() With {
            .Text = "🔨 Скомпилировать",
            .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
            .Size = New Size(126, 28),
            .Location = New Point(btnRun.Left - 126 - 4, 4),
            .FlatStyle = FlatStyle.Flat,
            .BackColor = Color.FromArgb(45, 45, 48),
            .ForeColor = Color.FromArgb(220, 220, 220),
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Regular),
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnBuild.FlatAppearance.BorderSize = 0
        btnBuild.FlatAppearance.MouseOverBackColor = Color.FromArgb(62, 62, 66)

        btnDebugRun = New Button() With {
            .Text = "🐞 Отладка",
            .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
            .Size = New Size(92, 28),
            .Location = New Point(btnBuild.Left - 92 - 4, 4),
            .FlatStyle = FlatStyle.Flat,
            .BackColor = Color.FromArgb(180, 90, 20),
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnDebugRun.FlatAppearance.BorderSize = 0
        btnDebugRun.FlatAppearance.MouseOverBackColor = Color.FromArgb(205, 105, 28)

        ' Сдвигаем "+" и подгоняем ширину области вкладок, чтобы ни одна кнопка не перекрывалась
        btnNewTab.Location = New Point(btnDebugRun.Left - btnNewTab.Width - 6, 4)
        PanelTabs.Width = Math.Max(100, btnNewTab.Left - PanelTabs.Left - 4)
        If tabScrollbar IsNot Nothing Then
            tabScrollbar.Width = PanelTabs.Width
        End If

        AddHandler btnBuild.Click, Sub() CompileCurrentTab(False)
        AddHandler btnRun.Click, Sub() CompileCurrentTab(True)
        AddHandler btnDebugRun.Click, Sub() StartHybridDebugSession()

        PanelTitleBar.Controls.Add(btnDebugRun)
        PanelTitleBar.Controls.Add(btnBuild)
        PanelTitleBar.Controls.Add(btnRun)
        btnDebugRun.BringToFront()
        btnBuild.BringToFront()
        btnRun.BringToFront()
    End Sub


    Private Sub InitQuickInfoWidget()
        panelQuickInfo = New Panel() With {
            .Size = New Size(420, 74),
            .BackColor = Color.FromArgb(37, 37, 38),
            .Padding = New Padding(10, 8, 10, 8),
            .Visible = False
        }
        AddHandler panelQuickInfo.Paint, Sub(s, pe)
                                             Using pen As New Pen(Color.FromArgb(69, 69, 74), 1)
                                                 pe.Graphics.DrawRectangle(pen, 0, 0, panelQuickInfo.Width - 1, panelQuickInfo.Height - 1)
                                             End Using
                                             Using accentBrush As New SolidBrush(Color.FromArgb(0, 122, 204))
                                                 pe.Graphics.FillRectangle(accentBrush, 0, 0, 3, panelQuickInfo.Height)
                                             End Using
                                         End Sub

        lblQuickSig = New Label() With {
            .Location = New Point(10, 7),
            .Size = New Size(398, 22),
            .ForeColor = Color.FromArgb(78, 201, 176),
            .Font = New Font("Consolas", 9.0F, FontStyle.Bold),
            .AutoEllipsis = True
        }

        lblQuickDesc = New Label() With {
            .Location = New Point(10, 31),
            .Size = New Size(398, 36),
            .ForeColor = Color.FromArgb(204, 204, 204),
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Regular)
        }

        panelQuickInfo.Controls.Add(lblQuickSig)
        panelQuickInfo.Controls.Add(lblQuickDesc)
        PanelContent.Controls.Add(panelQuickInfo)

        hoverTimer = New Timer() With {.Interval = 420}
        AddHandler hoverTimer.Tick, AddressOf OnHoverTimerTick
    End Sub

    Private Sub OnHoverTimerTick(sender As Object, e As EventArgs)
        hoverTimer.Stop()
        If hoverEditor Is Nothing OrElse lastHoverCharIndex < 0 Then Exit Sub

        Dim info = RoslynEngine.GetHoverQuickInfo(hoverEditor.Text, lastHoverCharIndex)
        If info Is Nothing Then
            panelQuickInfo.Visible = False
            Exit Sub
        End If

        lblQuickSig.Text = info.Item1
        lblQuickDesc.Text = info.Item2

        ' Подбираем высоту карточки под длину описания
        Using g As Graphics = lblQuickDesc.CreateGraphics()
            Dim textSize = g.MeasureString(lblQuickDesc.Text, lblQuickDesc.Font, 396)
            lblQuickDesc.Height = Math.Max(22, CInt(Math.Ceiling(textSize.Height)) + 4)
        End Using
        panelQuickInfo.Height = lblQuickDesc.Bottom + 8

        Dim charPt As Point = hoverEditor.GetPositionFromCharIndex(lastHoverCharIndex)
        Dim screenPt As Point = hoverEditor.PointToScreen(New Point(charPt.X, charPt.Y + hoverEditor.Font.Height + 4))
        Dim contentPt As Point = PanelContent.PointToClient(screenPt)

        Dim bottomSpace As Integer = If(panelBottomDock IsNot Nothing AndAlso panelBottomDock.Visible, panelBottomDock.Height, 0)
        Dim maxX As Integer = Math.Max(4, PanelContent.Width - panelQuickInfo.Width - 80)
        Dim maxY As Integer = Math.Max(4, PanelContent.Height - bottomSpace - panelQuickInfo.Height - 4)

        panelQuickInfo.Location = New Point(Math.Max(4, Math.Min(maxX, contentPt.X)), Math.Max(4, Math.Min(maxY, contentPt.Y)))
        panelQuickInfo.Visible = True
        panelQuickInfo.BringToFront()
    End Sub

    ' === НИЖНЯЯ ПАНЕЛЬ: СПИСОК ОШИБОК И ВЫВОД В ОДНОЙ TABS ===

    Private Sub InitBottomErrorsAndOutputPanel()
        panelBottomDock = New Panel() With {
            .Dock = DockStyle.Bottom,
            .Height = 165,
            .BackColor = Color.FromArgb(30, 30, 30),
            .Visible = True
        }

        Dim bottomHeader As New Panel() With {
            .Dock = DockStyle.Top,
            .Height = 28,
            .BackColor = Color.FromArgb(37, 37, 38)
        }
        AddHandler bottomHeader.Paint, Sub(s, pe)
                                           Using pen As New Pen(Color.FromArgb(45, 45, 48), 1)
                                               pe.Graphics.DrawLine(pen, 0, 0, bottomHeader.Width, 0)
                                               pe.Graphics.DrawLine(pen, 0, bottomHeader.Height - 1, bottomHeader.Width, bottomHeader.Height - 1)
                                           End Using
                                       End Sub

        btnTabErrors = New Button() With {
            .Text = "Список ошибок (0)",
            .Location = New Point(8, 1),
            .Size = New Size(140, 26),
            .FlatStyle = FlatStyle.Flat,
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnTabErrors.FlatAppearance.BorderSize = 0
        AddHandler btnTabErrors.Click, Sub() SwitchBottomTab(0)

        btnTabOutput = New Button() With {
            .Text = "Вывод",
            .Location = New Point(152, 1),
            .Size = New Size(85, 26),
            .FlatStyle = FlatStyle.Flat,
            .ForeColor = Color.Silver,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Regular),
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnTabOutput.FlatAppearance.BorderSize = 0
        AddHandler btnTabOutput.Click, Sub() SwitchBottomTab(1)

        btnTabDebug = New Button() With {
            .Text = "Отладка (Win32 / CLR)",
            .Location = New Point(242, 1),
            .Size = New Size(155, 26),
            .FlatStyle = FlatStyle.Flat,
            .ForeColor = Color.Silver,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Regular),
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnTabDebug.FlatAppearance.BorderSize = 0
        AddHandler btnTabDebug.Click, Sub() SwitchBottomTab(2)

        Dim btnCloseBottom As New Button() With {
            .Text = "✕",
            .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
            .Location = New Point(bottomHeader.Width - 30, 1),
            .Size = New Size(26, 26),
            .FlatStyle = FlatStyle.Flat,
            .ForeColor = Color.Silver,
            .Font = New Font("Segoe UI", 8.5F),
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnCloseBottom.FlatAppearance.BorderSize = 0
        AddHandler btnCloseBottom.Click, Sub() panelBottomDock.Visible = False

        bottomHeader.Controls.AddRange({btnTabErrors, btnTabOutput, btnTabDebug, btnCloseBottom})

        ' 1. Таблица "Список ошибок"
        dgvErrors = New DataGridView() With {
            .Dock = DockStyle.Fill,
            .BackgroundColor = Color.FromArgb(30, 30, 30),
            .GridColor = Color.FromArgb(45, 45, 48),
            .BorderStyle = BorderStyle.None,
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .AllowUserToResizeRows = False,
            .ReadOnly = True,
            .RowHeadersVisible = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .MultiSelect = False,
            .EnableHeadersVisualStyles = False,
            .Font = New Font("Segoe UI", 8.5F),
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        }
        dgvErrors.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(37, 37, 38)
        dgvErrors.ColumnHeadersDefaultCellStyle.ForeColor = Color.Silver
        dgvErrors.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single
        dgvErrors.DefaultCellStyle.BackColor = Color.FromArgb(30, 30, 30)
        dgvErrors.DefaultCellStyle.ForeColor = Color.Gainsboro
        dgvErrors.DefaultCellStyle.SelectionBackColor = Color.FromArgb(4, 57, 94)
        dgvErrors.DefaultCellStyle.SelectionForeColor = Color.White

        dgvErrors.Columns.Add("ColCode", "Код")
        dgvErrors.Columns.Add("ColDesc", "Описание")
        dgvErrors.Columns.Add("ColLine", "Строка")
        dgvErrors.Columns.Add("ColCol", "Столбец")
        dgvErrors.Columns("ColCode").FillWeight = 15
        dgvErrors.Columns("ColDesc").FillWeight = 65
        dgvErrors.Columns("ColLine").FillWeight = 10
        dgvErrors.Columns("ColCol").FillWeight = 10
        AddHandler dgvErrors.CellDoubleClick, AddressOf OnErrorRowDoubleClick

        ' 2. Окно "Вывод"
        txtOutputLog = New RichTextBox() With {
            .Dock = DockStyle.Fill,
            .BackColor = Color.FromArgb(30, 30, 30),
            .ForeColor = Color.Gainsboro,
            .BorderStyle = BorderStyle.None,
            .ReadOnly = True,
            .Font = New Font("Consolas", 9.5F),
            .Visible = False
        }

        ' 3. Таблица "Отладка (Win32 / CLR)"
        dgvDebugEvents = New DataGridView() With {
            .Dock = DockStyle.Fill,
            .BackgroundColor = Color.FromArgb(30, 30, 30),
            .GridColor = Color.FromArgb(45, 45, 48),
            .BorderStyle = BorderStyle.None,
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .AllowUserToResizeRows = False,
            .ReadOnly = True,
            .RowHeadersVisible = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .MultiSelect = False,
            .EnableHeadersVisualStyles = False,
            .Font = New Font("Consolas", 8.5F),
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .Visible = False
        }
        dgvDebugEvents.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(37, 37, 38)
        dgvDebugEvents.ColumnHeadersDefaultCellStyle.ForeColor = Color.Silver
        dgvDebugEvents.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single
        dgvDebugEvents.DefaultCellStyle.BackColor = Color.FromArgb(30, 30, 30)
        dgvDebugEvents.DefaultCellStyle.ForeColor = Color.Gainsboro
        dgvDebugEvents.DefaultCellStyle.SelectionBackColor = Color.FromArgb(4, 57, 94)
        dgvDebugEvents.DefaultCellStyle.SelectionForeColor = Color.White

        dgvDebugEvents.Columns.Add("ColTime", "Время")
        dgvDebugEvents.Columns.Add("ColLayer", "Уровень (Win32 / CLR)")
        dgvDebugEvents.Columns.Add("ColEvent", "Событие")
        dgvDebugEvents.Columns.Add("ColDetails", "Детали")
        dgvDebugEvents.Columns("ColTime").FillWeight = 14
        dgvDebugEvents.Columns("ColLayer").FillWeight = 18
        dgvDebugEvents.Columns("ColEvent").FillWeight = 24
        dgvDebugEvents.Columns("ColDetails").FillWeight = 44

        panelBottomDock.Controls.Add(dgvErrors)
        panelBottomDock.Controls.Add(txtOutputLog)
        panelBottomDock.Controls.Add(dgvDebugEvents)
        panelBottomDock.Controls.Add(bottomHeader)

        PanelContent.Controls.Add(panelBottomDock)
        SwitchBottomTab(0)
    End Sub

    Private Sub SwitchBottomTab(tabIndex As Integer)
        If dgvErrors Is Nothing OrElse txtOutputLog Is Nothing OrElse dgvDebugEvents Is Nothing Then Exit Sub

        dgvErrors.Visible = (tabIndex = 0)
        txtOutputLog.Visible = (tabIndex = 1)
        dgvDebugEvents.Visible = (tabIndex = 2)

        Dim activeTabColor = If(isDarkTheme, Color.White, Color.FromArgb(20, 20, 25))
        Dim inactiveTabColor = If(isDarkTheme, Color.Silver, Color.FromArgb(100, 100, 105))

        btnTabErrors.ForeColor = If(tabIndex = 0, activeTabColor, inactiveTabColor)
        btnTabErrors.Font = New Font("Segoe UI", 8.5F, If(tabIndex = 0, FontStyle.Bold, FontStyle.Regular))

        btnTabOutput.ForeColor = If(tabIndex = 1, activeTabColor, inactiveTabColor)
        btnTabOutput.Font = New Font("Segoe UI", 8.5F, If(tabIndex = 1, FontStyle.Bold, FontStyle.Regular))

        btnTabDebug.ForeColor = If(tabIndex = 2, activeTabColor, inactiveTabColor)
        btnTabDebug.Font = New Font("Segoe UI", 8.5F, If(tabIndex = 2, FontStyle.Bold, FontStyle.Regular))
    End Sub

    Private Sub SwitchBottomTab(showErrors As Boolean)
        dgvErrors.Visible = showErrors
        txtOutputLog.Visible = Not showErrors

        If showErrors Then
            btnTabErrors.ForeColor = Color.White
            btnTabErrors.Font = New Font("Segoe UI", 8.5F, FontStyle.Bold)
            btnTabOutput.ForeColor = Color.Silver
            btnTabOutput.Font = New Font("Segoe UI", 8.5F, FontStyle.Regular)
        Else
            btnTabErrors.ForeColor = Color.Silver
            btnTabErrors.Font = New Font("Segoe UI", 8.5F, FontStyle.Regular)
            btnTabOutput.ForeColor = Color.White
            btnTabOutput.Font = New Font("Segoe UI", 8.5F, FontStyle.Bold)
        End If
    End Sub

    Private Sub OnErrorRowDoubleClick(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex < 0 Then Exit Sub
        Dim data = GetActiveTabData()
        If data Is Nothing OrElse data.Editor Is Nothing Then Exit Sub

        Dim lineNum As Integer = 1
        If Integer.TryParse(dgvErrors.Rows(e.RowIndex).Cells("ColLine").Value?.ToString(), lineNum) Then
            Dim targetLineIdx As Integer = Math.Max(0, Math.Min(data.Editor.Lines.Length - 1, lineNum - 1))
            Dim charIdx As Integer = data.Editor.GetFirstCharIndexFromLine(targetLineIdx)
            data.Editor.Select(charIdx, 0)
            data.Editor.ScrollToCaret()
            data.Editor.Focus()
        End If
    End Sub

    ' === КОМПИЛЯЦИЯ (CTRL+SHIFT+B) И ЗАПУСК (F5) ===

    Private Function CompileCurrentTab(runAfterSuccess As Boolean) As Boolean
        Dim data = GetActiveTabData()
        If data Is Nothing OrElse data.Editor Is Nothing Then Return False

        panelBottomDock.Visible = True
        dgvErrors.Rows.Clear()
        txtOutputLog.Clear()

        Dim tabTitle As String = If(String.IsNullOrEmpty(data.FilePath), "BSLiteBuild", Path.GetFileNameWithoutExtension(data.FilePath))
        Dim outExePath As String = Path.Combine(Path.GetTempPath(), $"{tabTitle}_{Guid.NewGuid():N}.exe")

        txtOutputLog.AppendText($"[{DateTime.Now:HH:mm:ss}] Сборка Roslyn начата: {tabTitle}..." & vbCrLf)

        Dim errors = RoslynEngine.CompileWithRoslyn(data.Editor.Text, outExePath).ToList()
        Dim errorCount As Integer = errors.Count

        For Each diag In errors
            Dim lineSpan = diag.Location.GetLineSpan()
            Dim lineNum As Integer = lineSpan.StartLinePosition.Line + 1
            Dim colNum As Integer = lineSpan.StartLinePosition.Character + 1
            dgvErrors.Rows.Add(diag.Id, diag.GetMessage(), lineNum, colNum)
            txtOutputLog.AppendText($"Строка {lineNum}, Стлб {colNum}: ошибка {diag.Id}: {diag.GetMessage()}" & vbCrLf)
        Next

        btnTabErrors.Text = $"Список ошибок ({errorCount})"

        If errorCount > 0 Then
            txtOutputLog.AppendText($"[{DateTime.Now:HH:mm:ss}] ========== Сборка: успешно: 0, с ошибками: {errorCount} ==========" & vbCrLf)
            SwitchBottomTab(0)
            Return False
        Else
            txtOutputLog.AppendText($"[{DateTime.Now:HH:mm:ss}] Сборка успешно завершена -> {outExePath}" & vbCrLf)
            txtOutputLog.AppendText($"[{DateTime.Now:HH:mm:ss}] ========== Сборка: успешно: 1, с ошибками: 0 ==========" & vbCrLf)
            SwitchBottomTab(1)

            If runAfterSuccess AndAlso File.Exists(outExePath) Then
                txtOutputLog.AppendText($"[{DateTime.Now:HH:mm:ss}] Запуск программы..." & vbCrLf)
                Process.Start(outExePath)
            End If
            Return True
        End If
    End Function

    Private Sub StartHybridDebugSession()
        Dim data = GetActiveTabData()
        If data Is Nothing OrElse data.Editor Is Nothing Then Exit Sub

        Dim outExePath As String = Path.Combine(Path.GetTempPath(), $"BSLiteDebug_{Guid.NewGuid():N}.exe")
        Dim errors = RoslynEngine.CompileWithRoslyn(data.Editor.Text, outExePath).ToList()
        If errors.Count > 0 Then
            CompileCurrentTab(False)
            Exit Sub
        End If

        If hybridDebugger Is Nothing Then
            hybridDebugger = New HybridDebugger()
            AddHandler hybridDebugger.DebugLogReceived, Sub(ts, layer, evName, det)
                                                            If Me.IsDisposed Then Exit Sub
                                                            Me.BeginInvoke(Sub()
                                                                               dgvDebugEvents.Rows.Add(ts, layer, evName, det)
                                                                               If dgvDebugEvents.Rows.Count > 0 Then
                                                                                   dgvDebugEvents.FirstDisplayedScrollingRowIndex = dgvDebugEvents.Rows.Count - 1
                                                                               End If
                                                                           End Sub)
                                                        End Sub
        End If

        dgvDebugEvents.Rows.Clear()
        panelBottomDock.Visible = True
        SwitchBottomTab(2)
        dgvDebugEvents.BringToFront()

        hybridDebugger.StartDebugging(outExePath)
    End Sub


    ' === INTELLISENSE В СТИЛЕ VS CODE ===

    Private Sub UpdateIntelliSenseForEditor(ed As RichTextBox, forceShow As Boolean)
        If intelliPopup Is Nothing OrElse ed Is Nothing Then Exit Sub

        Dim caretPos As Integer = ed.SelectionStart
        Dim textBefore As String = ed.Text.Substring(0, caretPos)

        ' Находим начало текущего набираемого слова (останавливаемся перед точкой, пробелом или спецсимволом)
        Dim wordStart As Integer = caretPos
        While wordStart > 0 AndAlso (Char.IsLetterOrDigit(textBefore(wordStart - 1)) OrElse textBefore(wordStart - 1) = "_"c)
            wordStart -= 1
        End While

        Dim prefix As String = textBefore.Substring(wordStart)
        Dim isAfterDot As Boolean = (wordStart > 0 AndAlso textBefore(wordStart - 1) = "."c)

        ' Если не нажато Ctrl+Space, не введена ни одна буква и курсор не сразу после точки — скрываем список
        If Not forceShow AndAlso prefix.Length < 1 AndAlso Not isAfterDot Then
            intelliPopup.HidePopup()
            Exit Sub
        End If

        ' Запрашиваем у Roslyn доступные символы в текущей точке (включая члены класса после точки ".")
        Dim candidates = RoslynEngine.GetRoslynCompletions(ed.Text, caretPos, BaseVocabulary)

        If candidates Is Nothing OrElse candidates.Count = 0 Then
            intelliPopup.HidePopup()
            Exit Sub
        End If

        Dim matches As List(Of String)
        If prefix.Length = 0 Then
            matches = candidates.Take(15).ToList()
        Else
            matches = candidates.
                Where(Function(w) w.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) AndAlso Not String.Equals(w, prefix, StringComparison.Ordinal)).
                Take(15).
                ToList()
        End If

        If matches.Count = 0 Then
            intelliPopup.HidePopup()
            Exit Sub
        End If

        ' Вычисляем позицию окна подсказок прямо под курсором
        Dim ptInEditor As Point = ed.GetPositionFromCharIndex(wordStart)
        Dim screenPt As Point = ed.PointToScreen(New Point(ptInEditor.X, ptInEditor.Y + ed.Font.Height + 2))
        Dim ptInContent As Point = PanelContent.PointToClient(screenPt)

        Dim bottomSpace As Integer = If(panelBottomDock IsNot Nothing AndAlso panelBottomDock.Visible, panelBottomDock.Height, 0)
        Dim availableHeight As Integer = PanelContent.Height - bottomSpace

        Dim popupX As Integer = Math.Max(4, Math.Min(PanelContent.Width - intelliPopup.Width - 80, ptInContent.X))
        Dim popupY As Integer = ptInContent.Y
        If popupY + 180 > availableHeight Then
            popupY = Math.Max(4, ptInContent.Y - ed.Font.Height - 184)
        End If

        intelliPopup.ShowSuggestions(ed, wordStart, prefix.Length, matches, New Point(popupX, popupY), isDarkTheme)
    End Sub


    ' === СЕМАНТИЧЕСКАЯ ПОДСВЕТКА СИНТАКСИСА (VS CODE DARK+ / LIGHT+) ===

    Private Sub ApplySyntaxHighlighting(data As TabData)
        If data Is Nothing OrElse data.Editor Is Nothing OrElse data.IsHighlighting Then Exit Sub

        data.IsHighlighting = True
        Try
            RoslynEngine.HighlightWithRoslyn(data.Editor, isDarkTheme)
        Finally
            data.IsHighlighting = False
        End Try
    End Sub

    ' === АВТООТСТУП ПО ENTER И АВТОЗАКРЫТИЕ СКОБОК/КАВЫЧЕК ===

    Private Sub OnEditorKeyDown(sender As Object, e As KeyEventArgs)
        If intelliPopup IsNot Nothing AndAlso intelliPopup.Visible Then Exit Sub

        Dim ed As RichTextBox = TryCast(sender, RichTextBox)
        If ed Is Nothing Then Exit Sub

        If e.KeyCode = Keys.Enter AndAlso Not e.Control AndAlso Not e.Shift AndAlso Not e.Alt Then
            e.SuppressKeyPress = True

            Dim caretPos As Integer = ed.SelectionStart
            Dim lineIndex As Integer = ed.GetLineFromCharIndex(caretPos)
            Dim lineStart As Integer = ed.GetFirstCharIndexFromLine(lineIndex)
            Dim textBeforeCaretOnLine As String = ed.Text.Substring(lineStart, caretPos - lineStart)

            Dim indentCount As Integer = 0
            While indentCount < textBeforeCaretOnLine.Length AndAlso (textBeforeCaretOnLine(indentCount) = " "c OrElse textBeforeCaretOnLine(indentCount) = ControlChars.Tab)
                indentCount += 1
            End While
            Dim currentIndent As String = textBeforeCaretOnLine.Substring(0, indentCount)

            Dim trimmedLine As String = textBeforeCaretOnLine.Trim()
            Dim opensBlock As Boolean =
                Regex.IsMatch(trimmedLine, "^(Public|Private|Friend|Protected|Shared|Overrides)?\s*(Class|Module|Structure|Interface|Enum|Sub|Function|Property|Get|Set)\b", RegexOptions.IgnoreCase) OrElse
                Regex.IsMatch(trimmedLine, "^(If\b.*\bThen|ElseIf\b.*\bThen|Else|For\b|While\b|Do\b|Select\b|Case\b|Try|Catch|Finally|With\b|Using\b)\s*$", RegexOptions.IgnoreCase) OrElse
                trimmedLine.EndsWith("{")

            Dim extraIndent As String = If(opensBlock, "    ", String.Empty)

            Dim charAfter As Char = If(caretPos < ed.TextLength, ed.Text(caretPos), ControlChars.NullChar)
            If trimmedLine.EndsWith("{") AndAlso charAfter = "}"c Then
                ed.SelectedText = ControlChars.Lf & currentIndent & "    " & ControlChars.Lf & currentIndent
                ed.SelectionStart = caretPos + 1 + currentIndent.Length + 4
            Else
                ed.SelectedText = ControlChars.Lf & currentIndent & extraIndent
            End If

        ElseIf e.KeyCode = Keys.Back AndAlso ed.SelectionLength = 0 AndAlso ed.SelectionStart > 0 AndAlso ed.SelectionStart < ed.TextLength Then
            Dim pos As Integer = ed.SelectionStart
            Dim leftChar As Char = ed.Text(pos - 1)
            Dim rightChar As Char = ed.Text(pos)

            If (leftChar = "("c AndAlso rightChar = ")"c) OrElse
               (leftChar = "["c AndAlso rightChar = "]"c) OrElse
               (leftChar = "{"c AndAlso rightChar = "}"c) OrElse
               (leftChar = """"c AndAlso rightChar = """"c) Then
                e.SuppressKeyPress = True
                ed.Select(pos - 1, 2)
                ed.SelectedText = String.Empty
            End If
        End If
    End Sub

    Private Sub OnEditorKeyPress(sender As Object, e As KeyPressEventArgs)
        Dim ed As RichTextBox = TryCast(sender, RichTextBox)
        If ed Is Nothing Then Exit Sub

        Dim pos As Integer = ed.SelectionStart
        Dim nextChar As Char = If(pos < ed.TextLength, ed.Text(pos), ControlChars.NullChar)

        If (e.KeyChar = ")"c OrElse e.KeyChar = "]"c OrElse e.KeyChar = "}"c OrElse e.KeyChar = """"c) AndAlso nextChar = e.KeyChar Then
            e.Handled = True
            ed.SelectionStart = pos + 1
            Exit Sub
        End If

        If ed.SelectionLength > 0 Then
            Dim closeWrap As Char = GetMatchingCloseChar(e.KeyChar)
            If closeWrap <> ControlChars.NullChar Then
                e.Handled = True
                Dim selected As String = ed.SelectedText
                ed.SelectedText = e.KeyChar & selected & closeWrap
                ed.Select(pos + 1, selected.Length)
                Exit Sub
            End If
        End If

        Dim closingChar As Char = GetMatchingCloseChar(e.KeyChar)
        If closingChar <> ControlChars.NullChar Then
            If Char.IsLetterOrDigit(nextChar) Then Exit Sub

            e.Handled = True
            ed.SelectedText = e.KeyChar & closingChar
            ed.SelectionStart = pos + 1
        End If
    End Sub

    Private Function GetMatchingCloseChar(openChar As Char) As Char
        Select Case openChar
            Case "("c : Return ")"c
            Case "["c : Return "]"c
            Case "{"c : Return "}"c
            Case """"c : Return """"c
            Case Else : Return ControlChars.NullChar
        End Select
    End Function

    ' === DRAG & DROP И ЗАЩИТА ОТ ПОТЕРИ ТЕКСТА ===

    Private Sub OnFileDragEnter(sender As Object, e As DragEventArgs)
        If e.Data.GetDataPresent(DataFormats.FileDrop) Then
            e.Effect = DragDropEffects.Copy
        Else
            e.Effect = DragDropEffects.None
        End If
    End Sub

    Private Sub OnFileDragDrop(sender As Object, e As DragEventArgs)
        If Not e.Data.GetDataPresent(DataFormats.FileDrop) Then Exit Sub

        Dim files As String() = TryCast(e.Data.GetData(DataFormats.FileDrop), String())
        If files Is Nothing Then Exit Sub

        For Each filePath As String In files
            If File.Exists(filePath) Then
                Try
                    Dim content As String = File.ReadAllText(filePath, Encoding.UTF8)
                    CreateNewTab(Path.GetFileName(filePath), filePath, content)
                Catch ex As Exception
                    MessageBox.Show($"Не удалось открыть файл {Path.GetFileName(filePath)}: {ex.Message}", "BSLite", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End Try
            End If
        Next
    End Sub

    Private Sub Form1_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        Dim sessionList As New List(Of SavedTabEntry)()
        For Each tab As Panel In tabsStripContainer.Controls.OfType(Of Panel)()
            Dim data = TryCast(tab.Tag, TabData)
            Dim lbl = tab.Controls.OfType(Of Label)().FirstOrDefault()
            If data IsNot Nothing AndAlso data.Editor IsNot Nothing Then
                sessionList.Add(New SavedTabEntry() With {
                    .Title = If(lbl IsNot Nothing, lbl.Text.TrimEnd("*"c, " "c), "Untitled"),
                    .FilePath = data.FilePath,
                    .Content = data.Editor.Text,
                    .IsModified = data.IsModified
                })
            End If
        Next
        SessionManager.SaveSession(sessionList)
    End Sub

    Private Function ConfirmSaveBeforeClose(tab As Panel) As Boolean
        Dim data = TryCast(tab.Tag, TabData)
        If data Is Nothing OrElse Not data.IsModified Then Return True

        Dim lbl = tab.Controls.OfType(Of Label)().FirstOrDefault()
        Dim docName As String = If(lbl IsNot Nothing, lbl.Text.TrimEnd("*"c, " "c), "Документ")

        Dim res As DialogResult = MessageBox.Show(
            $"Сохранить изменения в файле «{docName}» перед закрытием?",
            "BSLite Text Editor",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question
        )

        If res = DialogResult.Cancel Then
            Return False
        ElseIf res = DialogResult.Yes Then
            Return SaveTabDocument(tab)
        End If

        Return True
    End Function

    ' === ИЗМЕНЕНИЕ РАЗМЕРА ОКНА ЗА КРАЯ И УГЛЫ ===

    Protected Overrides Sub WndProc(ByRef m As Message)
        MyBase.WndProc(m)

        If m.Msg = WM_NCHITTEST AndAlso Me.WindowState = FormWindowState.Normal Then
            Dim screenPoint As New Point(m.LParam.ToInt32())
            Dim clientPoint As Point = Me.PointToClient(screenPoint)

            Dim onLeft As Boolean = clientPoint.X <= RESIZE_BORDER
            Dim onRight As Boolean = clientPoint.X >= Me.ClientSize.Width - RESIZE_BORDER
            Dim onTop As Boolean = clientPoint.Y <= RESIZE_BORDER
            Dim onBottom As Boolean = clientPoint.Y >= Me.ClientSize.Height - RESIZE_BORDER

            If onTop AndAlso onLeft Then
                m.Result = CType(HTTOPLEFT, IntPtr)
            ElseIf onTop AndAlso onRight Then
                m.Result = CType(HTTOPRIGHT, IntPtr)
            ElseIf onBottom AndAlso onLeft Then
                m.Result = CType(HTBOTTOMLEFT, IntPtr)
            ElseIf onBottom AndAlso onRight Then
                m.Result = CType(HTBOTTOMRIGHT, IntPtr)
            ElseIf onLeft Then
                m.Result = CType(HTLEFT, IntPtr)
            ElseIf onRight Then
                m.Result = CType(HTRIGHT, IntPtr)
            ElseIf onTop Then
                m.Result = CType(HTTOP, IntPtr)
            ElseIf onBottom Then
                m.Result = CType(HTBOTTOM, IntPtr)
            End If
        End If
    End Sub

    ' === ПОИСК/ЗАМЕНА И НАСТРОЙКИ ===

    Private Sub InitFindReplaceWidget()
        panelFindReplace = New Panel() With {
            .Size = New Size(340, 82),
            .Location = New Point(PanelContent.Width - 432, 8),
            .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
            .BackColor = Color.FromArgb(37, 37, 38),
            .Visible = False
        }
        AddHandler panelFindReplace.Paint, Sub(s, pe)
                                               Using pen As New Pen(Color.FromArgb(65, 65, 70), 1)
                                                   pe.Graphics.DrawRectangle(pen, 0, 0, panelFindReplace.Width - 1, panelFindReplace.Height - 1)
                                               End Using
                                               Using accentBrush As New SolidBrush(Color.FromArgb(0, 122, 204))
                                                   pe.Graphics.FillRectangle(accentBrush, 0, 0, 3, panelFindReplace.Height)
                                               End Using
                                           End Sub

        txtFind = New TextBox() With {
            .Location = New Point(12, 10),
            .Size = New Size(190, 23),
            .BackColor = Color.FromArgb(51, 51, 55),
            .ForeColor = Color.White,
            .BorderStyle = BorderStyle.FixedSingle,
            .Font = New Font("Segoe UI", 9.0F)
        }
        AddHandler txtFind.KeyDown, Sub(s, ke)
                                        If ke.KeyCode = Keys.Enter Then
                                            ke.SuppressKeyPress = True
                                            FindNextMatch()
                                        ElseIf ke.KeyCode = Keys.Escape Then
                                            panelFindReplace.Visible = False
                                        End If
                                    End Sub

        txtReplace = New TextBox() With {
            .Location = New Point(12, 44),
            .Size = New Size(190, 23),
            .BackColor = Color.FromArgb(51, 51, 55),
            .ForeColor = Color.White,
            .BorderStyle = BorderStyle.FixedSingle,
            .Font = New Font("Segoe UI", 9.0F)
        }
        AddHandler txtReplace.KeyDown, Sub(s, ke)
                                           If ke.KeyCode = Keys.Escape Then panelFindReplace.Visible = False
                                       End Sub

        Dim btnFindNext As New Button() With {
            .Text = "Найти",
            .Location = New Point(210, 9),
            .Size = New Size(86, 25),
            .FlatStyle = FlatStyle.Flat,
            .BackColor = Color.FromArgb(0, 122, 204),
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 8.5F),
            .Cursor = Cursors.Hand
        }
        btnFindNext.FlatAppearance.BorderSize = 0
        AddHandler btnFindNext.Click, Sub() FindNextMatch()

        Dim btnReplaceAll As New Button() With {
            .Text = "Заменить всё",
            .Location = New Point(210, 43),
            .Size = New Size(86, 25),
            .FlatStyle = FlatStyle.Flat,
            .BackColor = Color.FromArgb(58, 58, 62),
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 8.5F),
            .Cursor = Cursors.Hand
        }
        btnReplaceAll.FlatAppearance.BorderSize = 0
        AddHandler btnReplaceAll.Click, Sub() ReplaceAllMatches()

        Dim btnCloseFind As New Button() With {
            .Text = "✕",
            .Location = New Point(304, 8),
            .Size = New Size(26, 26),
            .FlatStyle = FlatStyle.Flat,
            .ForeColor = Color.Silver,
            .Font = New Font("Segoe UI", 9.0F),
            .Cursor = Cursors.Hand
        }
        btnCloseFind.FlatAppearance.BorderSize = 0
        btnCloseFind.FlatAppearance.MouseOverBackColor = Color.FromArgb(65, 65, 70)
        AddHandler btnCloseFind.Click, Sub()
                                           panelFindReplace.Visible = False
                                           Dim data = GetActiveTabData()
                                           If data IsNot Nothing Then data.Editor.Focus()
                                       End Sub

        panelFindReplace.Controls.AddRange({txtFind, txtReplace, btnFindNext, btnReplaceAll, btnCloseFind})
        PanelContent.Controls.Add(panelFindReplace)
    End Sub

    Private Sub ShowFindReplacePanel(focusReplace As Boolean)
        panelSettings.Visible = False
        intelliPopup.HidePopup()
        panelFindReplace.Visible = True
        panelFindReplace.BringToFront()

        Dim data = GetActiveTabData()
        If data IsNot Nothing AndAlso Not String.IsNullOrEmpty(data.Editor.SelectedText) Then
            txtFind.Text = data.Editor.SelectedText
        End If

        If focusReplace Then
            txtReplace.Focus()
        Else
            txtFind.Focus()
            txtFind.SelectAll()
        End If
    End Sub

    Private Sub FindNextMatch()
        Dim data = GetActiveTabData()
        If data Is Nothing OrElse String.IsNullOrEmpty(txtFind.Text) Then Exit Sub

        Dim ed As RichTextBox = data.Editor
        Dim startPos As Integer = ed.SelectionStart + ed.SelectionLength
        Dim foundIndex As Integer = ed.Text.IndexOf(txtFind.Text, startPos, StringComparison.OrdinalIgnoreCase)

        If foundIndex = -1 AndAlso startPos > 0 Then
            foundIndex = ed.Text.IndexOf(txtFind.Text, 0, StringComparison.OrdinalIgnoreCase)
        End If

        If foundIndex >= 0 Then
            ed.Select(foundIndex, txtFind.Text.Length)
            ed.ScrollToCaret()
            ed.Focus()
        End If
    End Sub

    Private Sub ReplaceAllMatches()
        Dim data = GetActiveTabData()
        If data Is Nothing OrElse String.IsNullOrEmpty(txtFind.Text) Then Exit Sub

        Dim ed As RichTextBox = data.Editor
        If ed.Text.IndexOf(txtFind.Text, StringComparison.OrdinalIgnoreCase) >= 0 Then
            ed.Text = ed.Text.Replace(txtFind.Text, txtReplace.Text)
        End If
    End Sub

    Private Sub InitSettingsWidget()
        panelSettings = New Panel() With {
            .Size = New Size(320, 260),
            .Location = New Point((PanelContent.Width - 320) \ 2, (PanelContent.Height - 260) \ 2),
            .Anchor = AnchorStyles.None,
            .BackColor = Color.FromArgb(37, 37, 38),
            .Visible = False
        }
        AddHandler panelSettings.Paint, Sub(s, pe)
                                            Using pen As New Pen(Color.FromArgb(0, 122, 204), 1)
                                                pe.Graphics.DrawRectangle(pen, 0, 0, panelSettings.Width - 1, panelSettings.Height - 1)
                                            End Using
                                        End Sub

        Dim lblHeader As New Label() With {
            .Text = "Настройки BSLite",
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold),
            .Location = New Point(16, 12),
            .Size = New Size(240, 26)
        }

        Dim btnCloseSet As New Button() With {
            .Text = "✕",
            .Location = New Point(282, 10),
            .Size = New Size(28, 28),
            .FlatStyle = FlatStyle.Flat,
            .ForeColor = Color.Silver,
            .Cursor = Cursors.Hand
        }
        btnCloseSet.FlatAppearance.BorderSize = 0
        btnCloseSet.FlatAppearance.MouseOverBackColor = Color.Crimson
        AddHandler btnCloseSet.Click, Sub() panelSettings.Visible = False

        Dim lblFont As New Label() With {
            .Text = "Шрифт редактора:",
            .ForeColor = Color.Gainsboro,
            .Font = New Font("Segoe UI", 9.0F),
            .Location = New Point(16, 52),
            .Size = New Size(130, 22)
        }

        Dim cmbFont As New ComboBox() With {
            .Location = New Point(155, 50),
            .Size = New Size(145, 24),
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .BackColor = Color.FromArgb(51, 51, 55),
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat
        }
        cmbFont.Items.AddRange({"Consolas", "Cascadia Code", "Courier New", "Lucida Console", "Segoe UI"})
        cmbFont.SelectedItem = currentFontFamily
        AddHandler cmbFont.SelectedIndexChanged, Sub()
                                                     currentFontFamily = cmbFont.SelectedItem.ToString()
                                                     ApplyEditorSettingsToAllTabs()
                                                 End Sub

        Dim lblSize As New Label() With {
            .Text = "Размер шрифта (pt):",
            .ForeColor = Color.Gainsboro,
            .Font = New Font("Segoe UI", 9.0F),
            .Location = New Point(16, 92),
            .Size = New Size(130, 22)
        }

        Dim numSize As New NumericUpDown() With {
            .Location = New Point(155, 90),
            .Size = New Size(80, 24),
            .Minimum = 8,
            .Maximum = 28,
            .DecimalPlaces = 1,
            .Increment = 0.5D,
            .Value = CDec(currentFontSize),
            .BackColor = Color.FromArgb(51, 51, 55),
            .ForeColor = Color.White,
            .BorderStyle = BorderStyle.FixedSingle
        }
        AddHandler numSize.ValueChanged, Sub()
                                             currentFontSize = CSng(numSize.Value)
                                             ApplyEditorSettingsToAllTabs()
                                         End Sub

        Dim chkWrap As New CheckBox() With {
            .Text = "Перенос длинных строк (Word Wrap)",
            .ForeColor = Color.Gainsboro,
            .Font = New Font("Segoe UI", 9.0F),
            .Location = New Point(16, 134),
            .Size = New Size(280, 24),
            .Checked = currentWordWrap,
            .Cursor = Cursors.Hand
        }
        AddHandler chkWrap.CheckedChanged, Sub()
                                               currentWordWrap = chkWrap.Checked
                                               ApplyEditorSettingsToAllTabs()
                                           End Sub

        Dim btnToggleTheme As New Button() With {
            .Text = "Переключить тему (Dark / Light)",
            .Location = New Point(16, 185),
            .Size = New Size(284, 36),
            .FlatStyle = FlatStyle.Flat,
            .BackColor = Color.FromArgb(0, 122, 204),
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
            .Cursor = Cursors.Hand
        }
        btnToggleTheme.FlatAppearance.BorderSize = 0
        AddHandler btnToggleTheme.Click, Sub()
                                             isDarkTheme = Not isDarkTheme
                                             ApplyThemeToApplication()
                                         End Sub

        panelSettings.Controls.AddRange({lblHeader, btnCloseSet, lblFont, cmbFont, lblSize, numSize, chkWrap, btnToggleTheme})
        PanelContent.Controls.Add(panelSettings)
    End Sub

    Private Sub btnMenuItem2_Click(sender As Object, e As EventArgs) Handles btnMenuItem2.Click
        panelFindReplace.Visible = False
        intelliPopup.HidePopup()
        panelSettings.Visible = Not panelSettings.Visible
        If panelSettings.Visible Then
            panelSettings.Location = New Point((PanelContent.Width - panelSettings.Width) \ 2, (PanelContent.Height - panelSettings.Height) \ 2)
            panelSettings.BringToFront()
        End If
    End Sub

    Private Sub ApplyEditorSettingsToAllTabs()
        Dim newFont As New Font(currentFontFamily, currentFontSize, FontStyle.Regular)
        For Each tab As Panel In tabsStripContainer.Controls.OfType(Of Panel)()
            Dim data = TryCast(tab.Tag, TabData)
            If data IsNot Nothing AndAlso data.Editor IsNot Nothing Then
                data.Editor.Font = newFont
                data.Editor.WordWrap = currentWordWrap
                If data.VScrollbar IsNot Nothing Then data.VScrollbar.SyncWithEditor()
                If data.Minimap IsNot Nothing Then data.Minimap.Invalidate()
            End If
        Next
    End Sub

    Private Sub ApplyThemeToApplication()
        Dim bgEditor = If(isDarkTheme, Color.FromArgb(30, 30, 30), Color.FromArgb(255, 255, 255))
        Dim fgEditor = If(isDarkTheme, Color.FromArgb(212, 212, 212), Color.FromArgb(30, 30, 30))
        Dim bgChrome = If(isDarkTheme, Color.FromArgb(37, 37, 38), Color.FromArgb(238, 238, 242))
        Dim fgChrome = If(isDarkTheme, Color.White, Color.FromArgb(30, 30, 30))
        Dim bgInput = If(isDarkTheme, Color.FromArgb(51, 51, 55), Color.FromArgb(255, 255, 255))
        Dim gridLine = If(isDarkTheme, Color.FromArgb(45, 45, 48), Color.FromArgb(215, 215, 220))
        Dim selBack = If(isDarkTheme, Color.FromArgb(4, 57, 94), Color.FromArgb(0, 120, 215))
        Dim hoverChrome = If(isDarkTheme, Color.FromArgb(60, 60, 65), Color.FromArgb(215, 215, 222))

        Me.BackColor = bgEditor
        PanelContent.BackColor = bgEditor
        PanelTitleBar.BackColor = bgChrome
        PanelMenu.BackColor = bgChrome

        btnMenu.ForeColor = fgChrome
        If btnExplorer IsNot Nothing Then btnExplorer.ForeColor = fgChrome
        btnMinimize.ForeColor = fgChrome
        btnMaximize.ForeColor = fgChrome
        btnClose.ForeColor = fgChrome
        btnNewTab.ForeColor = If(isDarkTheme, Color.Silver, Color.DimGray)

        For Each btn As Button In {btnMenu, btnExplorer, btnNewTab, btnMinimize, btnMaximize}
            If btn IsNot Nothing Then
                btn.FlatAppearance.MouseOverBackColor = hoverChrome
            End If
        Next

        If btnBuild IsNot Nothing Then
            btnBuild.BackColor = If(isDarkTheme, Color.FromArgb(45, 45, 48), Color.FromArgb(225, 225, 230))
            btnBuild.ForeColor = fgChrome
            btnBuild.FlatAppearance.MouseOverBackColor = If(isDarkTheme, Color.FromArgb(62, 62, 66), Color.FromArgb(205, 205, 212))
        End If

        If solutionExplorer IsNot Nothing Then
            solutionExplorer.ApplyTheme(isDarkTheme)
        End If

        For Each btn As Button In PanelMenu.Controls.OfType(Of Button)()
            btn.ForeColor = fgChrome
            If btn IsNot btnMenuExit Then
                btn.FlatAppearance.MouseOverBackColor = hoverChrome
            End If
        Next

        ' 1. Нижняя панель (Список ошибок, Вывод, Отладка Win32 / CLR)
        If panelBottomDock IsNot Nothing Then
            panelBottomDock.BackColor = bgEditor
            For Each hdr As Panel In panelBottomDock.Controls.OfType(Of Panel)()
                hdr.BackColor = bgChrome
                For Each b As Button In hdr.Controls.OfType(Of Button)()
                    b.FlatAppearance.MouseOverBackColor = hoverChrome
                Next
                hdr.Invalidate()
            Next
        End If

        Dim activeBottomIdx As Integer = If(dgvErrors IsNot Nothing AndAlso dgvErrors.Visible, 0, If(txtOutputLog IsNot Nothing AndAlso txtOutputLog.Visible, 1, 2))
        SwitchBottomTab(activeBottomIdx)

        If txtOutputLog IsNot Nothing Then
            txtOutputLog.BackColor = bgEditor
            txtOutputLog.ForeColor = fgEditor
            Dim savedPos = txtOutputLog.SelectionStart
            txtOutputLog.SelectAll()
            txtOutputLog.SelectionColor = fgEditor
            txtOutputLog.Select(savedPos, 0)
        End If

        For Each dgv In {dgvErrors, dgvDebugEvents}
            If dgv IsNot Nothing Then
                dgv.BackgroundColor = bgEditor
                dgv.GridColor = gridLine
                dgv.ColumnHeadersDefaultCellStyle.BackColor = bgChrome
                dgv.ColumnHeadersDefaultCellStyle.ForeColor = fgChrome
                dgv.DefaultCellStyle.BackColor = bgEditor
                dgv.DefaultCellStyle.ForeColor = fgEditor
                dgv.RowsDefaultCellStyle.BackColor = bgEditor
                dgv.RowsDefaultCellStyle.ForeColor = fgEditor
                dgv.DefaultCellStyle.SelectionBackColor = selBack
                dgv.DefaultCellStyle.SelectionForeColor = Color.White
                dgv.Invalidate()
            End If
        Next

        ' 2. Окно настроек (panelSettings)
        If panelSettings IsNot Nothing Then
            panelSettings.BackColor = bgChrome
            For Each ctrl As Control In panelSettings.Controls
                If TypeOf ctrl Is Label OrElse TypeOf ctrl Is CheckBox Then
                    ctrl.ForeColor = fgChrome
                ElseIf TypeOf ctrl Is ComboBox OrElse TypeOf ctrl Is NumericUpDown Then
                    ctrl.BackColor = bgInput
                    ctrl.ForeColor = fgChrome
                End If
            Next
            panelSettings.Invalidate()
        End If

        ' 3. Виджет Поиска и Замены (panelFindReplace)
        If panelFindReplace IsNot Nothing Then
            panelFindReplace.BackColor = bgChrome
            txtFind.BackColor = bgInput
            txtFind.ForeColor = fgChrome
            txtReplace.BackColor = bgInput
            txtReplace.ForeColor = fgChrome
            panelFindReplace.Invalidate()
        End If

        ' 4. Всплывающая карточка Quick Info
        If panelQuickInfo IsNot Nothing Then
            panelQuickInfo.BackColor = bgChrome
            lblQuickDesc.ForeColor = fgChrome
            panelQuickInfo.Invalidate()
        End If

        ' 5. Вкладки, крестики закрытия и редакторы
        For Each tab As Panel In tabsStripContainer.Controls.OfType(Of Panel)()
            For Each btnCloseTab As Button In tab.Controls.OfType(Of Button)()
                btnCloseTab.ForeColor = If(isDarkTheme, Color.Silver, Color.DimGray)
                btnCloseTab.FlatAppearance.MouseOverBackColor = hoverChrome
            Next

            Dim data = TryCast(tab.Tag, TabData)
            If data IsNot Nothing Then
                data.HostContainer.BackColor = bgEditor
                data.Editor.BackColor = bgEditor
                data.Editor.ForeColor = fgEditor

                Dim vsEd = TryCast(data.Editor, VisualStudioEditor)
                If vsEd IsNot Nothing Then vsEd.IsDarkTheme = isDarkTheme

                ApplySyntaxHighlighting(data)
                For Each gutter In data.HostContainer.Controls.OfType(Of LineNumberGutter)()
                    gutter.BackColor = bgEditor
                    gutter.Invalidate()
                Next
                If data.VScrollbar IsNot Nothing Then
                    data.VScrollbar.BackColor = bgEditor
                    data.VScrollbar.Invalidate()
                End If
                If data.Minimap IsNot Nothing Then
                    data.Minimap.IsDark = isDarkTheme
                    data.Minimap.BackColor = bgEditor
                    data.Minimap.Invalidate()
                End If
            End If
        Next

        If activeTab IsNot Nothing Then SelectTab(activeTab)
        PanelTitleBar.Invalidate()
        PanelMenu.Invalidate()
    End Sub

    ' === ГЕНЕРАЦИЯ 3D-ЛОГОТИПА 256x256 И ИКОНКИ ===

    Private Function Render3DLogoBitmap(size As Integer) As Bitmap
        Dim bmp As New Bitmap(size, size)

        Using g As Graphics = Graphics.FromImage(bmp)
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
            g.Clear(Color.Transparent)

            Dim s As Single = CSng(size)
            Dim pts As PointF() = {
                New PointF(s * 0.14F, s * 0.16F),
                New PointF(s * 0.25F, s * 0.3F),
                New PointF(s * 0.56F, s * 0.72F),
                New PointF(s * 0.86F, s * 0.58F),
                New PointF(s * 0.64F, s * 0.24F),
                New PointF(s * 0.25F, s * 0.3F),
                New PointF(s * 0.12F, s * 0.44F)
            }

            Using path As New Drawing2D.GraphicsPath()
                path.AddCurve(pts, 0.55F)

                Using shadowMatrix As New Drawing2D.Matrix()
                    shadowMatrix.Translate(s * 0.02F, s * 0.05F)
                    Using shadowPath As Drawing2D.GraphicsPath = DirectCast(path.Clone(), Drawing2D.GraphicsPath)
                        shadowPath.Transform(shadowMatrix)
                        Using shadowPen As New Pen(Color.FromArgb(140, 0, 45, 85), Math.Max(2.0F, s * 0.15F)) With {
                            .StartCap = Drawing2D.LineCap.Round,
                            .EndCap = Drawing2D.LineCap.Round,
                            .LineJoin = Drawing2D.LineJoin.Round
                        }
                            g.DrawPath(shadowPen, shadowPath)
                        End Using
                    End Using
                End Using

                Using bodyBrush As New Drawing2D.LinearGradientBrush(
                    New RectangleF(0, 0, s, s),
                    Color.FromArgb(255, 56, 189, 248),
                    Color.FromArgb(255, 0, 102, 180),
                    45.0F),
                      bodyPen As New Pen(bodyBrush, Math.Max(2.0F, s * 0.14F)) With {
                    .StartCap = Drawing2D.LineCap.Round,
                    .EndCap = Drawing2D.LineCap.Round,
                    .LineJoin = Drawing2D.LineJoin.Round
                }
                    g.DrawPath(bodyPen, path)
                End Using

                Using highlightMatrix As New Drawing2D.Matrix()
                    highlightMatrix.Translate(-s * 0.01F, -s * 0.015F)
                    Using highlightPath As Drawing2D.GraphicsPath = DirectCast(path.Clone(), Drawing2D.GraphicsPath)
                        highlightPath.Transform(highlightMatrix)
                        Using highlightPen As New Pen(Color.FromArgb(170, 224, 242, 254), Math.Max(1.0F, s * 0.045F)) With {
                            .StartCap = Drawing2D.LineCap.Round,
                            .EndCap = Drawing2D.LineCap.Round,
                            .LineJoin = Drawing2D.LineJoin.Round
                        }
                            g.DrawPath(highlightPen, highlightPath)
                        End Using
                    End Using
                End Using
            End Using
        End Using

        Return bmp
    End Function

    Private Sub SetupTitleBarIcon()
        If picAppIcon.Image Is Nothing Then
            If Me.Icon IsNot Nothing Then
                picAppIcon.Image = Me.Icon.ToBitmap()
            Else
                picAppIcon.Image = Render3DLogoBitmap(32)
            End If
        End If
    End Sub

    Private Sub SetupMenuBottomLogo()
        If Me.Icon IsNot Nothing Then
            Using bigIcon As New Icon(Me.Icon, New Size(256, 256))
                picMenuLogo.Image = bigIcon.ToBitmap()
            End Using
        Else
            picMenuLogo.Image = Render3DLogoBitmap(256)
        End If

        picMenuLogo.Width = MENU_MAX_WIDTH - 1
        picMenuLogo.Height = 140
        AlignMenuBottomLogo()
    End Sub
    Private Sub AlignMenuBottomLogo()
        If picMenuLogo Is Nothing Then Exit Sub

        Dim buttonsHeight As Integer = PanelMenu.Padding.Top
        For Each btn As Button In PanelMenu.Controls.OfType(Of Button)()
            buttonsHeight += btn.Height + btn.Margin.Vertical
        Next

        Dim freeSpace As Integer = PanelMenu.ClientSize.Height - buttonsHeight - picMenuLogo.Height - 10
        picMenuLogo.Margin = New Padding(0, Math.Max(8, freeSpace), 0, 0)
    End Sub

    ' === ГОРЯЧИЕ КЛАВИШИ В СТИЛЕ VS CODE (ВКЛЮЧАЯ CTRL+SHIFT+B И F5) ===

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If intelliPopup IsNot Nothing AndAlso intelliPopup.Visible Then
            Select Case keyData
                Case Keys.Down
                    intelliPopup.MoveSelection(1)
                    Return True
                Case Keys.Up
                    intelliPopup.MoveSelection(-1)
                    Return True
                Case Keys.Tab, Keys.Enter
                    intelliPopup.CommitSelection()
                    Return True
                Case Keys.Escape
                    intelliPopup.HidePopup()
                    Return True
            End Select
        End If

        Select Case keyData
            Case Keys.Control Or Keys.Shift Or Keys.B
                CompileCurrentTab(False)
                Return True

            Case Keys.F5
                CompileCurrentTab(True)
                Return True

            Case Keys.F12
                GoToDefinitionAtCaret()
                Return True

            Case Keys.Control Or Keys.Space
                Dim data = GetActiveTabData()
                If data IsNot Nothing Then UpdateIntelliSenseForEditor(data.Editor, True)
                Return True

            Case Keys.Control Or Keys.N
                CreateNewTab()
                Return True

            Case Keys.Control Or Keys.O
                btnMenuOpen.PerformClick()
                Return True

            Case Keys.Control Or Keys.S
                btnMenuSave.PerformClick()
                Return True

            Case Keys.Control Or Keys.F
                ShowFindReplacePanel(False)
                Return True

            Case Keys.Control Or Keys.H
                ShowFindReplacePanel(True)
                Return True

            Case Keys.Control Or Keys.W
                If activeTab IsNot Nothing Then CloseTab(activeTab)
                Return True

            Case Keys.Control Or Keys.Tab
                SwitchToNextTab()
                Return True

            Case Keys.Escape
                If panelFindReplace.Visible Then
                    panelFindReplace.Visible = False
                    Return True
                End If
                If panelSettings.Visible Then
                    panelSettings.Visible = False
                    Return True
                End If
        End Select

        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Private Sub GoToDefinitionAtCaret()
        Dim data = GetActiveTabData()
        If data Is Nothing OrElse data.Editor Is Nothing Then Exit Sub

        Dim targetLine As Integer = RoslynEngine.FindDefinitionLine(data.Editor.Text, data.Editor.SelectionStart)
        If targetLine >= 0 AndAlso targetLine < data.Editor.Lines.Length Then
            Dim charIdx As Integer = data.Editor.GetFirstCharIndexFromLine(targetLine)
            data.Editor.Select(charIdx, 0)
            data.Editor.ScrollToCaret()
            data.Editor.Focus()
        End If
    End Sub

    Private Sub SwitchToNextTab()
        Dim tabs = tabsStripContainer.Controls.OfType(Of Panel)().ToList()
        If tabs.Count <= 1 OrElse activeTab Is Nothing Then Exit Sub

        Dim nextIdx As Integer = (tabs.IndexOf(activeTab) + 1) Mod tabs.Count
        SelectTab(tabs(nextIdx))
    End Sub

    ' === ОБНОВЛЕНИЕ СТРОКИ СОСТОЯНИЯ ===

    Private Function GetActiveTabData() As TabData
        If activeTab Is Nothing Then Return Nothing
        Return TryCast(activeTab.Tag, TabData)
    End Function

    Private Sub UpdateStatusBar()
        Dim data As TabData = GetActiveTabData()
        If data Is Nothing OrElse data.Editor Is Nothing Then Exit Sub

        Dim ed As RichTextBox = data.Editor
        Dim charIndex As Integer = ed.SelectionStart
        Dim lineIndex As Integer = ed.GetLineFromCharIndex(charIndex)
        Dim firstCharOfLine As Integer = ed.GetFirstCharIndexFromLine(lineIndex)
        Dim colIndex As Integer = charIndex - firstCharOfLine

        lblStatusCursor.Text = $"Стр: {lineIndex + 1}, Стлб: {colIndex + 1}"
        lblStatusEncoding.Text = data.EncodingName

        Dim mbSize As Double = data.AllocatedBytes / 1048576.0
        lblStatusMemory.Text = $"Буфер: {mbSize:F2} МБ"
    End Sub

    ' === ЛОГИКА РАССТАНОВКИ ВКЛАДОК И ГОРИЗОНТАЛЬНОГО СКРОЛЛБАРА ===

    Private Sub RelayoutTabs()
        If tabsStripContainer Is Nothing Then Exit Sub

        Dim currentX As Integer = 0
        For Each tab As Panel In tabsStripContainer.Controls.OfType(Of Panel)()
            tab.Location = New Point(currentX, 0)
            currentX += tab.Width + 1
        Next

        tabsStripContainer.Width = Math.Max(0, currentX)
        UpdateTabScrollbar()
    End Sub

    Private Sub UpdateTabScrollbar()
        If tabScrollbar Is Nothing OrElse tabsStripContainer Is Nothing OrElse PanelTabs Is Nothing Then Exit Sub

        Dim contentWidth As Integer = tabsStripContainer.Width
        Dim viewportWidth As Integer = PanelTabs.Width

        If contentWidth > viewportWidth Then
            tabScrollbar.Visible = True
            tabScrollbar.BringToFront()
            tabScrollbar.UpdateMetrics(viewportWidth, contentWidth)
            OnTabScrollChanged(tabScrollbar.ScrollRatio)
        Else
            tabScrollbar.Visible = False
            tabScrollbar.ScrollRatio = 0.0
            tabsStripContainer.Left = 0
        End If
    End Sub

    Private Sub OnTabScrollChanged(ratio As Double)
        If tabsStripContainer Is Nothing OrElse PanelTabs Is Nothing Then Exit Sub

        Dim contentWidth As Integer = tabsStripContainer.Width
        Dim viewportWidth As Integer = PanelTabs.Width

        If contentWidth > viewportWidth Then
            Dim maxOffset As Integer = contentWidth - viewportWidth
            Dim offset As Integer = CInt(Math.Round(ratio * maxOffset))
            tabsStripContainer.Left = -offset
        Else
            tabsStripContainer.Left = 0
        End If
    End Sub

    Private Sub OnPanelTabsMouseWheel(sender As Object, e As MouseEventArgs)
        If tabScrollbar Is Nothing OrElse Not tabScrollbar.Visible Then Exit Sub

        Dim deltaStep As Double = If(e.Delta > 0, -0.15, 0.15)
        tabScrollbar.ScrollRatio = Math.Max(0.0, Math.Min(1.0, tabScrollbar.ScrollRatio + deltaStep))
        OnTabScrollChanged(tabScrollbar.ScrollRatio)
    End Sub

    ' === СИСТЕМА ВКЛАДОК ===

    Private Sub CreateNewTab(Optional title As String = "", Optional filePath As String = "", Optional content As String = "")
        tabCounter += 1
        If String.IsNullOrEmpty(title) Then title = $"Untitled {tabCounter}"

        Dim bgEditor = If(isDarkTheme, Color.FromArgb(30, 30, 30), Color.FromArgb(255, 255, 255))
        Dim fgEditor = If(isDarkTheme, Color.FromArgb(212, 212, 212), Color.FromArgb(30, 30, 30))

        Dim hostContainer As New Panel() With {
            .Dock = DockStyle.Fill,
            .BackColor = bgEditor
        }

        Dim editor As New VisualStudioEditor() With {
            .Dock = DockStyle.Fill,
            .BackColor = bgEditor,
            .ForeColor = fgEditor,
            .BorderStyle = BorderStyle.None,
            .Font = New Font(currentFontFamily, currentFontSize, FontStyle.Regular),
            .WordWrap = currentWordWrap,
            .ScrollBars = RichTextBoxScrollBars.None,
            .AllowDrop = True,
            .isDarkTheme = isDarkTheme
        }

        Dim gutter As New LineNumberGutter(editor) With {
            .Dock = DockStyle.Left,
            .Width = 52,
            .BackColor = bgEditor
        }

        Dim minimap As New CodeMinimap(editor, gutter) With {
            .Dock = DockStyle.Right,
            .Width = 68,
            .BackColor = bgEditor,
            .IsDark = isDarkTheme
        }

        Dim vScrollbar As New ThinEditorVScrollbar(editor, gutter, minimap) With {
            .Dock = DockStyle.Right,
            .Width = 8,
            .BackColor = bgEditor
        }

        hostContainer.Controls.Add(editor)
        hostContainer.Controls.Add(minimap)
        hostContainer.Controls.Add(vScrollbar)
        hostContainer.Controls.Add(gutter)
        PanelContent.Controls.Add(hostContainer)

        editor.Text = content

        AddHandler editor.DragEnter, AddressOf OnFileDragEnter
        AddHandler editor.DragDrop, AddressOf OnFileDragDrop
        AddHandler editor.KeyDown, AddressOf OnEditorKeyDown
        AddHandler editor.KeyPress, AddressOf OnEditorKeyPress

        AddHandler editor.MouseMove, Sub(s, meArgs)
                                         If panelQuickInfo Is Nothing OrElse hoverTimer Is Nothing Then Exit Sub
                                         Dim idx As Integer = editor.GetCharIndexFromPosition(meArgs.Location)
                                         If idx <> lastHoverCharIndex Then
                                             lastHoverCharIndex = idx
                                             hoverEditor = editor
                                             panelQuickInfo.Visible = False
                                             hoverTimer.Stop()
                                             hoverTimer.Start()
                                         End If
                                     End Sub

        AddHandler editor.MouseLeave, Sub()
                                          If hoverTimer IsNot Nothing Then hoverTimer.Stop()
                                          lastHoverCharIndex = -1
                                          If panelQuickInfo IsNot Nothing Then panelQuickInfo.Visible = False
                                      End Sub

        Dim data As New TabData(editor, hostContainer, vScrollbar, minimap, 1048576) With {
            .FilePath = filePath,
            .IsModified = False
        }

        ApplySyntaxHighlighting(data)

        AddHandler editor.TextChanged, Sub()
                                           If data.IsHighlighting Then Exit Sub
                                           If Not data.IsModified Then
                                               data.IsModified = True
                                               UpdateTabTitleVisual(activeTab)
                                           End If
                                           data.LastModifiedAt = DateTime.Now
                                           ApplySyntaxHighlighting(data)
                                           UpdateIntelliSenseForEditor(editor, False)
                                           gutter.Invalidate()
                                           vScrollbar.SyncWithEditor()
                                           minimap.Invalidate()
                                           UpdateStatusBar()
                                       End Sub

        AddHandler editor.SelectionChanged, Sub()
                                                If data.IsHighlighting Then Exit Sub
                                                editor.Invalidate()
                                                gutter.Invalidate()
                                                vScrollbar.SyncWithEditor()
                                                minimap.Invalidate()
                                                UpdateStatusBar()
                                            End Sub

        AddHandler editor.MouseDown, Sub()
                                         If intelliPopup IsNot Nothing Then intelliPopup.HidePopup()
                                         If isMenuExpanded Then
                                             isMenuExpanded = False
                                             MenuTimer.Start()
                                         End If
                                     End Sub

        Dim tabPanel As New Panel() With {
            .Size = New Size(155, 32),
            .BackColor = If(isDarkTheme, Color.FromArgb(45, 45, 48), Color.FromArgb(225, 225, 230)),
            .Cursor = Cursors.Hand,
            .Tag = data
        }

        Dim topAccentBar As New Panel() With {
            .Name = "TopAccent",
            .Dock = DockStyle.Top,
            .Height = 2,
            .BackColor = Color.FromArgb(0, 122, 204),
            .Visible = False
        }

        Dim lblTabTitle As New Label() With {
            .Text = title,
            .ForeColor = If(isDarkTheme, Color.Silver, Color.DimGray),
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
            .Location = New Point(10, 2),
            .Size = New Size(115, 29),
            .TextAlign = ContentAlignment.MiddleLeft,
            .AutoEllipsis = True,
            .Cursor = Cursors.Hand
        }

        Dim btnTabClose As New Button() With {
            .Text = "×",
            .ForeColor = If(isDarkTheme, Color.Silver, Color.DimGray),
            .FlatStyle = FlatStyle.Flat,
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
            .Size = New Size(24, 22),
            .Location = New Point(127, 5),
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnTabClose.FlatAppearance.BorderSize = 0
        btnTabClose.FlatAppearance.MouseOverBackColor = Color.FromArgb(70, 70, 75)

        AddHandler tabPanel.Click, Sub() SelectTab(tabPanel)
        AddHandler lblTabTitle.Click, Sub() SelectTab(tabPanel)
        AddHandler btnTabClose.Click, Sub() CloseTab(tabPanel)

        AddHandler tabPanel.MouseWheel, AddressOf OnPanelTabsMouseWheel
        AddHandler lblTabTitle.MouseWheel, AddressOf OnPanelTabsMouseWheel

        tabPanel.Controls.Add(topAccentBar)
        tabPanel.Controls.Add(lblTabTitle)
        tabPanel.Controls.Add(btnTabClose)

        tabsStripContainer.Controls.Add(tabPanel)
        RelayoutTabs()
        SelectTab(tabPanel)
        vScrollbar.SyncWithEditor()
        minimap.Invalidate()

        If tabScrollbar.Visible Then
            tabScrollbar.ScrollRatio = 1.0
            OnTabScrollChanged(1.0)
        End If
    End Sub

    Private Sub UpdateTabTitleVisual(tab As Panel)
        If tab Is Nothing Then Exit Sub
        Dim data As TabData = TryCast(tab.Tag, TabData)
        Dim lbl As Label = tab.Controls.OfType(Of Label)().FirstOrDefault()
        If data Is Nothing OrElse lbl Is Nothing Then Exit Sub

        Dim baseName As String = If(String.IsNullOrEmpty(data.FilePath), lbl.Text.TrimEnd("*"c, " "c), Path.GetFileName(data.FilePath))
        lbl.Text = If(data.IsModified, baseName & " *", baseName)
    End Sub

    Private Sub SelectTab(tab As Panel)
        If tab Is Nothing Then Exit Sub
        If intelliPopup IsNot Nothing Then intelliPopup.HidePopup()

        Dim inactiveBg = If(isDarkTheme, Color.FromArgb(45, 45, 48), Color.FromArgb(225, 225, 230))
        Dim inactiveFg = If(isDarkTheme, Color.Silver, Color.DimGray)
        Dim activeBg = If(isDarkTheme, Color.FromArgb(30, 30, 30), Color.FromArgb(255, 255, 255))
        Dim activeFg = If(isDarkTheme, Color.White, Color.Black)

        For Each item As Panel In tabsStripContainer.Controls.OfType(Of Panel)()
            item.BackColor = inactiveBg
            Dim accent = item.Controls("TopAccent")
            If accent IsNot Nothing Then accent.Visible = False
            For Each lbl As Label In item.Controls.OfType(Of Label)()
                lbl.ForeColor = inactiveFg
            Next
        Next

        activeTab = tab
        activeTab.BackColor = activeBg
        Dim activeAccent = activeTab.Controls("TopAccent")
        If activeAccent IsNot Nothing Then activeAccent.Visible = True

        For Each lbl As Label In activeTab.Controls.OfType(Of Label)()
            lbl.ForeColor = activeFg
        Next

        Dim data As TabData = TryCast(activeTab.Tag, TabData)
        If data IsNot Nothing AndAlso data.HostContainer IsNot Nothing Then
            data.HostContainer.BringToFront()
            If panelBottomDock IsNot Nothing AndAlso panelBottomDock.Visible Then
                panelBottomDock.SendToBack()
                data.HostContainer.BringToFront()
            End If
            If panelFindReplace.Visible Then panelFindReplace.BringToFront()
            If panelSettings.Visible Then panelSettings.BringToFront()
            data.Editor.Focus()
        End If

        UpdateStatusBar()
    End Sub

    Private Sub CloseTab(tab As Panel)
        If Not ConfirmSaveBeforeClose(tab) Then Exit Sub
        If intelliPopup IsNot Nothing Then intelliPopup.HidePopup()

        Dim data As TabData = TryCast(tab.Tag, TabData)
        Dim remainingBefore = tabsStripContainer.Controls.OfType(Of Panel)().ToList()
        Dim index As Integer = remainingBefore.IndexOf(tab)

        tab.Tag = Nothing
        tabsStripContainer.Controls.Remove(tab)
        tab.Dispose()

        If data IsNot Nothing AndAlso data.HostContainer IsNot Nothing Then
            PanelContent.Controls.Remove(data.HostContainer)
            data.HostContainer.Dispose()
            data.UndoSnapshots.Clear()
        End If

        GC.Collect()

        Dim remainingTabs = tabsStripContainer.Controls.OfType(Of Panel)().ToList()
        If remainingTabs.Count = 0 Then
            tabCounter = 0
            RelayoutTabs()
            CreateNewTab()
        Else
            RelayoutTabs()
            If tab Is activeTab Then
                Dim nextIndex As Integer = Math.Max(0, Math.Min(index, remainingTabs.Count - 1))
                SelectTab(remainingTabs(nextIndex))
            End If
        End If
    End Sub

    ' === ОТКРЫТИЕ И СОХРАНЕНИЕ ФАЙЛОВ ===

    Private Sub btnMenuOpen_Click(sender As Object, e As EventArgs) Handles btnMenuOpen.Click
        Using ofd As New OpenFileDialog()
            ofd.Title = "Открыть текстовый файл"
            ofd.Filter = "Текстовые файлы (*.txt;*.vb;*.cs;*.json;*.xml;*.md;*.log)|*.txt;*.vb;*.cs;*.json;*.xml;*.md;*.log|Все файлы (*.*)|*.*"
            If ofd.ShowDialog() = DialogResult.OK Then
                Dim fileText As String = File.ReadAllText(ofd.FileName, Encoding.UTF8)
                CreateNewTab(Path.GetFileName(ofd.FileName), ofd.FileName, fileText)
            End If
        End Using
    End Sub

    Private Function SaveTabDocument(tab As Panel) As Boolean
        If tab Is Nothing Then Return False
        Dim data As TabData = TryCast(tab.Tag, TabData)
        If data Is Nothing OrElse data.Editor Is Nothing Then Return False

        If String.IsNullOrEmpty(data.FilePath) Then
            Using sfd As New SaveFileDialog()
                sfd.Title = "Сохранить файл"
                sfd.Filter = "Файл Visual Basic (*.vb)|*.vb|Текстовый файл (*.txt)|*.txt|Все файлы (*.*)|*.*"
                Dim lbl As Label = tab.Controls.OfType(Of Label)().FirstOrDefault()
                If lbl IsNot Nothing Then sfd.FileName = lbl.Text.TrimEnd("*"c, " "c)

                If sfd.ShowDialog() = DialogResult.OK Then
                    data.FilePath = sfd.FileName
                Else
                    Return False
                End If
            End Using
        End If

        File.WriteAllText(data.FilePath, data.Editor.Text, Encoding.UTF8)
        data.IsModified = False
        data.LastModifiedAt = DateTime.Now
        UpdateTabTitleVisual(tab)
        UpdateStatusBar()
        Return True
    End Function

    Private Sub btnMenuSave_Click(sender As Object, e As EventArgs) Handles btnMenuSave.Click
        If activeTab IsNot Nothing Then
            SaveTabDocument(activeTab)
        End If
    End Sub

    Private Sub btnNewTab_Click(sender As Object, e As EventArgs) Handles btnNewTab.Click
        CreateNewTab()
    End Sub

    Private Sub btnMenuItem1_Click(sender As Object, e As EventArgs) Handles btnMenuItem1.Click
        CreateNewTab()
    End Sub

    ' === ПЕРЕТАСКИВАНИЕ ОКНА И УПРАВЛЕНИЕ ===

    Private Sub PanelTitleBar_MouseDown(sender As Object, e As MouseEventArgs) Handles PanelTitleBar.MouseDown, PanelTabs.MouseDown, picAppIcon.MouseDown
        If e.Button = MouseButtons.Left Then
            ReleaseCapture()
            SendMessage(Me.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0)
        End If
    End Sub

    Private Sub CloseMenuOnItemClick(sender As Object, e As EventArgs)
        isMenuExpanded = False
        MenuTimer.Start()
    End Sub

    Private Sub btnMenu_Click(sender As Object, e As EventArgs) Handles btnMenu.Click
        isMenuExpanded = Not isMenuExpanded
        If isMenuExpanded Then
            AlignMenuBottomLogo()
            PanelMenu.Visible = True
            PanelMenu.BringToFront()
        End If
        MenuTimer.Start()
    End Sub

    Private Sub MenuTimer_Tick(sender As Object, e As EventArgs) Handles MenuTimer.Tick
        If isMenuExpanded Then
            Dim diff As Integer = MENU_MAX_WIDTH - PanelMenu.Width
            If diff > 0 Then
                Dim stepSize As Integer = Math.Max(4, CInt(Math.Ceiling(diff / 3.0)))
                PanelMenu.Width += stepSize
            Else
                PanelMenu.Width = MENU_MAX_WIDTH
                MenuTimer.Stop()
            End If
        Else
            Dim diff As Integer = PanelMenu.Width
            If diff > 0 Then
                Dim stepSize As Integer = Math.Max(4, CInt(Math.Ceiling(diff / 3.0)))
                PanelMenu.Width -= stepSize
            Else
                PanelMenu.Width = 0
                PanelMenu.Visible = False
                MenuTimer.Stop()
            End If
        End If
    End Sub

    Private Sub btnMenuExit_Click(sender As Object, e As EventArgs) Handles btnMenuExit.Click
        Me.Close()
    End Sub

    Private Sub btnMinimize_Click(sender As Object, e As EventArgs) Handles btnMinimize.Click
        Me.WindowState = FormWindowState.Minimized
    End Sub

    Private Sub btnMaximize_Click(sender As Object, e As EventArgs) Handles btnMaximize.Click
        If Me.WindowState = FormWindowState.Normal Then
            Me.MaximizedBounds = Screen.FromHandle(Me.Handle).WorkingArea
            Me.WindowState = FormWindowState.Maximized
            btnMaximize.Text = "❐"
        Else
            Me.WindowState = FormWindowState.Normal
            btnMaximize.Text = "▢"
        End If
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Me.Close()
    End Sub
End Class

' === ВЫПАДАЮЩИЙ СПИСОК INTELLISENSE В СТИЛЕ VS CODE ===

Public Class IntelliSensePopup
    Inherits Panel

    Private ReadOnly _listBox As ListBox
    Private _targetEditor As RichTextBox
    Private _wordStart As Integer
    Private _prefixLength As Integer
    Private _isDark As Boolean = True

    Public Sub New()
        Me.Size = New Size(220, 165)
        Me.Visible = False
        Me.BackColor = Color.FromArgb(37, 37, 38)
        Me.Padding = New Padding(1)

        _listBox = New ListBox() With {
            .Dock = DockStyle.Fill,
            .BorderStyle = BorderStyle.None,
            .BackColor = Color.FromArgb(37, 37, 38),
            .ForeColor = Color.Gainsboro,
            .Font = New Font("Consolas", 10.0F, FontStyle.Regular),
            .DrawMode = DrawMode.OwnerDrawFixed,
            .ItemHeight = 22
        }

        AddHandler _listBox.DrawItem, AddressOf OnDrawItem
        AddHandler _listBox.DoubleClick, Sub() CommitSelection()
        AddHandler _listBox.Click, Sub()
                                       If _targetEditor IsNot Nothing Then _targetEditor.Focus()
                                   End Sub

        Me.Controls.Add(_listBox)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        Dim borderColor = If(_isDark, Color.FromArgb(69, 69, 74), Color.FromArgb(200, 200, 205))
        Using pen As New Pen(borderColor, 1)
            e.Graphics.DrawRectangle(pen, 0, 0, Me.Width - 1, Me.Height - 1)
        End Using
    End Sub

    Private Sub OnDrawItem(sender As Object, e As DrawItemEventArgs)
        If e.Index < 0 OrElse e.Index >= _listBox.Items.Count Then Exit Sub

        Dim isSelected As Boolean = (e.State And DrawItemState.Selected) = DrawItemState.Selected
        Dim bgColor As Color
        If isSelected Then
            bgColor = Color.FromArgb(4, 57, 94)
        Else
            bgColor = If(_isDark, Color.FromArgb(37, 37, 38), Color.FromArgb(243, 243, 243))
        End If

        Using bgBrush As New SolidBrush(bgColor)
            e.Graphics.FillRectangle(bgBrush, e.Bounds)
        End Using

        Using iconBrush As New SolidBrush(Color.FromArgb(117, 190, 255)),
              iconFont As New Font("Segoe UI Symbol", 8.5F)
            e.Graphics.DrawString("❖", iconFont, iconBrush, e.Bounds.X + 4, e.Bounds.Y + 3)
        End Using

        Dim textColor = If(isSelected, Color.White, If(_isDark, Color.Gainsboro, Color.Black))
        Dim itemText As String = _listBox.Items(e.Index).ToString()
        Using txtBrush As New SolidBrush(textColor)
            e.Graphics.DrawString(itemText, _listBox.Font, txtBrush, e.Bounds.X + 22, e.Bounds.Y + 2)
        End Using
    End Sub

    Public Sub ShowSuggestions(editor As RichTextBox, wordStart As Integer, prefixLen As Integer, items As List(Of String), location As Point, isDark As Boolean)
        _targetEditor = editor
        _wordStart = wordStart
        _prefixLength = prefixLen
        _isDark = isDark

        Me.BackColor = If(isDark, Color.FromArgb(37, 37, 38), Color.FromArgb(243, 243, 243))
        _listBox.BackColor = Me.BackColor

        _listBox.BeginUpdate()
        _listBox.Items.Clear()
        For Each item In items
            _listBox.Items.Add(item)
        Next
        _listBox.EndUpdate()

        If _listBox.Items.Count > 0 Then
            _listBox.SelectedIndex = 0
            Me.Height = Math.Min(180, (_listBox.Items.Count * _listBox.ItemHeight) + 4)
            Me.Location = location
            Me.Visible = True
            Me.BringToFront()
        Else
            HidePopup()
        End If
    End Sub

    Public Sub MoveSelection(delta As Integer)
        If _listBox.Items.Count = 0 Then Exit Sub
        Dim nextIdx As Integer = Math.Max(0, Math.Min(_listBox.Items.Count - 1, _listBox.SelectedIndex + delta))
        _listBox.SelectedIndex = nextIdx
    End Sub

    Public Sub CommitSelection()
        If Not Me.Visible OrElse _targetEditor Is Nothing OrElse _listBox.SelectedItem Is Nothing Then Exit Sub

        Dim chosenWord As String = _listBox.SelectedItem.ToString()
        HidePopup()

        _targetEditor.Select(_wordStart, _prefixLength)
        _targetEditor.SelectedText = chosenWord
        _targetEditor.Focus()
    End Sub

    Public Sub HidePopup()
        Me.Visible = False
    End Sub
End Class

' === МИНИ-КАРТА КОДА СПРАВА В СТИЛЕ VS CODE ===

Public Class CodeMinimap
    Inherits Control

    <DllImport("user32.dll")>
    Private Shared Function SendMessage(hWnd As IntPtr, Msg As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr
    End Function

    Private Const EM_GETFIRSTVISIBLELINE As Integer = &HCE
    Private Const EM_LINESCROLL As Integer = &HB6

    Private ReadOnly _editor As RichTextBox
    Private ReadOnly _gutter As Control
    Private _isDragging As Boolean = False

    Public Property IsDark As Boolean = True

    Public Sub New(editor As RichTextBox, gutter As Control)
        _editor = editor
        _gutter = gutter
        Me.SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer, True)
        Me.BackColor = Color.FromArgb(30, 30, 30)
        Me.Cursor = Cursors.Hand

        AddHandler _editor.Resize, Sub() Me.Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)

        Dim borderColor = If(IsDark, Color.FromArgb(45, 45, 48), Color.FromArgb(220, 220, 225))
        Using borderPen As New Pen(borderColor, 1)
            e.Graphics.DrawLine(borderPen, 0, 0, 0, Me.Height)
        End Using

        Dim lines As String() = _editor.Lines
        Dim totalLines As Integer = Math.Max(1, lines.Length)
        Dim lineHeight As Integer = Math.Max(14, _editor.Font.Height)
        Dim visibleLines As Integer = Math.Max(1, _editor.ClientSize.Height \ lineHeight)

        Dim stepY As Double = Math.Min(3.0, CDbl(Me.Height - 8) / CDbl(Math.Max(totalLines, visibleLines)))
        Dim codeColor = If(IsDark, Color.FromArgb(110, 110, 120), Color.FromArgb(150, 150, 160))

        Using codeBrush As New SolidBrush(codeColor)
            For i As Integer = 0 To lines.Length - 1
                Dim lineText As String = lines(i)
                If lineText.Length > 0 Then
                    Dim trimmedLen As Integer = lineText.TrimStart().Length
                    Dim indent As Integer = lineText.Length - trimmedLen
                    Dim xStart As Integer = 6 + Math.Min(25, indent \ 2)
                    Dim barWidth As Integer = Math.Max(2, Math.Min(Me.Width - xStart - 4, trimmedLen \ 2))
                    Dim yPos As Integer = 4 + CInt(Math.Round(i * stepY))
                    e.Graphics.FillRectangle(codeBrush, xStart, yPos, barWidth, Math.Max(1, CInt(Math.Floor(stepY * 0.65))))
                End If
            Next
        End Using

        Dim firstVisible As Integer = SendMessage(_editor.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero).ToInt32()
        Dim sliderTop As Integer = 4 + CInt(Math.Round(firstVisible * stepY))
        Dim sliderHeight As Integer = Math.Max(16, CInt(Math.Round(Math.Min(totalLines, visibleLines) * stepY)))

        Dim sliderFill = If(IsDark, Color.FromArgb(35, 255, 255, 255), Color.FromArgb(30, 0, 122, 204))
        Using sliderBrush As New SolidBrush(sliderFill)
            e.Graphics.FillRectangle(sliderBrush, 1, sliderTop, Me.Width - 1, sliderHeight)
        End Using
    End Sub

    Private Sub ScrollToMouseY(mouseY As Integer)
        Dim linesCount As Integer = Math.Max(1, _editor.Lines.Length)
        Dim lineHeight As Integer = Math.Max(14, _editor.Font.Height)
        Dim visibleLines As Integer = Math.Max(1, _editor.ClientSize.Height \ lineHeight)
        Dim stepY As Double = Math.Min(3.0, CDbl(Me.Height - 8) / CDbl(Math.Max(linesCount, visibleLines)))

        Dim targetLine As Integer = CInt(Math.Round((mouseY - 4) / Math.Max(0.1, stepY))) - (visibleLines \ 2)
        targetLine = Math.Max(0, Math.Min(Math.Max(0, linesCount - visibleLines), targetLine))

        Dim currentFirst As Integer = SendMessage(_editor.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero).ToInt32()
        Dim delta As Integer = targetLine - currentFirst
        If delta <> 0 Then
            SendMessage(_editor.Handle, EM_LINESCROLL, IntPtr.Zero, CType(delta, IntPtr))
            If _gutter IsNot Nothing Then _gutter.Invalidate()
            Me.Invalidate()
        End If
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        If e.Button = MouseButtons.Left Then
            _isDragging = True
            ScrollToMouseY(e.Y)
        End If
    End Sub

    Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
        MyBase.OnMouseMove(e)
        If _isDragging Then
            ScrollToMouseY(e.Y)
        End If
    End Sub

    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        MyBase.OnMouseUp(e)
        _isDragging = False
    End Sub
End Class

' === СВОЙ ТОНКИЙ ВЕРТИКАЛЬНЫЙ СКРОЛЛБАР ДЛЯ РЕДАКТОРА ===

Public Class ThinEditorVScrollbar
    Inherits Control

    <DllImport("user32.dll")>
    Private Shared Function SendMessage(hWnd As IntPtr, Msg As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr
    End Function

    Private Const EM_GETFIRSTVISIBLELINE As Integer = &HCE
    Private Const EM_LINESCROLL As Integer = &HB6

    Private ReadOnly _editor As RichTextBox
    Private ReadOnly _gutter As Control
    Private ReadOnly _minimap As Control

    Private _scrollRatio As Double = 0.0
    Private _thumbHeight As Integer = 40
    Private _isDragging As Boolean = False
    Private _dragStartY As Integer = 0
    Private _dragStartRatio As Double = 0.0
    Private _isHovered As Boolean = False
    Private _hasOverflow As Boolean = False

    Public Sub New(editor As RichTextBox, gutter As Control, minimap As Control)
        _editor = editor
        _gutter = gutter
        _minimap = minimap
        Me.SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer, True)
        Me.BackColor = Color.FromArgb(30, 30, 30)
        Me.Cursor = Cursors.Hand

        AddHandler _editor.Resize, Sub() SyncWithEditor()
        AddHandler _editor.MouseWheel, AddressOf OnEditorMouseWheel
    End Sub

    Private Sub OnEditorMouseWheel(sender As Object, e As MouseEventArgs)
        Dim linesDelta As Integer = If(e.Delta > 0, -3, 3)
        SendMessage(_editor.Handle, EM_LINESCROLL, IntPtr.Zero, CType(linesDelta, IntPtr))
        SyncWithEditor()
        If _gutter IsNot Nothing Then _gutter.Invalidate()
        If _minimap IsNot Nothing Then _minimap.Invalidate()
    End Sub

    Public Sub SyncWithEditor()
        If _editor Is Nothing OrElse _editor.IsDisposed Then Exit Sub

        Dim totalLines As Integer = Math.Max(1, _editor.Lines.Length)
        Dim lineHeight As Integer = Math.Max(14, _editor.Font.Height)
        Dim visibleLines As Integer = Math.Max(1, _editor.ClientSize.Height \ lineHeight)

        If totalLines <= visibleLines Then
            _hasOverflow = False
            _scrollRatio = 0.0
        Else
            _hasOverflow = True
            Dim ratio As Double = CDbl(visibleLines) / CDbl(totalLines)
            _thumbHeight = Math.Max(28, CInt(Math.Round(Me.Height * ratio)))

            Dim firstVisible As Integer = SendMessage(_editor.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero).ToInt32()
            Dim maxFirstLine As Integer = Math.Max(1, totalLines - visibleLines)
            _scrollRatio = Math.Max(0.0, Math.Min(1.0, CDbl(firstVisible) / CDbl(maxFirstLine)))
        End If

        Me.Invalidate()
    End Sub

    Private Sub ScrollEditorToRatio(targetRatio As Double)
        _scrollRatio = Math.Max(0.0, Math.Min(1.0, targetRatio))

        Dim totalLines As Integer = Math.Max(1, _editor.Lines.Length)
        Dim lineHeight As Integer = Math.Max(14, _editor.Font.Height)
        Dim visibleLines As Integer = Math.Max(1, _editor.ClientSize.Height \ lineHeight)
        Dim maxFirstLine As Integer = Math.Max(1, totalLines - visibleLines)

        Dim targetFirstLine As Integer = CInt(Math.Round(_scrollRatio * maxFirstLine))
        Dim currentFirstLine As Integer = SendMessage(_editor.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero).ToInt32()
        Dim deltaLines As Integer = targetFirstLine - currentFirstLine

        If deltaLines <> 0 Then
            SendMessage(_editor.Handle, EM_LINESCROLL, IntPtr.Zero, CType(deltaLines, IntPtr))
            If _gutter IsNot Nothing Then _gutter.Invalidate()
            If _minimap IsNot Nothing Then _minimap.Invalidate()
        End If

        Me.Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        If Not _hasOverflow Then Exit Sub

        Dim trackMax As Integer = Math.Max(1, Me.Height - _thumbHeight)
        Dim thumbY As Integer = CInt(Math.Round(_scrollRatio * trackMax))

        Dim thumbColor As Color = If(_isDragging OrElse _isHovered, Color.FromArgb(130, 130, 140), Color.FromArgb(75, 75, 82))
        Using brush As New SolidBrush(thumbColor)
            e.Graphics.FillRectangle(brush, 1, thumbY, Me.Width - 2, _thumbHeight)
        End Using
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

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        If e.Button = MouseButtons.Left AndAlso _hasOverflow Then
            _isDragging = True
            _dragStartY = e.Y
            _dragStartRatio = _scrollRatio

            Dim trackMax As Integer = Math.Max(1, Me.Height - _thumbHeight)
            Dim thumbY As Integer = CInt(Math.Round(_scrollRatio * trackMax))
            If e.Y < thumbY OrElse e.Y > thumbY + _thumbHeight Then
                Dim targetY As Integer = Math.Max(0, Math.Min(trackMax, e.Y - (_thumbHeight \ 2)))
                ScrollEditorToRatio(CDbl(targetY) / CDbl(trackMax))
                _dragStartRatio = _scrollRatio
            End If
        End If
    End Sub

    Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
        MyBase.OnMouseMove(e)
        If _isDragging AndAlso _hasOverflow Then
            Dim trackMax As Integer = Math.Max(1, Me.Height - _thumbHeight)
            Dim deltaY As Integer = e.Y - _dragStartY
            Dim deltaRatio As Double = CDbl(deltaY) / CDbl(trackMax)
            ScrollEditorToRatio(_dragStartRatio + deltaRatio)
        End If
    End Sub

    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        MyBase.OnMouseUp(e)
        _isDragging = False
        Me.Invalidate()
    End Sub
End Class

' === ПАНЕЛЬ НУМЕРАЦИИ СТРОК (GUTTER В СТИЛЕ VS CODE) ===

Public Class LineNumberGutter
    Inherits Control

    Private ReadOnly _editor As RichTextBox

    Public Sub New(editor As RichTextBox)
        _editor = editor
        Me.SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer, True)
        Me.BackColor = Color.FromArgb(30, 30, 30)
        Me.Font = _editor.Font

        AddHandler _editor.VScroll, Sub() Me.Invalidate()
        AddHandler _editor.Resize, Sub() Me.Invalidate()
        AddHandler _editor.FontChanged, Sub()
                                            Me.Font = _editor.Font
                                            Me.Invalidate()
                                        End Sub
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)

        Using borderPen As New Pen(Color.FromArgb(45, 45, 48), 1)
            e.Graphics.DrawLine(borderPen, Me.Width - 1, 0, Me.Width - 1, Me.Height)
        End Using

        Dim firstIndex As Integer = _editor.GetCharIndexFromPosition(New Point(0, 0))
        Dim firstLine As Integer = _editor.GetLineFromCharIndex(firstIndex)

        Dim lastIndex As Integer = _editor.GetCharIndexFromPosition(New Point(0, _editor.ClientSize.Height))
        Dim lastLine As Integer = _editor.GetLineFromCharIndex(lastIndex) + 1

        Dim activeLine As Integer = _editor.GetLineFromCharIndex(_editor.SelectionStart)
        Dim totalLines As Integer = Math.Max(1, _editor.Lines.Length)

        Using normalBrush As New SolidBrush(Color.FromArgb(133, 133, 133)),
              activeBrush As New SolidBrush(Color.FromArgb(198, 198, 198)),
              sf As New StringFormat() With {.Alignment = StringAlignment.Far}

            For i As Integer = firstLine To Math.Max(0, Math.Min(lastLine, totalLines - 1))
                Dim charIdx As Integer = _editor.GetFirstCharIndexFromLine(i)
                Dim pos As Point = _editor.GetPositionFromCharIndex(charIdx)
                Dim brushToUse As Brush = If(i = activeLine, activeBrush, normalBrush)

                e.Graphics.DrawString((i + 1).ToString(), Me.Font, brushToUse, New RectangleF(0, pos.Y, Me.Width - 10, 28), sf)
            Next
        End Using
    End Sub
End Class

' === СВОЙ ТОНКИЙ ГОРИЗОНТАЛЬНЫЙ СКРОЛЛБАР ВКЛАДОК ===

Public Class ThinTabScrollbar
    Inherits Control

    Public Event ScrollChanged(ratio As Double)

    Private _scrollRatio As Double = 0.0
    Private _thumbWidth As Integer = 40
    Private _isDragging As Boolean = False
    Private _dragStartX As Integer = 0
    Private _dragStartRatio As Double = 0.0
    Private _isHovered As Boolean = False

    Public Property ScrollRatio As Double
        Get
            Return _scrollRatio
        End Get
        Set(value As Double)
            _scrollRatio = Math.Max(0.0, Math.Min(1.0, value))
            Me.Invalidate()
        End Set
    End Property

    Public Sub New()
        Me.SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer, True)
        Me.BackColor = Color.FromArgb(37, 37, 38)
        Me.Cursor = Cursors.Hand
    End Sub

    Public Sub UpdateMetrics(viewportWidth As Integer, contentWidth As Integer)
        If contentWidth <= 0 Then Exit Sub
        Dim ratio As Double = CDbl(viewportWidth) / CDbl(contentWidth)
        _thumbWidth = Math.Max(28, CInt(Math.Round(Me.Width * ratio)))
        Me.Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        Dim trackMax As Integer = Math.Max(1, Me.Width - _thumbWidth)
        Dim thumbX As Integer = CInt(Math.Round(_scrollRatio * trackMax))

        Dim thumbColor As Color = If(_isDragging OrElse _isHovered, Color.FromArgb(140, 140, 150), Color.FromArgb(90, 90, 98))
        Using brush As New SolidBrush(thumbColor)
            e.Graphics.FillRectangle(brush, thumbX, 0, _thumbWidth, Me.Height)
        End Using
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

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        If e.Button = MouseButtons.Left Then
            _isDragging = True
            _dragStartX = e.X
            _dragStartRatio = _scrollRatio

            Dim trackMax As Integer = Math.Max(1, Me.Width - _thumbWidth)
            Dim thumbX As Integer = CInt(Math.Round(_scrollRatio * trackMax))
            If e.X < thumbX OrElse e.X > thumbX + _thumbWidth Then
                Dim targetX As Integer = Math.Max(0, Math.Min(trackMax, e.X - (_thumbWidth \ 2)))
                ScrollRatio = CDbl(targetX) / CDbl(trackMax)
                _dragStartRatio = _scrollRatio
                RaiseEvent ScrollChanged(_scrollRatio)
            End If
        End If
    End Sub

    Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
        MyBase.OnMouseMove(e)
        If _isDragging Then
            Dim trackMax As Integer = Math.Max(1, Me.Width - _thumbWidth)
            Dim deltaX As Integer = e.X - _dragStartX
            Dim deltaRatio As Double = CDbl(deltaX) / CDbl(trackMax)
            ScrollRatio = _dragStartRatio + deltaRatio
            RaiseEvent ScrollChanged(_scrollRatio)
        End If
    End Sub

    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        MyBase.OnMouseUp(e)
        _isDragging = False
        Me.Invalidate()
    End Sub
End Class

' === КЛАСС ДАННЫХ ВКЛАДКИ (МЕТАДАННЫЕ И БУФЕР ОТ 1 МБ) ===

Public Class TabData
    Public Property HostContainer As Panel
    Public Property Editor As RichTextBox
    Public Property VScrollbar As ThinEditorVScrollbar
    Public Property Minimap As CodeMinimap
    Public Property FilePath As String = String.Empty
    Public Property EncodingName As String = "UTF-8"
    Public Property CreatedAt As DateTime = DateTime.Now
    Public Property LastModifiedAt As DateTime = DateTime.Now
    Public Property IsModified As Boolean = False
    Public Property IsHighlighting As Boolean = False
    Public Property UndoSnapshots As New List(Of String)()

    Private ReadOnly _tabMemoryBuffer As Byte()

    Public Sub New(editorControl As RichTextBox, containerControl As Panel, vScrollControl As ThinEditorVScrollbar, minimapControl As CodeMinimap, Optional minSizeBytes As Integer = 1048576)
        Me.Editor = editorControl
        Me.HostContainer = containerControl
        Me.VScrollbar = vScrollControl
        Me.Minimap = minimapControl
        _tabMemoryBuffer = New Byte(minSizeBytes - 1) {}

        For i As Integer = 0 To _tabMemoryBuffer.Length - 1 Step 4096
            _tabMemoryBuffer(i) = 1
        Next
    End Sub

    Public ReadOnly Property AllocatedBytes As Long
        Get
            Dim textBytes As Long = If(Editor IsNot Nothing, Encoding.UTF8.GetByteCount(Editor.Text), 0)
            Dim historyBytes As Long = UndoSnapshots.Sum(Function(s) CLng(Encoding.UTF8.GetByteCount(s)))
            Dim metaBytes As Long = Encoding.UTF8.GetByteCount(FilePath & EncodingName) + 64
            Return _tabMemoryBuffer.LongLength + textBytes + historyBytes + metaBytes
        End Get
    End Property
End Class