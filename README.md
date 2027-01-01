# BSLite 1.0

Лёгкая и быстрая среда разработки (IDE) для языка **Visual Basic .NET**, построенная на базе компилятора **Roslyn**.

## Основные возможности

* **Редактор кода с подсветкой синтаксиса** — поддержка вкладок, нумерации строк, отображение текущей позиции курсора (строка, столбец), кодировки (UTF-8) и объёма используемой памяти.
* **Подсказки по типам и символам (IntelliSense)** — всплывающая информация при наведении на типы, пространства имён и методы (`mscorlib` и др.).
* **Быстрая сборка и запуск** — компиляция проекта в один клик с помощью встроенной интеграции с **Roslyn** без необходимости развёртывать тяжёлые IDE.
* **Инструменты диагностики и отладки:**
  * **Список ошибок** — отслеживание синтаксических и компиляционных ошибок в реальном времени.
  * **Вывод** — лог процесса сборки, путь к скомпилированному `.exe` файлу и статус запуска программы.
  * **Отладка (Win32 / CLR)** — мониторинг событий выполнения, потоков (`EXIT_THREAD`), процессов (`EXIT_PROCESS`) и кодов возврата.
* **Работа с файлами и проектами** — удобное боковое меню (создание, открытие, сохранение файлов, настройки среды) и панель обозревателя.

## Пример поддерживаемого кода

Среда поддерживает стандартные библиотеки .NET (`System`, `System.Windows.Forms`, `System.Collections.Generic`), а также прямой вызов нативных функций Windows API через `DllImport` (`user32.dll`, `kernel32.dll`):

```vbnet
Imports System
Imports System.Text
Imports System.Collections.Generic
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Module AsNewWinApi
    <DllImport("kernel32.dll")>
    Public Function Beep(ByVal freq As Integer, ByVal duration As Integer) As Boolean
    End Function

    Sub Main()
        Dim sb As New StringBuilder("Всё создано через As New!")
        Beep(523, 150)
        MessageBox.Show(sb.ToString(), "Работает без правки IDE!")
    End Sub
End Module
```
