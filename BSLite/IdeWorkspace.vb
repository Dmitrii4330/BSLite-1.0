Imports System.IO
Imports System.Text
Imports System.Xml.Linq

' === 1. ОБОЗРЕВАТЕЛЬ РЕШЕНИЙ (SOLUTION EXPLORER) ===

Public Class SolutionExplorerPanel
    Inherits Panel

    Public Event FileOpenRequested(filePath As String)

    Private ReadOnly _tree As TreeView
    Private ReadOnly _lblTitle As Label
    Private ReadOnly _btnOpenFolder As Button
    Private ReadOnly _btnClose As Button
    Private _currentFolder As String = String.Empty

    Public Sub New()
        Me.Dock = DockStyle.Left
        Me.Width = 220
        Me.BackColor = Color.FromArgb(37, 37, 38)
        Me.Visible = False

        Dim header As New Panel() With {
            .Dock = DockStyle.Top,
            .Height = 30,
            .BackColor = Color.FromArgb(37, 37, 38)
        }

        _lblTitle = New Label() With {
            .Text = "ОБОЗРЕВАТЕЛЬ",
            .Location = New Point(10, 0),
            .Size = New Size(135, 30),
            .ForeColor = Color.Silver,
            .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold),
            .TextAlign = ContentAlignment.MiddleLeft
        }

        _btnOpenFolder = New Button() With {
            .Text = "📂",
            .Location = New Point(156, 2),
            .Size = New Size(28, 26),
            .FlatStyle = FlatStyle.Flat,
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI Symbol", 9.0F),
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        _btnOpenFolder.FlatAppearance.BorderSize = 0
        _btnOpenFolder.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 60, 65)
        AddHandler _btnOpenFolder.Click, AddressOf OnOpenFolderClick

        _btnClose = New Button() With {
            .Text = "✕",
            .Location = New Point(188, 2),
            .Size = New Size(26, 26),
            .FlatStyle = FlatStyle.Flat,
            .ForeColor = Color.Silver,
            .Font = New Font("Segoe UI", 8.5F),
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        _btnClose.FlatAppearance.BorderSize = 0
        _btnClose.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 60, 65)
        AddHandler _btnClose.Click, Sub() Me.Visible = False

        header.Controls.AddRange({_lblTitle, _btnOpenFolder, _btnClose})

        _tree = New TreeView() With {
            .Dock = DockStyle.Fill,
            .BackColor = Color.FromArgb(37, 37, 38),
            .ForeColor = Color.Gainsboro,
            .BorderStyle = BorderStyle.None,
            .Font = New Font("Segoe UI", 9.0F),
            .ShowLines = False,
            .FullRowSelect = True,
            .ItemHeight = 22
        }

        AddHandler _tree.NodeMouseDoubleClick, Sub(s, e)
                                                   Dim pathStr = TryCast(e.Node?.Tag, String)
                                                   If Not String.IsNullOrEmpty(pathStr) AndAlso File.Exists(pathStr) Then
                                                       RaiseEvent FileOpenRequested(pathStr)
                                                   End If
                                               End Sub

        Me.Controls.Add(_tree)
        Me.Controls.Add(header)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        Using pen As New Pen(Color.FromArgb(45, 45, 48), 1)
            e.Graphics.DrawLine(pen, Me.Width - 1, 0, Me.Width - 1, Me.Height)
        End Using
    End Sub

    Private Sub OnOpenFolderClick(sender As Object, e As EventArgs)
        Using fbd As New FolderBrowserDialog()
            fbd.Description = "Выберите папку проекта для Обозревателя решений"
            If fbd.ShowDialog() = DialogResult.OK Then
                LoadFolder(fbd.SelectedPath)
            End If
        End Using
    End Sub

    Public Sub LoadFolder(folderPath As String)
        If Not Directory.Exists(folderPath) Then Exit Sub
        _currentFolder = folderPath
        _lblTitle.Text = Path.GetFileName(folderPath).ToUpper()

        _tree.BeginUpdate()
        _tree.Nodes.Clear()
        Dim rootNode As New TreeNode("📁 " & Path.GetFileName(folderPath)) With {.Tag = folderPath}
        PopulateDirectoryNodes(folderPath, rootNode, 0)
        rootNode.Expand()
        _tree.Nodes.Add(rootNode)
        _tree.EndUpdate()
    End Sub

    Private Sub PopulateDirectoryNodes(dirPath As String, parentNode As TreeNode, depth As Integer)
        If depth > 3 Then Exit Sub
        Try
            For Each subDir In Directory.GetDirectories(dirPath)
                Dim name = Path.GetFileName(subDir)
                If name.StartsWith(".") OrElse name = "bin" OrElse name = "obj" Then Continue For
                Dim dirNode As New TreeNode("📁 " & name) With {.Tag = subDir}
                PopulateDirectoryNodes(subDir, dirNode, depth + 1)
                parentNode.Nodes.Add(dirNode)
            Next

            For Each fileItem In Directory.GetFiles(dirPath)
                Dim fileName = Path.GetFileName(fileItem)
                Dim fileNode As New TreeNode("📄 " & fileName) With {.Tag = fileItem}
                parentNode.Nodes.Add(fileNode)
            Next
        Catch
        End Try
    End Sub

    Public Sub ApplyTheme(isDark As Boolean)
        Dim bg = If(isDark, Color.FromArgb(37, 37, 38), Color.FromArgb(243, 243, 243))
        Dim fg = If(isDark, Color.Gainsboro, Color.FromArgb(30, 30, 30))
        Me.BackColor = bg
        _tree.BackColor = bg
        _tree.ForeColor = fg
        _lblTitle.ForeColor = If(isDark, Color.Silver, Color.DimGray)
    End Sub
