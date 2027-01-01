<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class Form1
    Inherits System.Windows.Forms.Form

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.components = New System.ComponentModel.Container()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(Form1))
        Me.PanelTitleBar = New System.Windows.Forms.Panel()
        Me.picAppIcon = New System.Windows.Forms.PictureBox()
        Me.PanelTabs = New System.Windows.Forms.Panel()
        Me.btnNewTab = New System.Windows.Forms.Button()
        Me.btnMenu = New System.Windows.Forms.Button()
        Me.btnMinimize = New System.Windows.Forms.Button()
        Me.btnMaximize = New System.Windows.Forms.Button()
        Me.btnClose = New System.Windows.Forms.Button()
        Me.PanelContent = New System.Windows.Forms.Panel()
        Me.PanelStatusBar = New System.Windows.Forms.Panel()
        Me.lblStatusCursor = New System.Windows.Forms.Label()
        Me.lblStatusEncoding = New System.Windows.Forms.Label()
        Me.lblStatusMemory = New System.Windows.Forms.Label()
        Me.PanelMenu = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnMenuItem1 = New System.Windows.Forms.Button()
        Me.btnMenuOpen = New System.Windows.Forms.Button()
        Me.btnMenuSave = New System.Windows.Forms.Button()
        Me.btnMenuItem2 = New System.Windows.Forms.Button()
        Me.btnMenuExit = New System.Windows.Forms.Button()
        Me.picMenuLogo = New System.Windows.Forms.PictureBox()
        Me.MenuTimer = New System.Windows.Forms.Timer(Me.components)
        Me.PanelTitleBar.SuspendLayout()
        CType(Me.picAppIcon, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.PanelStatusBar.SuspendLayout()
        Me.PanelMenu.SuspendLayout()
        CType(Me.picMenuLogo, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'PanelTitleBar
        '
        Me.PanelTitleBar.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.PanelTitleBar.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(37, Byte), Integer), CType(CType(38, Byte), Integer))
        Me.PanelTitleBar.Controls.Add(Me.picAppIcon)
        Me.PanelTitleBar.Controls.Add(Me.PanelTabs)
        Me.PanelTitleBar.Controls.Add(Me.btnNewTab)
        Me.PanelTitleBar.Controls.Add(Me.btnMenu)
        Me.PanelTitleBar.Controls.Add(Me.btnMinimize)
        Me.PanelTitleBar.Controls.Add(Me.btnMaximize)
        Me.PanelTitleBar.Controls.Add(Me.btnClose)
        Me.PanelTitleBar.Location = New System.Drawing.Point(0, 0)
        Me.PanelTitleBar.Name = "PanelTitleBar"
        Me.PanelTitleBar.Size = New System.Drawing.Size(1273, 36)
        Me.PanelTitleBar.TabIndex = 0
        '
        'picAppIcon
        '
        Me.picAppIcon.BackColor = System.Drawing.Color.Transparent
        Me.picAppIcon.Location = New System.Drawing.Point(2, 2)
        Me.picAppIcon.Name = "picAppIcon"
        Me.picAppIcon.Size = New System.Drawing.Size(32, 32)
        Me.picAppIcon.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom
        Me.picAppIcon.TabIndex = 6
        Me.picAppIcon.TabStop = False
        '
        'PanelTabs
        '
        Me.PanelTabs.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.PanelTabs.BackColor = System.Drawing.Color.Transparent
        Me.PanelTabs.Location = New System.Drawing.Point(84, 3)
        Me.PanelTabs.Name = "PanelTabs"
        Me.PanelTabs.Size = New System.Drawing.Size(1017, 32)
        Me.PanelTabs.TabIndex = 4
        '
        'btnNewTab
        '
        Me.btnNewTab.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btnNewTab.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnNewTab.FlatAppearance.BorderSize = 0
        Me.btnNewTab.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(CType(CType(60, Byte), Integer), CType(CType(60, Byte), Integer), CType(CType(65, Byte), Integer))
        Me.btnNewTab.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnNewTab.Font = New System.Drawing.Font("Segoe UI", 11.0!, System.Drawing.FontStyle.Bold)
        Me.btnNewTab.ForeColor = System.Drawing.Color.Silver
        Me.btnNewTab.Location = New System.Drawing.Point(1105, 4)
        Me.btnNewTab.Name = "btnNewTab"
        Me.btnNewTab.Size = New System.Drawing.Size(28, 28)
        Me.btnNewTab.TabIndex = 5
        Me.btnNewTab.Text = "+"
        Me.btnNewTab.UseVisualStyleBackColor = True
        '
        'btnMenu
        '
        Me.btnMenu.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnMenu.FlatAppearance.BorderSize = 0
        Me.btnMenu.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(CType(CType(60, Byte), Integer), CType(CType(60, Byte), Integer), CType(CType(65, Byte), Integer))
        Me.btnMenu.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnMenu.Font = New System.Drawing.Font("Segoe UI Symbol", 12.0!)
        Me.btnMenu.ForeColor = System.Drawing.Color.White
        Me.btnMenu.Location = New System.Drawing.Point(36, 0)
        Me.btnMenu.Name = "btnMenu"
        Me.btnMenu.Size = New System.Drawing.Size(45, 35)
        Me.btnMenu.TabIndex = 0
        Me.btnMenu.Text = "☰"
        Me.btnMenu.UseVisualStyleBackColor = True
        '
        'btnMinimize
        '
        Me.btnMinimize.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btnMinimize.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnMinimize.FlatAppearance.BorderSize = 0
        Me.btnMinimize.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(CType(CType(60, Byte), Integer), CType(CType(60, Byte), Integer), CType(CType(65, Byte), Integer))
        Me.btnMinimize.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnMinimize.Font = New System.Drawing.Font("Segoe UI", 10.0!, System.Drawing.FontStyle.Bold)
        Me.btnMinimize.ForeColor = System.Drawing.Color.White
        Me.btnMinimize.Location = New System.Drawing.Point(1138, 0)
        Me.btnMinimize.Name = "btnMinimize"
        Me.btnMinimize.Size = New System.Drawing.Size(45, 35)
        Me.btnMinimize.TabIndex = 1
        Me.btnMinimize.Text = "—"
        Me.btnMinimize.UseVisualStyleBackColor = True
        '
        'btnMaximize
        '
        Me.btnMaximize.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btnMaximize.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnMaximize.FlatAppearance.BorderSize = 0
        Me.btnMaximize.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(CType(CType(60, Byte), Integer), CType(CType(60, Byte), Integer), CType(CType(65, Byte), Integer))
        Me.btnMaximize.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnMaximize.Font = New System.Drawing.Font("Segoe UI Symbol", 10.0!)
        Me.btnMaximize.ForeColor = System.Drawing.Color.White
        Me.btnMaximize.Location = New System.Drawing.Point(1183, 0)
        Me.btnMaximize.Name = "btnMaximize"
        Me.btnMaximize.Size = New System.Drawing.Size(45, 35)
        Me.btnMaximize.TabIndex = 2
        Me.btnMaximize.Text = "▢"
        Me.btnMaximize.UseVisualStyleBackColor = True
        '
        'btnClose
        '
        Me.btnClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btnClose.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnClose.FlatAppearance.BorderSize = 0
        Me.btnClose.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Crimson
        Me.btnClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnClose.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.btnClose.ForeColor = System.Drawing.Color.White
        Me.btnClose.Location = New System.Drawing.Point(1228, 0)
        Me.btnClose.Name = "btnClose"
        Me.btnClose.Size = New System.Drawing.Size(45, 35)
        Me.btnClose.TabIndex = 3
        Me.btnClose.Text = "✕"
        Me.btnClose.UseVisualStyleBackColor = True
        '
        'PanelContent
        '
        Me.PanelContent.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.PanelContent.BackColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(30, Byte), Integer), CType(CType(30, Byte), Integer))
        Me.PanelContent.Location = New System.Drawing.Point(0, 36)
        Me.PanelContent.Name = "PanelContent"
        Me.PanelContent.Size = New System.Drawing.Size(1273, 539)
        Me.PanelContent.TabIndex = 2
        '
        'PanelStatusBar
        '
        Me.PanelStatusBar.Anchor = CType(((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.PanelStatusBar.BackColor = System.Drawing.Color.FromArgb(CType(CType(0, Byte), Integer), CType(CType(122, Byte), Integer), CType(CType(204, Byte), Integer))
        Me.PanelStatusBar.Controls.Add(Me.lblStatusCursor)
        Me.PanelStatusBar.Controls.Add(Me.lblStatusEncoding)
        Me.PanelStatusBar.Controls.Add(Me.lblStatusMemory)
        Me.PanelStatusBar.Location = New System.Drawing.Point(0, 575)
        Me.PanelStatusBar.Name = "PanelStatusBar"
        Me.PanelStatusBar.Size = New System.Drawing.Size(1273, 24)
        Me.PanelStatusBar.TabIndex = 3
        '
        'lblStatusCursor
        '
        Me.lblStatusCursor.Font = New System.Drawing.Font("Segoe UI", 8.5!)
        Me.lblStatusCursor.ForeColor = System.Drawing.Color.White
        Me.lblStatusCursor.Location = New System.Drawing.Point(12, 0)
        Me.lblStatusCursor.Name = "lblStatusCursor"
        Me.lblStatusCursor.Size = New System.Drawing.Size(180, 24)
        Me.lblStatusCursor.TabIndex = 0
        Me.lblStatusCursor.Text = "Стр: 1, Стлб: 1"
        Me.lblStatusCursor.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        '
        'lblStatusEncoding
        '
        Me.lblStatusEncoding.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lblStatusEncoding.Font = New System.Drawing.Font("Segoe UI", 8.5!)
        Me.lblStatusEncoding.ForeColor = System.Drawing.Color.White
        Me.lblStatusEncoding.Location = New System.Drawing.Point(1183, 0)
        Me.lblStatusEncoding.Name = "lblStatusEncoding"
        Me.lblStatusEncoding.Size = New System.Drawing.Size(78, 24)
        Me.lblStatusEncoding.TabIndex = 2
        Me.lblStatusEncoding.Text = "UTF-8"
        Me.lblStatusEncoding.TextAlign = System.Drawing.ContentAlignment.MiddleRight
        '
        'lblStatusMemory
        '
        Me.lblStatusMemory.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lblStatusMemory.Font = New System.Drawing.Font("Segoe UI", 8.5!)
        Me.lblStatusMemory.ForeColor = System.Drawing.Color.White
        Me.lblStatusMemory.Location = New System.Drawing.Point(1033, 0)
        Me.lblStatusMemory.Name = "lblStatusMemory"
        Me.lblStatusMemory.Size = New System.Drawing.Size(140, 24)
        Me.lblStatusMemory.TabIndex = 1
        Me.lblStatusMemory.Text = "Буфер: 1.00 МБ"
        Me.lblStatusMemory.TextAlign = System.Drawing.ContentAlignment.MiddleRight
        '
        'PanelMenu
        '
        Me.PanelMenu.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.PanelMenu.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(37, Byte), Integer), CType(CType(38, Byte), Integer))
        Me.PanelMenu.Controls.Add(Me.btnMenuItem1)
        Me.PanelMenu.Controls.Add(Me.btnMenuOpen)
        Me.PanelMenu.Controls.Add(Me.btnMenuSave)
        Me.PanelMenu.Controls.Add(Me.btnMenuItem2)
        Me.PanelMenu.Controls.Add(Me.btnMenuExit)
        Me.PanelMenu.Controls.Add(Me.picMenuLogo)
        Me.PanelMenu.FlowDirection = System.Windows.Forms.FlowDirection.TopDown
        Me.PanelMenu.Location = New System.Drawing.Point(0, 36)
        Me.PanelMenu.Name = "PanelMenu"
        Me.PanelMenu.Padding = New System.Windows.Forms.Padding(0, 8, 0, 0)
        Me.PanelMenu.Size = New System.Drawing.Size(200, 539)
        Me.PanelMenu.TabIndex = 1
        Me.PanelMenu.WrapContents = False
        '
        'btnMenuItem1
        '
        Me.btnMenuItem1.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnMenuItem1.FlatAppearance.BorderSize = 0
        Me.btnMenuItem1.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(CType(CType(60, Byte), Integer), CType(CType(60, Byte), Integer), CType(CType(65, Byte), Integer))
        Me.btnMenuItem1.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnMenuItem1.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.btnMenuItem1.ForeColor = System.Drawing.Color.White
        Me.btnMenuItem1.Location = New System.Drawing.Point(0, 8)
        Me.btnMenuItem1.Margin = New System.Windows.Forms.Padding(0)
        Me.btnMenuItem1.Name = "btnMenuItem1"
        Me.btnMenuItem1.Padding = New System.Windows.Forms.Padding(16, 0, 0, 0)
        Me.btnMenuItem1.Size = New System.Drawing.Size(200, 42)
        Me.btnMenuItem1.TabIndex = 0
        Me.btnMenuItem1.Text = "Новый файл"
        Me.btnMenuItem1.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnMenuItem1.UseVisualStyleBackColor = True
        '
        'btnMenuOpen
        '
        Me.btnMenuOpen.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnMenuOpen.FlatAppearance.BorderSize = 0
        Me.btnMenuOpen.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(CType(CType(60, Byte), Integer), CType(CType(60, Byte), Integer), CType(CType(65, Byte), Integer))
        Me.btnMenuOpen.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnMenuOpen.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.btnMenuOpen.ForeColor = System.Drawing.Color.White
        Me.btnMenuOpen.Location = New System.Drawing.Point(0, 50)
        Me.btnMenuOpen.Margin = New System.Windows.Forms.Padding(0)
        Me.btnMenuOpen.Name = "btnMenuOpen"
        Me.btnMenuOpen.Padding = New System.Windows.Forms.Padding(16, 0, 0, 0)
        Me.btnMenuOpen.Size = New System.Drawing.Size(200, 42)
        Me.btnMenuOpen.TabIndex = 1
        Me.btnMenuOpen.Text = "Открыть файл..."
        Me.btnMenuOpen.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnMenuOpen.UseVisualStyleBackColor = True
        '
        'btnMenuSave
        '
        Me.btnMenuSave.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnMenuSave.FlatAppearance.BorderSize = 0
        Me.btnMenuSave.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(CType(CType(60, Byte), Integer), CType(CType(60, Byte), Integer), CType(CType(65, Byte), Integer))
        Me.btnMenuSave.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnMenuSave.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.btnMenuSave.ForeColor = System.Drawing.Color.White
        Me.btnMenuSave.Location = New System.Drawing.Point(0, 92)
        Me.btnMenuSave.Margin = New System.Windows.Forms.Padding(0)
        Me.btnMenuSave.Name = "btnMenuSave"
        Me.btnMenuSave.Padding = New System.Windows.Forms.Padding(16, 0, 0, 0)
        Me.btnMenuSave.Size = New System.Drawing.Size(200, 42)
        Me.btnMenuSave.TabIndex = 2
        Me.btnMenuSave.Text = "Сохранить файл"
        Me.btnMenuSave.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnMenuSave.UseVisualStyleBackColor = True
        '
        'btnMenuItem2
        '
        Me.btnMenuItem2.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnMenuItem2.FlatAppearance.BorderSize = 0
        Me.btnMenuItem2.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(CType(CType(60, Byte), Integer), CType(CType(60, Byte), Integer), CType(CType(65, Byte), Integer))
        Me.btnMenuItem2.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnMenuItem2.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.btnMenuItem2.ForeColor = System.Drawing.Color.White
        Me.btnMenuItem2.Location = New System.Drawing.Point(0, 134)
        Me.btnMenuItem2.Margin = New System.Windows.Forms.Padding(0)
        Me.btnMenuItem2.Name = "btnMenuItem2"
        Me.btnMenuItem2.Padding = New System.Windows.Forms.Padding(16, 0, 0, 0)
        Me.btnMenuItem2.Size = New System.Drawing.Size(200, 42)
        Me.btnMenuItem2.TabIndex = 3
        Me.btnMenuItem2.Text = "Настройки"
        Me.btnMenuItem2.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnMenuItem2.UseVisualStyleBackColor = True
        '
        'btnMenuExit
        '
        Me.btnMenuExit.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnMenuExit.FlatAppearance.BorderSize = 0
        Me.btnMenuExit.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Crimson
        Me.btnMenuExit.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnMenuExit.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.btnMenuExit.ForeColor = System.Drawing.Color.White
        Me.btnMenuExit.Location = New System.Drawing.Point(0, 176)
        Me.btnMenuExit.Margin = New System.Windows.Forms.Padding(0)
        Me.btnMenuExit.Name = "btnMenuExit"
        Me.btnMenuExit.Padding = New System.Windows.Forms.Padding(16, 0, 0, 0)
        Me.btnMenuExit.Size = New System.Drawing.Size(200, 42)
        Me.btnMenuExit.TabIndex = 4
        Me.btnMenuExit.Text = "Выход"
        Me.btnMenuExit.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnMenuExit.UseVisualStyleBackColor = True
        '
        'picMenuLogo
        '
        Me.picMenuLogo.BackColor = System.Drawing.Color.Transparent
        Me.picMenuLogo.Location = New System.Drawing.Point(0, 218)
        Me.picMenuLogo.Margin = New System.Windows.Forms.Padding(0)
        Me.picMenuLogo.Name = "picMenuLogo"
        Me.picMenuLogo.Size = New System.Drawing.Size(199, 140)
        Me.picMenuLogo.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom
        Me.picMenuLogo.TabIndex = 5
        Me.picMenuLogo.TabStop = False
        '
        'MenuTimer
        '
        Me.MenuTimer.Interval = 48
        '
        'Form1
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(30, Byte), Integer), CType(CType(30, Byte), Integer))
        Me.ClientSize = New System.Drawing.Size(1273, 599)
        Me.Controls.Add(Me.PanelMenu)
        Me.Controls.Add(Me.PanelContent)
        Me.Controls.Add(Me.PanelStatusBar)
        Me.Controls.Add(Me.PanelTitleBar)
        Me.DoubleBuffered = True
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.Name = "Form1"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "BSLite"
        Me.PanelTitleBar.ResumeLayout(False)
        CType(Me.picAppIcon, System.ComponentModel.ISupportInitialize).EndInit()
        Me.PanelStatusBar.ResumeLayout(False)
        Me.PanelMenu.ResumeLayout(False)
        CType(Me.picMenuLogo, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents PanelTitleBar As Panel
    Friend WithEvents picAppIcon As PictureBox
    Friend WithEvents btnMenu As Button
    Friend WithEvents PanelTabs As Panel
    Friend WithEvents btnNewTab As Button
    Friend WithEvents btnMinimize As Button
    Friend WithEvents btnMaximize As Button
    Friend WithEvents btnClose As Button
    Friend WithEvents PanelContent As Panel
    Friend WithEvents PanelStatusBar As Panel
    Friend WithEvents lblStatusCursor As Label
    Friend WithEvents lblStatusEncoding As Label
    Friend WithEvents lblStatusMemory As Label
    Friend WithEvents PanelMenu As FlowLayoutPanel
    Friend WithEvents btnMenuItem1 As Button
    Friend WithEvents btnMenuOpen As Button
    Friend WithEvents btnMenuSave As Button
    Friend WithEvents btnMenuItem2 As Button
    Friend WithEvents btnMenuExit As Button
    Friend WithEvents picMenuLogo As PictureBox
    Friend WithEvents MenuTimer As Timer
End Class
