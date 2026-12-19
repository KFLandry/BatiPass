function Copy-BatiPassPassword {
    param([Parameter(Mandatory)][string] $Value)

    # La copie doit subsister après la fermeture du processus PowerShell.
    if ([Threading.Thread]::CurrentThread.GetApartmentState() -eq 'STA') {
        Add-Type -AssemblyName System.Windows.Forms
        [Windows.Forms.Clipboard]::SetDataObject($Value, $true, 10, 100)
        $copied = [Windows.Forms.Clipboard]::GetText()
    }
    else {
        Set-Clipboard -Value $Value
        $copied = Get-Clipboard -Raw
    }
    if ($copied -cne $Value) {
        throw 'Copie non confirmée. Sélectionnez le texte dans la fenêtre des comptes.'
    }
}

function Show-BatiPassAccounts {
    param(
        [string] $Title,
        [string[]] $Names,
        [hashtable] $Values
    )
    Add-Type -AssemblyName System.Windows.Forms
    $window = New-Object System.Windows.Forms.Form
    $window.Text = $Title
    $window.StartPosition = 'CenterScreen'
    $window.FormBorderStyle = 'FixedDialog'
    $window.MaximizeBox = $false
    $window.ClientSize = [Drawing.Size]::new(700, (60 + 44 * $Names.Count))
    $window.Font = [Drawing.Font]::new('Segoe UI', 10)
    try {
        $hint = New-Object System.Windows.Forms.Label
        $hint.SetBounds(18, 12, 664, 25)
        $hint.Text = 'Choisissez Copier, ou sélectionnez un mot de passe puis faites Ctrl+C.'
        $window.Controls.Add($hint)
        $y = 48
        foreach ($name in $Names) {
            $account = $values[$name]
            if ($account -isnot [pscredential] -or !$account.Password.Length) {
                throw "Compte indisponible pour $name dans ce profil Windows."
            }
            $label = New-Object System.Windows.Forms.Label
            $label.SetBounds(18, $y + 3, 85, 25)
            $label.Text = $name
            $field = New-Object System.Windows.Forms.TextBox
            $field.SetBounds(105, $y, 485, 30)
            $field.ReadOnly = $true
            $field.Font = [Drawing.Font]::new('Consolas', 11)
            $field.Text = $account.GetNetworkCredential().Password
            $field.Add_Click({ $this.SelectAll() })
            $button = New-Object System.Windows.Forms.Button
            $button.Text = 'Copier'
            $button.SetBounds(598, $y - 2, 84, 30)
            $button.Tag = $field
            $field.Tag = $name
            $button.Add_Click({
                $source = $this.Tag
                try {
                    Copy-BatiPassPassword -Value $source.Text
                    $hint.Text = "Copie vérifiée pour $($source.Tag). Collez dans le champ Mot de passe avec Ctrl+V."
                }
                catch {
                    $source.Focus() | Out-Null
                    $source.SelectAll()
                    $hint.Text = 'Copie impossible. Le texte est sélectionné. Faites Ctrl+C ou saisissez-le manuellement.'
                }
            })
            $window.Controls.AddRange(@($label, $field, $button))
            $y += 44
        }
        [void]$window.ShowDialog()
    }
    finally {
        $window.Dispose()
    }
}