End Class

' === 2. АВТОСОХРАНЕНИЕ И ВОССТАНОВЛЕНИЕ СЕССИИ ===

Public Class SavedTabEntry
    Public Property Title As String
    Public Property FilePath As String
    Public Property Content As String
    Public Property IsModified As Boolean
End Class

Public Module SessionManager

    Private ReadOnly SessionFolder As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BSLite")
    Private ReadOnly SessionFile As String = Path.Combine(SessionFolder, "session.xml")

    Public Sub SaveSession(tabs As IEnumerable(Of SavedTabEntry))
        Try
            If Not Directory.Exists(SessionFolder) Then
                Directory.CreateDirectory(SessionFolder)
            End If

            Dim doc As New XDocument(
                New XElement("BSLiteSession",
                    From t In tabs
                    Select New XElement("Tab",
                        New XAttribute("Title", If(t.Title, "Untitled")),
                        New XAttribute("FilePath", If(t.FilePath, String.Empty)),
                        New XAttribute("IsModified", t.IsModified),
                        New XCData(If(t.Content, String.Empty))
                    )
                )
            )
            doc.Save(SessionFile)
        Catch
        End Try
    End Sub

    Public Function LoadSession() As List(Of SavedTabEntry)
        Dim list As New List(Of SavedTabEntry)()
        If Not File.Exists(SessionFile) Then Return list

        Try
            Dim doc = XDocument.Load(SessionFile)
            For Each el In doc.Descendants("Tab")
                Dim entry As New SavedTabEntry() With {
                    .Title = CStr(el.Attribute("Title")),
                    .FilePath = CStr(el.Attribute("FilePath")),
                    .IsModified = CBool(If(el.Attribute("IsModified"), "false")),
                    .Content = el.Value
                }
                ' Если файл на диске не менялся и не был изменён в редакторе — перечитываем свежий с диска
                If Not entry.IsModified AndAlso Not String.IsNullOrEmpty(entry.FilePath) AndAlso File.Exists(entry.FilePath) Then
                    entry.Content = File.ReadAllText(entry.FilePath, Encoding.UTF8)
                End If
                list.Add(entry)
            Next
        Catch
        End Try

        Return list
    End Function

End Module

' === РЕДАКТОР С ПОДСВЕТКОЙ ТЕКУЩЕЙ СТРОКИ И ПАРНЫХ СКОБОК КАК В VISUAL STUDIO ===

