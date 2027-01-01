Imports System.IO
Imports System.Runtime.InteropServices
Imports Microsoft.CodeAnalysis
Imports Microsoft.CodeAnalysis.VisualBasic
Imports Microsoft.CodeAnalysis.VisualBasic.Syntax

Public Module RoslynEngine

    <DllImport("user32.dll")>
    Private Function SendMessage(hWnd As IntPtr, Msg As Integer, wParam As Boolean, lParam As Integer) As IntPtr
    End Function

    Private Const WM_SETREDRAW As Integer = &HB

    ' Базовые ссылки на сборки .NET для семантического анализа и компиляции
    Private ReadOnly DefaultReferences As MetadataReference() = {
        MetadataReference.CreateFromFile(GetType(Object).Assembly.Location),
        MetadataReference.CreateFromFile(GetType(Console).Assembly.Location),
        MetadataReference.CreateFromFile(GetType(System.Windows.Forms.Form).Assembly.Location),
        MetadataReference.CreateFromFile(GetType(System.Drawing.Color).Assembly.Location),
        MetadataReference.CreateFromFile(GetType(Microsoft.VisualBasic.Strings).Assembly.Location),
        MetadataReference.CreateFromFile(GetType(System.Linq.Enumerable).Assembly.Location)
    }

    Private Function CreateCompilation(code As String, Optional assemblyName As String = "BSLiteTemp") As VisualBasicCompilation
        Dim tree As SyntaxTree = VisualBasicSyntaxTree.ParseText(code)
        Dim options As New VisualBasicCompilationOptions(OutputKind.WindowsApplication)
        Return VisualBasicCompilation.Create(assemblyName, {tree}, DefaultReferences, options)
    End Function

    ' === 1. СЕМАНТИЧЕСКАЯ ПОДСВЕТКА ЧЕРЕЗ ROSLYN ===

    Public Sub HighlightWithRoslyn(ed As RichTextBox, isDark As Boolean)
        If ed Is Nothing OrElse ed.TextLength = 0 OrElse ed.TextLength > 60000 Then Exit Sub

        Dim savedStart As Integer = ed.SelectionStart
        Dim savedLen As Integer = ed.SelectionLength

        Dim baseColor = If(isDark, Color.FromArgb(212, 212, 212), Color.FromArgb(30, 30, 30))
        Dim keywordColor = If(isDark, Color.FromArgb(86, 156, 214), Color.FromArgb(0, 0, 255))
        Dim numberColor = If(isDark, Color.FromArgb(181, 206, 168), Color.FromArgb(9, 134, 88))
        Dim stringColor = If(isDark, Color.FromArgb(206, 145, 120), Color.FromArgb(163, 21, 21))
        Dim commentColor = If(isDark, Color.FromArgb(106, 153, 85), Color.FromArgb(0, 128, 0))

        ' Ваши семантические цвета ТОЛЬКО ДЛЯ ИМЁН
        Dim tealTypeColor = If(isDark, Color.FromArgb(78, 201, 176), Color.FromArgb(0, 139, 139))       ' Delegate / Class / Module
        Dim darkGreenStructColor = If(isDark, Color.FromArgb(46, 160, 67), Color.FromArgb(0, 100, 0))  ' Structure
        Dim yellowMethodColor = If(isDark, Color.FromArgb(220, 220, 170), Color.FromArgb(121, 94, 38)) ' Методы / Функции
        Dim whiteFieldColor = If(isDark, Color.FromArgb(255, 255, 255), Color.FromArgb(0, 0, 0))       ' Поля

        Dim compilation = CreateCompilation(ed.Text)
        Dim tree = compilation.SyntaxTrees.First()
        Dim root = tree.GetRoot()
        Dim model = compilation.GetSemanticModel(tree)

        SendMessage(ed.Handle, WM_SETREDRAW, False, 0)
        Try
            ed.Select(0, ed.TextLength)
            ed.SelectionColor = baseColor

            ' Проходим по всем токенам синтаксического дерева
            For Each token As SyntaxToken In root.DescendantTokens()
                ' Комментарии в Trivia
                For Each trivia In token.LeadingTrivia.Concat(token.TrailingTrivia)
                    If trivia.IsKind(SyntaxKind.CommentTrivia) Then
                        ed.Select(trivia.SpanStart, trivia.Span.Length)
                        ed.SelectionColor = commentColor
                    End If
                Next

                If token.Span.Length = 0 Then Continue For

                If token.IsKeyword() Then
                    ed.Select(token.SpanStart, token.Span.Length)
                    ed.SelectionColor = keywordColor

                ElseIf token.IsKind(SyntaxKind.StringLiteralToken) Then
                    ed.Select(token.SpanStart, token.Span.Length)
                    ed.SelectionColor = stringColor

                ElseIf token.IsKind(SyntaxKind.IntegerLiteralToken) OrElse token.IsKind(SyntaxKind.FloatingLiteralToken) OrElse token.IsKind(SyntaxKind.DecimalLiteralToken) Then
                    ed.Select(token.SpanStart, token.Span.Length)
                    ed.SelectionColor = numberColor

                ElseIf token.IsKind(SyntaxKind.IdentifierToken) Then
                    Dim parentNode = token.Parent
                    If parentNode Is Nothing Then Continue For

                    ' Определяем символ через семантическую модель Roslyn (объявление или использование)
                    Dim sym As ISymbol = model.GetDeclaredSymbol(parentNode)
                    If sym Is Nothing Then
                        sym = model.GetSymbolInfo(parentNode).Symbol
                    End If

                    If sym IsNot Nothing Then
                        Select Case sym.Kind
                            Case SymbolKind.NamedType
                                Dim namedType = DirectCast(sym, INamedTypeSymbol)
                                If namedType.TypeKind = Microsoft.CodeAnalysis.TypeKind.Structure Then
                                    ed.Select(token.SpanStart, token.Span.Length)
                                    ed.SelectionColor = darkGreenStructColor
                                ElseIf namedType.TypeKind = Microsoft.CodeAnalysis.TypeKind.Class OrElse
                                       namedType.TypeKind = Microsoft.CodeAnalysis.TypeKind.Module OrElse
                                       namedType.TypeKind = Microsoft.CodeAnalysis.TypeKind.Delegate Then
                                    ed.Select(token.SpanStart, token.Span.Length)
                                    ed.SelectionColor = tealTypeColor
                                End If

                            Case SymbolKind.Method
                                ed.Select(token.SpanStart, token.Span.Length)
                                ed.SelectionColor = yellowMethodColor

                            Case SymbolKind.Field
                                ed.Select(token.SpanStart, token.Span.Length)
                                ed.SelectionColor = whiteFieldColor
                        End Select
                    End If
                End If
            Next
        Finally
            ed.Select(savedStart, savedLen)
            ed.SelectionColor = baseColor
            SendMessage(ed.Handle, WM_SETREDRAW, True, 0)
            ed.Invalidate()
        End Try
    End Sub

    ' === 2. НАСТОЯЩИЙ INTELLISENSE ЧЕРЕЗ ROSLYN (В Т.Ч. ПОСЛЕ ТОЧКИ ".") ===

    Public Function GetRoslynCompletions(code As String, caretPos As Integer, baseWords As IEnumerable(Of String)) As List(Of String)
        Dim result As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim tree = VisualBasicSyntaxTree.ParseText(code)
        Dim root = tree.GetRoot()

        ' 1. Если курсор в комментарии или строке — возвращаем пустой список
        Dim trivia = root.FindTrivia(Math.Max(0, caretPos - 1))
        If trivia.IsKind(SyntaxKind.CommentTrivia) Then Return New List(Of String)()

        Dim token = root.FindToken(Math.Max(0, caretPos - 1))
        If token.IsKind(SyntaxKind.StringLiteralToken) Then Return New List(Of String)()

        ' 2. Выключаем после "Class ", "Module ", "Structure ", "Delegate ", "Sub ", "Function "
        Dim prevToken = If(token.SpanStart >= caretPos, token.GetPreviousToken(), token)
        If prevToken.IsKind(SyntaxKind.ClassKeyword) OrElse prevToken.IsKind(SyntaxKind.ModuleKeyword) OrElse
           prevToken.IsKind(SyntaxKind.StructureKeyword) OrElse prevToken.IsKind(SyntaxKind.DelegateKeyword) OrElse
           prevToken.IsKind(SyntaxKind.SubKeyword) OrElse prevToken.IsKind(SyntaxKind.FunctionKeyword) Then
            Return New List(Of String)()
        End If

        Dim compilation = CreateCompilation(code)
        Dim model = compilation.GetSemanticModel(tree)

        ' 3. Проверяем, стоит ли перед текущим словом точка (например, MessageBox.Sh...)
        Dim checkToken = If(token.IsKind(SyntaxKind.IdentifierToken) AndAlso token.Span.End >= caretPos, token.GetPreviousToken(), token)
        If checkToken.IsKind(SyntaxKind.DotToken) AndAlso TypeOf checkToken.Parent Is MemberAccessExpressionSyntax Then
            Dim memberAccess = DirectCast(checkToken.Parent, MemberAccessExpressionSyntax)
            Dim typeInfo = model.GetTypeInfo(memberAccess.Expression)
            Dim targetType = If(typeInfo.Type, TryCast(model.GetSymbolInfo(memberAccess.Expression).Symbol, ITypeSymbol))

            If targetType IsNot Nothing Then
                For Each member In model.LookupSymbols(caretPos, container:=targetType)
                    If member.CanBeReferencedByName AndAlso Not member.IsImplicitlyDeclared Then
                        result.Add(member.Name)
                    End If
                Next
                Return result.OrderBy(Function(s) s).ToList()
            End If
        End If

        ' 4. Обычный контекст: все доступные символы в текущей области видимости + базовые ключевые слова
        For Each sym In model.LookupSymbols(caretPos)
            If sym.CanBeReferencedByName AndAlso Not sym.IsImplicitlyDeclared Then
                result.Add(sym.Name)
            End If
        Next
        For Each kw In baseWords
            result.Add(kw)
        Next

        Return result.OrderBy(Function(s) s).ToList()
    End Function

    ' === 3. КОМПИЛЯЦИЯ ПРОЕКТА ЧЕРЕЗ ROSLYN ===

    Public Function CompileWithRoslyn(code As String, outExePath As String) As IEnumerable(Of Diagnostic)
        Dim compilation = CreateCompilation(code, Path.GetFileNameWithoutExtension(outExePath))
        Dim emitResult = compilation.Emit(outExePath)
        Return emitResult.Diagnostics.Where(Function(d) d.Severity = DiagnosticSeverity.Error)
    End Function

    ' === 4. QUICK INFO ПРИ НАВЕДЕНИИ МЫШИ (ПОЛНОЕ ИМЯ С NAMESPACE + ОПИСАНИЕ ИЗ XML-ДОКУМЕНТАЦИИ) ===

    Public Function GetHoverQuickInfo(code As String, charIndex As Integer) As Tuple(Of String, String)
        If String.IsNullOrEmpty(code) OrElse charIndex < 0 OrElse charIndex >= code.Length Then Return Nothing

        Dim compilation = CreateCompilation(code)
        Dim tree = compilation.SyntaxTrees.First()
        Dim root = tree.GetRoot()
        Dim model = compilation.GetSemanticModel(tree)

        Dim token = root.FindToken(charIndex)
        If Not token.IsKind(SyntaxKind.IdentifierToken) AndAlso Not token.IsKeyword() Then Return Nothing

        Dim parentNode = token.Parent
        If parentNode Is Nothing Then Return Nothing

        Dim sym As ISymbol = model.GetDeclaredSymbol(parentNode)
        If sym Is Nothing Then
            sym = model.GetSymbolInfo(parentNode).Symbol
        End If
        If sym Is Nothing Then
            sym = model.GetTypeInfo(parentNode).Type
        End If
        If sym Is Nothing Then Return Nothing

        ' Формируем полную сигнатуру с полным пространством имён через точки (как в Visual Studio)
        Dim fullFormat As New SymbolDisplayFormat(
            globalNamespaceStyle:=SymbolDisplayGlobalNamespaceStyle.Omitted,
            typeQualificationStyle:=SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
            genericsOptions:=SymbolDisplayGenericsOptions.IncludeTypeParameters,
            memberOptions:=SymbolDisplayMemberOptions.IncludeContainingType Or SymbolDisplayMemberOptions.IncludeParameters Or SymbolDisplayMemberOptions.IncludeType Or SymbolDisplayMemberOptions.IncludeModifiers,
            parameterOptions:=SymbolDisplayParameterOptions.IncludeType Or SymbolDisplayParameterOptions.IncludeName Or SymbolDisplayParameterOptions.IncludeOptionalBrackets,
            kindOptions:=SymbolDisplayKindOptions.IncludeMemberKeyword Or SymbolDisplayKindOptions.IncludeTypeKeyword Or SymbolDisplayKindOptions.IncludeNamespaceKeyword,
            miscellaneousOptions:=SymbolDisplayMiscellaneousOptions.UseSpecialTypes
        )

        Dim signature As String = sym.ToDisplayString(fullFormat)

        ' Извлекаем описание из XML-документации сборки (тег <summary>)
        Dim summaryText As String = String.Empty
        Dim xmlDoc As String = sym.GetDocumentationCommentXml()
        If Not String.IsNullOrEmpty(xmlDoc) Then
            Try
                Dim xdoc = System.Xml.Linq.XDocument.Parse(xmlDoc)
                Dim summaryNode = xdoc.Descendants("summary").FirstOrDefault()
                If summaryNode IsNot Nothing Then
                    summaryText = System.Text.RegularExpressions.Regex.Replace(summaryNode.Value.Trim(), "\s+", " ")
                End If
            Catch
            End Try
        End If

        If String.IsNullOrEmpty(summaryText) Then
            summaryText = $"Символ: {sym.Kind} ({sym.ContainingAssembly?.Name})"
        End If

        Return Tuple.Create(signature, summaryText)
    End Function

    ' === 5. ПЕРЕХОД К ОПРЕДЕЛЕНИЮ ПО F12 (GO TO DEFINITION) ===

    Public Function FindDefinitionLine(code As String, caretPos As Integer) As Integer
        If String.IsNullOrEmpty(code) OrElse caretPos < 0 Then Return -1

        Dim compilation = CreateCompilation(code)
        Dim tree = compilation.SyntaxTrees.First()
        Dim root = tree.GetRoot()
        Dim model = compilation.GetSemanticModel(tree)

        Dim pos = Math.Min(caretPos, Math.Max(0, code.Length - 1))
        Dim token = root.FindToken(pos)
        If Not token.IsKind(SyntaxKind.IdentifierToken) AndAlso pos > 0 Then
            token = root.FindToken(pos - 1)
        End If
        If Not token.IsKind(SyntaxKind.IdentifierToken) OrElse token.Parent Is Nothing Then Return -1

        Dim sym As ISymbol = model.GetSymbolInfo(token.Parent).Symbol
        If sym Is Nothing Then sym = model.GetDeclaredSymbol(token.Parent)
        If sym Is Nothing Then Return -1

        Dim loc = sym.Locations.FirstOrDefault(Function(l) l.IsInSource)
        If loc IsNot Nothing Then
            Return loc.GetLineSpan().StartLinePosition.Line
        End If

        Return -1
    End Function

    ' === 6. ПОИСК СВОРАЧИВАЕМЫХ БЛОКОВ КОДА (OUTLINING / FOLDING) ===

    Public Function GetFoldableBlocks(code As String) As Dictionary(Of Integer, Integer)
        Dim blocks As New Dictionary(Of Integer, Integer)()
        If String.IsNullOrEmpty(code) Then Return blocks

        Dim tree = VisualBasicSyntaxTree.ParseText(code)
        Dim root = tree.GetRoot()

        For Each node In root.DescendantNodes()
            If TypeOf node Is TypeBlockSyntax OrElse
               TypeOf node Is MethodBlockSyntax OrElse
               TypeOf node Is PropertyBlockSyntax OrElse
               TypeOf node Is MultiLineIfBlockSyntax OrElse
               TypeOf node Is ForBlockSyntax OrElse
               TypeOf node Is ForEachBlockSyntax OrElse
               TypeOf node Is WhileBlockSyntax OrElse
               TypeOf node Is TryBlockSyntax OrElse
               TypeOf node Is SelectBlockSyntax Then

                Dim span = node.GetLocation().GetLineSpan()
                Dim startLine As Integer = span.StartLinePosition.Line
                Dim endLine As Integer = span.EndLinePosition.Line

                If endLine > startLine AndAlso Not blocks.ContainsKey(startLine) Then
                    blocks(startLine) = endLine
                End If
            End If
        Next

        Return blocks
    End Function

End Module
