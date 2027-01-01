Imports System.Diagnostics
Imports System.IO
Imports System.Runtime.ExceptionServices
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Threading

Public Class HybridDebugger

    Public Event DebugLogReceived(timestamp As String, layer As String, eventName As String, details As String)
    Public Event DebuggingFinished(exitCode As Integer)

    Private _isRunning As Boolean = False
    Private _targetProcessId As Integer = 0

    ' === КОНСТАНТЫ WIN32 DEBUGGING API И КОНТЕКСТА ПОТОКА X64 ===

    Private Const DEBUG_ONLY_THIS_PROCESS As UInteger = &H2UI
    Private Const CREATE_NEW_CONSOLE As UInteger = &H10UI
    Private Const DBG_CONTINUE As UInteger = &H10002UI
    Private Const DBG_EXCEPTION_NOT_HANDLED As UInteger = &H80010001UI

    Private Const EXCEPTION_DEBUG_EVENT As Integer = 1
    Private Const CREATE_THREAD_DEBUG_EVENT As Integer = 2
    Private Const CREATE_PROCESS_DEBUG_EVENT As Integer = 3
    Private Const EXIT_THREAD_DEBUG_EVENT As Integer = 4
    Private Const EXIT_PROCESS_DEBUG_EVENT As Integer = 5
    Private Const LOAD_DLL_DEBUG_EVENT As Integer = 6
    Private Const UNLOAD_DLL_DEBUG_EVENT As Integer = 7
    Private Const OUTPUT_DEBUG_STRING_EVENT As Integer = 8

    Private Const EXCEPTION_BREAKPOINT As UInteger = &H80000003UI
    Private Const EXCEPTION_ACCESS_VIOLATION As UInteger = &HC0000005UI
    Private Const EXCEPTION_STACK_OVERFLOW As UInteger = &HC00000FDUI
    Private Const EXCEPTION_CLR_MANAGED As UInteger = &HE0434352UI

    Private Const THREAD_GET_CONTEXT As UInteger = &H8UI
    Private Const THREAD_SUSPEND_RESUME As UInteger = &H2UI
    Private Const THREAD_QUERY_INFORMATION As UInteger = &H40UI
    Private Const THREAD_ALL_DEBUG_ACCESS As UInteger = THREAD_GET_CONTEXT Or THREAD_SUSPEND_RESUME Or THREAD_QUERY_INFORMATION

    Private Const CONTEXT_AMD64 As UInteger = &H100000UI
    Private Const CONTEXT_CONTROL As UInteger = CONTEXT_AMD64 Or &H1UI
    Private Const CONTEXT_INTEGER As UInteger = CONTEXT_AMD64 Or &H2UI
    Private Const CONTEXT_FULL_X64 As UInteger = CONTEXT_CONTROL Or CONTEXT_INTEGER

    <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
    Private Structure STARTUPINFO
        Public cb As Integer
        Public lpReserved As String
        Public lpDesktop As String
        Public lpTitle As String
        Public dwX As Integer
        Public dwY As Integer
        Public dwXSize As Integer
        Public dwYSize As Integer
        Public dwXCountChars As Integer
        Public dwYCountChars As Integer
        Public dwFillAttribute As Integer
        Public dwFlags As Integer
        Public wShowWindow As Short
        Public cbReserved2 As Short
        Public lpReserved2 As IntPtr
        Public hStdInput As IntPtr
        Public hStdOutput As IntPtr
        Public hStdError As IntPtr
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Private Structure PROCESS_INFORMATION
        Public hProcess As IntPtr
        Public hThread As IntPtr
        Public dwProcessId As Integer
        Public dwThreadId As Integer
    End Structure

    <DllImport("kernel32.dll", SetLastError:=True, CharSet:=CharSet.Unicode)>
    Private Shared Function CreateProcess(
        lpApplicationName As String,
        lpCommandLine As String,
        lpProcessAttributes As IntPtr,
        lpThreadAttributes As IntPtr,
        bInheritHandles As Boolean,
        dwCreationFlags As UInteger,
        lpEnvironment As IntPtr,
        lpCurrentDirectory As String,
        ByRef lpStartupInfo As STARTUPINFO,
        ByRef lpProcessInformation As PROCESS_INFORMATION) As Boolean
    End Function

    <DllImport("kernel32.dll", SetLastError:=True)>
    Private Shared Function WaitForDebugEvent(lpDebugEvent As IntPtr, dwMilliseconds As UInteger) As Boolean
    End Function

    <DllImport("kernel32.dll", SetLastError:=True)>
    Private Shared Function ContinueDebugEvent(dwProcessId As Integer, dwThreadId As Integer, dwContinueStatus As UInteger) As Boolean
    End Function

    <DllImport("kernel32.dll", SetLastError:=True)>
    Private Shared Function ReadProcessMemory(hProcess As IntPtr, lpBaseAddress As IntPtr, <Out> lpBuffer As Byte(), nSize As Integer, ByRef lpNumberOfBytesRead As IntPtr) As Boolean
    End Function

    <DllImport("kernel32.dll", SetLastError:=True, CharSet:=CharSet.Unicode)>
    Private Shared Function GetFinalPathNameByHandle(hFile As IntPtr, <Out> lpszFilePath As StringBuilder, cchFilePath As Integer, dwFlags As UInteger) As Integer
    End Function

    <DllImport("psapi.dll", SetLastError:=True, CharSet:=CharSet.Unicode)>
    Private Shared Function GetMappedFileName(hProcess As IntPtr, lpv As IntPtr, <Out> lpFilename As StringBuilder, nSize As Integer) As Integer
    End Function

    <DllImport("kernel32.dll", SetLastError:=True)>
    Private Shared Function OpenThread(dwDesiredAccess As UInteger, bInheritHandle As Boolean, dwThreadId As Integer) As IntPtr
    End Function

    <DllImport("kernel32.dll", SetLastError:=True)>
    Private Shared Function GetThreadContext(hThread As IntPtr, lpContext As IntPtr) As Boolean
    End Function

    <DllImport("kernel32.dll", SetLastError:=True)>
    Private Shared Function IsWow64Process(hProcess As IntPtr, ByRef Wow64Process As Boolean) As Boolean
    End Function

    <DllImport("kernel32.dll", SetLastError:=True)>
    Private Shared Function DebugActiveProcessStop(dwProcessId As Integer) As Boolean
    End Function

    <DllImport("kernel32.dll", SetLastError:=True)>
    Private Shared Function CloseHandle(hObject As IntPtr) As Boolean
    End Function

    ' === БЕЗОПАСНОЕ БЕЗЗНАКОВОЕ ЧТЕНИЕ ИЗ НЕУПРАВЛЯЕМОЙ ПАМЯТИ (БЕЗ OVERFLOWEXCEPTION В VB.NET) ===

    Private Shared Function ReadUInt32Safe(ptr As IntPtr, offset As Integer) As UInteger
        Dim signedVal As Integer = Marshal.ReadInt32(ptr, offset)
        Return BitConverter.ToUInt32(BitConverter.GetBytes(signedVal), 0)
    End Function

    Private Shared Function ReadUInt64Safe(ptr As IntPtr, offset As Integer) As ULong
        Dim signedVal As Long = Marshal.ReadInt64(ptr, offset)
        Return BitConverter.ToUInt64(BitConverter.GetBytes(signedVal), 0)
    End Function

    Private Shared Function ReadUInt16Safe(ptr As IntPtr, offset As Integer) As UShort
        Dim signedVal As Short = Marshal.ReadInt16(ptr, offset)
        Return BitConverter.ToUInt16(BitConverter.GetBytes(signedVal), 0)
    End Function

    ' === УПРАВЛЕНИЕ СЕССИЕЙ ОТЛАДКИ ===

    Public Sub StartDebugging(exePath As String)
        If _isRunning OrElse Not File.Exists(exePath) Then Exit Sub
        _isRunning = True

        Dim dbgThread As New Thread(Sub() RunDebugLoop(exePath)) With {
            .IsBackground = True,
            .Name = "BSLiteHybridDebuggerThread"
        }
        dbgThread.Start()
    End Sub

    Public Sub StopDebugging()
        _isRunning = False
        If _targetProcessId > 0 Then
            Try
                DebugActiveProcessStop(_targetProcessId)
                Using proc = Process.GetProcessById(_targetProcessId)
                    If Not proc.HasExited Then proc.Kill()
                End Using
            Catch
            End Try
        End If
    End Sub

    ' === ГЛАВНЫЙ ЦИКЛ WIN32 + CLR ОТЛАДЧИКА ===

    <HandleProcessCorruptedStateExceptions>
    Private Sub RunDebugLoop(exePath As String)
        Dim si As New STARTUPINFO()
        si.cb = Marshal.SizeOf(si)
        Dim pi As New PROCESS_INFORMATION()

        If Not CreateProcess(exePath, Nothing, IntPtr.Zero, IntPtr.Zero, False, DEBUG_ONLY_THIS_PROCESS Or CREATE_NEW_CONSOLE, IntPtr.Zero, Path.GetDirectoryName(exePath), si, pi) Then
            RaiseEvent DebugLogReceived(NowTime(), "Win32", "Ошибка запуска", $"Код ошибки Win32: {Marshal.GetLastWin32Error()}")
            _isRunning = False
            RaiseEvent DebuggingFinished(-1)
            Exit Sub
        End If

        _targetProcessId = pi.dwProcessId
        Dim hProcess As IntPtr = pi.hProcess
        Dim initialBreakpointSeen As Boolean = False
        Dim clrLoaded As Boolean = False
        Dim exitCode As Integer = 0

        Dim targetIsWow64 As Boolean = False
        IsWow64Process(hProcess, targetIsWow64)
        Dim canRead64Context As Boolean = (IntPtr.Size = 8 AndAlso Not targetIsWow64)

        Dim eventPtr As IntPtr = Marshal.AllocHGlobal(1024)
        For i As Integer = 0 To 1016 Step 8
            Marshal.WriteInt64(eventPtr, i, 0L)
        Next

        Dim ptrSize As Integer = IntPtr.Size
        Dim unionOffset As Integer = If(ptrSize = 8, 16, 12)

        RaiseEvent DebugLogReceived(NowTime(), "Win32 + CLR", "Процесс создан", $"PID: {pi.dwProcessId}, Главный поток TID: {pi.dwThreadId}, Режим: {If(canRead64Context, "x64 Native", "x86 / WoW64")}")

        Try
            While _isRunning
                If Not WaitForDebugEvent(eventPtr, 200) Then Continue While

                Dim eventCode As Integer = Marshal.ReadInt32(eventPtr, 0)
                Dim processId As Integer = Marshal.ReadInt32(eventPtr, 4)
                Dim threadId As Integer = Marshal.ReadInt32(eventPtr, 8)
                Dim uPtr As IntPtr = IntPtr.Add(eventPtr, unionOffset)
                Dim continueStatus As UInteger = DBG_CONTINUE

                Select Case eventCode
                    Case CREATE_PROCESS_DEBUG_EVENT
                        Dim hFile As IntPtr = Marshal.ReadIntPtr(uPtr, 0)
                        Dim baseAddr As ULong = ReadUInt64Safe(uPtr, ptrSize * 3)
                        RaiseEvent DebugLogReceived(NowTime(), "Win32", "CREATE_PROCESS", $"Образ загружен по базовому адресу 0x{baseAddr:X16}")
                        If hFile <> IntPtr.Zero Then CloseHandle(hFile)

                    Case CREATE_THREAD_DEBUG_EVENT
                        Dim startAddr As ULong = ReadUInt64Safe(uPtr, ptrSize * 2)
                        Dim layerTag = If(clrLoaded, "CLR / Win32", "Win32")
                        RaiseEvent DebugLogReceived(NowTime(), layerTag, "CREATE_THREAD", $"Поток TID: {threadId}, StartAddress: 0x{startAddr:X16}")

                    Case EXIT_THREAD_DEBUG_EVENT
                        Dim threadExit As UInteger = ReadUInt32Safe(uPtr, 0)
                        RaiseEvent DebugLogReceived(NowTime(), "Win32", "EXIT_THREAD", $"Поток TID: {threadId} завершён (код {threadExit})")

                    Case LOAD_DLL_DEBUG_EVENT
                        Dim hFile As IntPtr = Marshal.ReadIntPtr(uPtr, 0)
                        Dim baseOfDllPtr As IntPtr = Marshal.ReadIntPtr(uPtr, ptrSize)
                        Dim baseOfDll As ULong = ReadUInt64Safe(uPtr, ptrSize)

                        Dim dllName As String = ResolveModuleName(hProcess, hFile, baseOfDllPtr)
                        If hFile <> IntPtr.Zero Then CloseHandle(hFile)

                        If dllName.IndexOf("clr.dll", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                           dllName.IndexOf("coreclr.dll", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                           dllName.IndexOf("mscor", StringComparison.OrdinalIgnoreCase) >= 0 Then
                            clrLoaded = True
                            RaiseEvent DebugLogReceived(NowTime(), "CLR Runtime", "CLR ИНИЦИАЛИЗИРОВАН", $"Среда выполнения: {dllName} -> 0x{baseOfDll:X16}")
                        Else
                            RaiseEvent DebugLogReceived(NowTime(), "Win32 Loader", "LOAD_DLL", $"{dllName} -> 0x{baseOfDll:X16}")
                        End If

                    Case UNLOAD_DLL_DEBUG_EVENT
                        Dim baseOfDll As ULong = ReadUInt64Safe(uPtr, 0)
                        RaiseEvent DebugLogReceived(NowTime(), "Win32 Loader", "UNLOAD_DLL", $"Выгружен модуль по адресу 0x{baseOfDll:X16}")

                    Case OUTPUT_DEBUG_STRING_EVENT
                        Dim msgText As String = ReadDebugOutputString(hProcess, uPtr)
                        If Not String.IsNullOrEmpty(msgText) Then
                            Dim layerTag = If(clrLoaded, "CLR Debug.Write", "Win32 OutputDebugString")
                            RaiseEvent DebugLogReceived(NowTime(), layerTag, "DEBUG_STRING", msgText.TrimEnd())
                        End If

                    Case EXCEPTION_DEBUG_EVENT
                        Dim exCode As UInteger = ReadUInt32Safe(uPtr, 0)
                        Dim exAddr As ULong = ReadUInt64Safe(uPtr, If(ptrSize = 8, 16, 12))
                        Dim firstChance As Integer = Marshal.ReadInt32(uPtr, If(ptrSize = 8, 152, 80))

                        If exCode = EXCEPTION_BREAKPOINT AndAlso Not initialBreakpointSeen Then
                            initialBreakpointSeen = True
                            Dim initRegs As String = If(canRead64Context, CaptureThreadRegisters(threadId), "")
                            RaiseEvent DebugLogReceived(NowTime(), "Win32 Kernel", "SYSTEM_BREAKPOINT", $"Начальная точка останова ОС (0x{exAddr:X16}) | {initRegs}")
                        Else
                            Dim regDump As String = If(canRead64Context, CaptureThreadRegisters(threadId), "Контекст x64 недоступен (процесс x86/WoW64)")
                            Dim exTitle As String = GetFriendlyExceptionName(exCode)

                            If exCode = EXCEPTION_CLR_MANAGED Then
                                RaiseEvent DebugLogReceived(NowTime(), "CLR Exception", $"{exTitle} (0x{exCode:X8})", $"Адрес: 0x{exAddr:X16} | TID: {threadId} | {regDump}")
                            Else
                                RaiseEvent DebugLogReceived(NowTime(), "Win32 Exception", $"{exTitle} (0x{exCode:X8})", $"Адрес: 0x{exAddr:X16} | FirstChance: {firstChance} | {regDump}")
                            End If
                            continueStatus = DBG_EXCEPTION_NOT_HANDLED
                        End If

                    Case EXIT_PROCESS_DEBUG_EVENT
                        exitCode = Marshal.ReadInt32(uPtr, 0)
                        Dim exitHex As UInteger = ReadUInt32Safe(uPtr, 0)
                        RaiseEvent DebugLogReceived(NowTime(), "Win32 + CLR", "EXIT_PROCESS", $"Процесс PID: {processId} завершён с кодом {exitCode} (0x{exitHex:X8})")
                        ContinueDebugEvent(processId, threadId, continueStatus)
                        Exit While
                End Select

                ContinueDebugEvent(processId, threadId, continueStatus)
            End While
        Catch ex As Exception
            RaiseEvent DebugLogReceived(NowTime(), "Debugger Guard", "Перехвачено исключение отладчика", $"{ex.GetType().Name}: {ex.Message}")
        Finally
            If eventPtr <> IntPtr.Zero Then Marshal.FreeHGlobal(eventPtr)
            If pi.hThread <> IntPtr.Zero Then CloseHandle(pi.hThread)
            If pi.hProcess <> IntPtr.Zero Then CloseHandle(pi.hProcess)
            _targetProcessId = 0
            _isRunning = False
            RaiseEvent DebuggingFinished(exitCode)
        End Try
    End Sub

    ' === ДАМП РЕГИСТРОВ ПРОЦЕССОРА X64 (RAX-RSP, RIP, EFLAGS) ===

    <HandleProcessCorruptedStateExceptions>
    Private Function CaptureThreadRegisters(threadId As Integer) As String
        If IntPtr.Size <> 8 Then Return "Дамп x64 доступен только в 64-битном режиме"

        Dim hThread As IntPtr = OpenThread(THREAD_ALL_DEBUG_ACCESS, False, threadId)
        If hThread = IntPtr.Zero Then Return $"OpenThread ошибка {Marshal.GetLastWin32Error()}"

        Dim rawAlloc As IntPtr = Marshal.AllocHGlobal(2048)
        Dim alignedAddr As Long = (rawAlloc.ToInt64() + 63L) And Not 63L
        Dim ctxPtr As New IntPtr(alignedAddr)

        Try
            For i As Integer = 0 To 1983 Step 8
                Marshal.WriteInt64(ctxPtr, i, 0L)
            Next
            Marshal.WriteInt32(ctxPtr, &H30, CInt(CONTEXT_FULL_X64))

            If Not GetThreadContext(hThread, ctxPtr) Then
                Return $"GetThreadContext код {Marshal.GetLastWin32Error()}"
            End If

            Dim eFlags As UInteger = ReadUInt32Safe(ctxPtr, &H44)
            Dim rax As ULong = ReadUInt64Safe(ctxPtr, &H78)
            Dim rcx As ULong = ReadUInt64Safe(ctxPtr, &H80)
            Dim rdx As ULong = ReadUInt64Safe(ctxPtr, &H88)
            Dim rbx As ULong = ReadUInt64Safe(ctxPtr, &H90)
            Dim rsp As ULong = ReadUInt64Safe(ctxPtr, &H98)
            Dim rbp As ULong = ReadUInt64Safe(ctxPtr, &HA0)
            Dim rsi As ULong = ReadUInt64Safe(ctxPtr, &HA8)
            Dim rdi As ULong = ReadUInt64Safe(ctxPtr, &HB0)
            Dim rip As ULong = ReadUInt64Safe(ctxPtr, &HF8)

            Return $"RIP={rip:X16} RSP={rsp:X16} RBP={rbp:X16} | RAX={rax:X16} RBX={rbx:X16} RCX={rcx:X16} RDX={rdx:X16} | RSI={rsi:X16} RDI={rdi:X16} EFLAGS={eFlags:X8}"
        Catch ex As Exception
            Return $"Ошибка чтения контекста: {ex.Message}"
        Finally
            Marshal.FreeHGlobal(rawAlloc)
            CloseHandle(hThread)
        End Try
    End Function

    ' === ОПРЕДЕЛЕНИЕ ИМЕНИ ЗАГРУЖАЕМОЙ DLL ===

    <HandleProcessCorruptedStateExceptions>
    Private Function ResolveModuleName(hProcess As IntPtr, hFile As IntPtr, baseAddress As IntPtr) As String
        Try
            If hFile <> IntPtr.Zero Then
                Dim sb As New StringBuilder(512)
                If GetFinalPathNameByHandle(hFile, sb, sb.Capacity, 0) > 0 Then
                    Dim p = sb.ToString().Replace("\\?\", "")
                    If Not String.IsNullOrEmpty(p) Then Return Path.GetFileName(p)
                End If
            End If

            If hProcess <> IntPtr.Zero AndAlso baseAddress <> IntPtr.Zero Then
                Dim sbMapped As New StringBuilder(512)
                If GetMappedFileName(hProcess, baseAddress, sbMapped, sbMapped.Capacity) > 0 Then
                    Dim mapped = sbMapped.ToString()
                    If Not String.IsNullOrEmpty(mapped) Then Return Path.GetFileName(mapped)
                End If
            End If
        Catch
        End Try

        Return "unknown.dll"
    End Function

    <HandleProcessCorruptedStateExceptions>
    Private Function ReadDebugOutputString(hProcess As IntPtr, uPtr As IntPtr) As String
        Try
            Dim ptrSize As Integer = IntPtr.Size
            Dim strPtr As IntPtr = Marshal.ReadIntPtr(uPtr, 0)
            Dim isUnicode As Boolean = (Marshal.ReadInt16(uPtr, ptrSize) <> 0)
            Dim byteLen As UShort = ReadUInt16Safe(uPtr, ptrSize + 2)

            If strPtr = IntPtr.Zero OrElse byteLen = 0 OrElse byteLen > 16384 Then Return String.Empty

            Dim buffer(byteLen - 1) As Byte
            Dim bytesRead As IntPtr = IntPtr.Zero
            If ReadProcessMemory(hProcess, strPtr, buffer, buffer.Length, bytesRead) Then
                Dim rawStr = If(isUnicode, Encoding.Unicode.GetString(buffer), Encoding.Default.GetString(buffer))
                Return rawStr.TrimEnd(ControlChars.NullChar)
            End If
        Catch
        End Try
        Return String.Empty
    End Function

    Private Function GetFriendlyExceptionName(code As UInteger) As String
        Select Case code
            Case EXCEPTION_CLR_MANAGED : Return "CLR_MANAGED_EXCEPTION"
            Case EXCEPTION_ACCESS_VIOLATION : Return "ACCESS_VIOLATION"
            Case EXCEPTION_STACK_OVERFLOW : Return "STACK_OVERFLOW"
            Case EXCEPTION_BREAKPOINT : Return "BREAKPOINT"
            Case Else : Return "SEH_EXCEPTION"
        End Select
    End Function

    Private Function NowTime() As String
        Return DateTime.Now.ToString("HH:mm:ss.fff")
    End Function

End Class