Public Class VisualStudioEditor
    Inherits RichTextBox

    Private Const WM_PAINT As Integer = &HF

    Public Property IsDarkTheme As Boolean = True

    Protected Overrides Sub WndProc(ByRef m As Message)
        MyBase.WndProc(m)

        If m.Msg = WM_PAINT Then
            Using g As Graphics = Graphics.FromHwnd(Me.Handle)
                DrawCurrentLineHighlight(g)
                DrawMatchingBrackets(g)
            End Using
        End If
    End Sub

    Private Sub DrawCurrentLineHighlight(g As Graphics)
        If Me.SelectionLength > 0 Then Exit Sub

        Dim lineIdx As Integer = Me.GetLineFromCharIndex(Me.SelectionStart)
        Dim firstCharIdx As Integer = Me.GetFirstCharIndexFromLine(lineIdx)
        Dim linePos As Point = Me.GetPositionFromCharIndex(firstCharIdx)

        Dim borderColor = If(IsDarkTheme, Color.FromArgb(42, 42, 46), Color.FromArgb(228, 228, 232))
        Using pen As New Pen(borderColor, 1)
            g.DrawRectangle(pen, 1, linePos.Y, Me.ClientSize.Width - 3, Me.Font.Height + 1)
        End Using
    End Sub

    Private Sub DrawMatchingBrackets(g As Graphics)
        Dim pos As Integer = Me.SelectionStart
        If Me.TextLength = 0 Then Exit Sub

        Dim bracketIndex As Integer = -1
        Dim bracketChar As Char = ControlChars.NullChar

        If pos > 0 AndAlso IsBracket(Me.Text(pos - 1)) Then
            bracketIndex = pos - 1
            bracketChar = Me.Text(pos - 1)
        ElseIf pos < Me.TextLength AndAlso IsBracket(Me.Text(pos)) Then
            bracketIndex = pos
            bracketChar = Me.Text(pos)
        End If

        If bracketIndex < 0 Then Exit Sub

        Dim matchIndex As Integer = FindMatchingBracketIndex(bracketIndex, bracketChar)
        If matchIndex < 0 Then Exit Sub

        Dim fillColor = If(IsDarkTheme, Color.FromArgb(75, 17, 61, 102), Color.FromArgb(80, 173, 214, 255))
        Dim strokeColor = If(IsDarkTheme, Color.FromArgb(136, 136, 136), Color.FromArgb(120, 120, 120))
        Dim charW As Integer = Math.Max(7, CInt(Me.Font.SizeInPoints * 0.78))

        Using brush As New SolidBrush(fillColor), pen As New Pen(strokeColor, 1)
            For Each idx In {bracketIndex, matchIndex}
                Dim pt = Me.GetPositionFromCharIndex(idx)
                Dim rect As New Rectangle(pt.X, pt.Y, charW, Me.Font.Height)
                g.FillRectangle(brush, rect)
                g.DrawRectangle(pen, rect)
            Next
        End Using
    End Sub

    Private Function IsBracket(ch As Char) As Boolean
        Return ch = "("c OrElse ch = ")"c OrElse ch = "["c OrElse ch = "]"c OrElse ch = "{"c OrElse ch = "}"c
    End Function

    Private Function FindMatchingBracketIndex(index As Integer, ch As Char) As Integer
        Dim target As Char
        Dim stepDir As Integer

        Select Case ch
            Case "("c : target = ")"c : stepDir = 1
            Case ")"c : target = "("c : stepDir = -1
            Case "["c : target = "]"c : stepDir = 1
            Case "]"c : target = "["c : stepDir = -1
            Case "{"c : target = "}"c : stepDir = 1
            Case "}"c : target = "{"c : stepDir = -1
            Case Else : Return -1
        End Select

        Dim depth As Integer = 0
        Dim i As Integer = index
        While i >= 0 AndAlso i < Me.TextLength
            Dim c As Char = Me.Text(i)
            If c = ch Then
                depth += 1
            ElseIf c = target Then
                depth -= 1
                If depth = 0 Then Return i
            End If
            i += stepDir
        End While

        Return -1
    End Function
End Class
