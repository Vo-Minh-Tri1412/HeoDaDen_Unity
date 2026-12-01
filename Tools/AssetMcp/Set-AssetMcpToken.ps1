param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('Sketchfab', 'BlendSwap')]
    [string] $Provider,
    [switch] $Dialog
)

$ErrorActionPreference = 'Stop'
if ($Provider -eq 'Sketchfab') {
    $assetMcpVariable = 'SKETCHFAB_API_KEY'
    $assetMcpEndpoint = 'https://api.sketchfab.com/v3/me'
    $assetMcpAuthPrefix = 'Token '
    $assetMcpSettings = 'https://sketchfab.com/settings/password'
} else {
    $assetMcpVariable = 'BLENDSWAP_API_KEY'
    $assetMcpEndpoint = 'https://blendswap.com/api/v1/me'
    $assetMcpAuthPrefix = 'Bearer '
    $assetMcpSettings = 'https://blendswap.com/dashboard/api'
}

function Save-AssetMcpToken([string] $Token) {
    $Token = $Token.Trim()
    if ([string]::IsNullOrWhiteSpace($Token) -or $Token -match '\s') {
        throw 'Enter a nonempty API token without whitespace.'
    }
    try {
        $null = Invoke-RestMethod -Uri $assetMcpEndpoint -Headers @{
            Authorization = $assetMcpAuthPrefix + $Token
        } -TimeoutSec 30
    } catch {
        # Never print HTTP exception details: they may contain request credentials.
        throw 'Token verification failed. Check the token and your network connection; the existing token was preserved.'
    }
    [Environment]::SetEnvironmentVariable($assetMcpVariable, $Token, 'User')
    [Environment]::SetEnvironmentVariable($assetMcpVariable, $Token, 'Process')
}

if ($Dialog) {
    Add-Type -AssemblyName PresentationFramework
    $assetMcpWindow = New-Object Windows.Window
    $assetMcpWindow.Title = $Provider + ' MCP - API token'
    $assetMcpWindow.Width = 580
    $assetMcpWindow.Height = 290
    $assetMcpWindow.ResizeMode = 'NoResize'
    $assetMcpWindow.WindowStartupLocation = 'CenterScreen'
    $assetMcpWindow.Topmost = $true
    $assetMcpPanel = New-Object Windows.Controls.StackPanel
    $assetMcpPanel.Margin = '20'
    $assetMcpWindow.Content = $assetMcpPanel
    $assetMcpLabel = New-Object Windows.Controls.TextBlock
    $assetMcpLabel.Text = 'Paste your API token below. It is validated and saved outside the project in your Windows user environment. Do not paste it into chat.'
    $assetMcpLabel.TextWrapping = 'Wrap'
    $null = $assetMcpPanel.Children.Add($assetMcpLabel)
    $assetMcpLink = New-Object Windows.Controls.Button
    $assetMcpLink.Content = 'Open ' + $Provider + ' API settings'
    $assetMcpLink.Margin = '0,12,0,8'
    $assetMcpLink.Add_Click({ Start-Process $assetMcpSettings })
    $null = $assetMcpPanel.Children.Add($assetMcpLink)
    $assetMcpPassword = New-Object Windows.Controls.PasswordBox
    $assetMcpPassword.Height = 30
    $null = $assetMcpPanel.Children.Add($assetMcpPassword)
    $assetMcpStatus = New-Object Windows.Controls.TextBlock
    $assetMcpStatus.Margin = '0,8,0,8'
    $assetMcpStatus.TextWrapping = 'Wrap'
    $null = $assetMcpPanel.Children.Add($assetMcpStatus)
    $assetMcpSave = New-Object Windows.Controls.Button
    $assetMcpSave.Content = 'Verify and save token'
    $assetMcpSave.Height = 30
    $assetMcpSave.Add_Click({
        try {
            $assetMcpStatus.Text = 'Verifying token...'
            Save-AssetMcpToken $assetMcpPassword.Password
            $assetMcpPassword.Clear()
            $assetMcpWindow.DialogResult = $true
        } catch {
            $assetMcpStatus.Text = $_.Exception.Message
        }
    })
    $null = $assetMcpPanel.Children.Add($assetMcpSave)
    if ($assetMcpWindow.ShowDialog() -ne $true) {
        Write-Host 'No token changed.'
        exit 2
    }
} else {
    Write-Host ('Get your API token at ' + $assetMcpSettings)
    $assetMcpSecureToken = Read-Host ('Paste ' + $Provider + ' API token (hidden)') -AsSecureString
    $assetMcpPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($assetMcpSecureToken)
    try {
        Save-AssetMcpToken ([Runtime.InteropServices.Marshal]::PtrToStringBSTR($assetMcpPointer))
    } finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($assetMcpPointer)
        $assetMcpSecureToken.Dispose()
    }
}
Write-Host ($Provider + ' token verified and saved. Restart Codex to load the new MCP configuration.')
