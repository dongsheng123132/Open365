<#
.SYNOPSIS
    Open365 网络修复引擎 (network engine)
    开源的"断网修复 / LSP修复 / DNS优选"工具。

.DESCRIPTION
    专治 "微信/QQ 能用，浏览器打不开网页" —— 多为 LSP/Winsock 损坏、
    DNS 故障、或被流氓软件偷设代理。

    全部基于 Windows 自带能力 (Get-DnsClient* / netsh / Test-Connection)，
    无后台、无捆绑、无联网上传。

.NOTES
    设计为"CLI 即本地 API"：每个动作都可 -Json 输出结构化结果，
    既供命令行用，也供未来 GUI 调用。
    诊断(Diagnose)只读不改；修复(Repair*)需要管理员权限。
#>

param(
    [Parameter(Position = 0)]
    [ValidateSet('diagnose', 'repair-all', 'repair-winsock', 'repair-tcpip',
                 'flush-dns', 'renew-ip', 'clear-proxy', 'set-dns', 'help')]
    [string]$Action = 'help',

    [switch]$Json,           # 以 JSON 输出结果（给 GUI / 自动化用）
    [switch]$Force,          # 跳过交互确认
    [string]$Dns = '223.5.5.5,114.114.114.114'  # set-dns 用的 DNS（逗号分隔）
)

$ErrorActionPreference = 'Stop'

# -Json 输出要能被 UTF-8 解析：脚本自己钉住输出编码，别依赖调用方的控制台代码页。
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }

# ---------- 工具函数 ----------

function Test-Admin {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $p = New-Object Security.Principal.WindowsPrincipal($id)
    return $p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Require-Admin {
    if (-not (Test-Admin)) {
        throw "此操作需要管理员权限。请右键 PowerShell -> 以管理员身份运行，或用 open365.bat（会自动提权）。"
    }
}

function Write-Step([string]$msg) {
    if (-not $Json) { Write-Host "  $msg" -ForegroundColor Cyan }
}

function Write-Ok([string]$msg) {
    if (-not $Json) { Write-Host "  [OK] $msg" -ForegroundColor Green }
}

function Write-Warn2([string]$msg) {
    if (-not $Json) { Write-Host "  [!] $msg" -ForegroundColor Yellow }
}

# ---------- 诊断（只读，不改任何设置） ----------

# hosts 文件只读体检：数「自定义映射」条数，挑出对主流网站的指向（流氓软件常见劫持面：
# 屏蔽 Windows 更新、劫持首页/激活）。只读、绝不改 hosts；路径作参数便于自测。
function Get-HostsFindings([string]$path) {
    $r = [ordered]@{ entries = 0; suspicious = $false; hits = @() }
    if (-not (Test-Path -LiteralPath $path)) { return $r }
    $major = @('microsoft', 'windowsupdate', 'apple', 'icloud', 'google', 'baidu',
               'qq.com', 'tencent', 'taobao', 'alipay', 'weixin')
    foreach ($line in (Get-Content -LiteralPath $path -ErrorAction SilentlyContinue)) {
        $t = "$line".Trim()
        if (-not $t -or $t.StartsWith('#')) { continue }
        $parts = $t -split '\s+'
        if ($parts.Count -lt 2) { continue }
        $r.entries++
        $ip = $parts[0]
        $hn = ($parts[1..($parts.Count - 1)] -join ' ').ToLower()
        foreach ($m in $major) {
            if ($hn.Contains($m)) { $r.suspicious = $true; $r.hits += "$ip -> $hn"; break }
        }
    }
    return $r
}

function Invoke-Diagnose {
    $result = [ordered]@{
        timestamp   = (Get-Date).ToString('s')
        adapters    = @()
        gateway     = $null
        dns_servers = @()
        proxy       = $null
        tests       = [ordered]@{}
        verdict     = $null      # 给出"病因"判断
        suggestion  = $null      # 建议执行哪个修复
    }

    # 1) 活动网卡 + IP + 网关
    $adapters = Get-NetIPConfiguration | Where-Object { $_.IPv4Address -and $_.NetAdapter.Status -eq 'Up' }
    foreach ($a in $adapters) {
        $result.adapters += [ordered]@{
            name    = $a.InterfaceAlias
            ipv4    = ($a.IPv4Address.IPAddress -join ', ')
            gateway = $a.IPv4DefaultGateway.NextHop
            dns     = ($a.DNSServer | Where-Object { $_.AddressFamily -eq 2 } | ForEach-Object { $_.ServerAddresses } ) -join ', '
        }
    }
    $primary = $adapters | Select-Object -First 1
    $gw = $primary.IPv4DefaultGateway.NextHop
    $result.gateway = $gw
    $result.dns_servers = @($primary.DNSServer | Where-Object { $_.AddressFamily -eq 2 } | ForEach-Object { $_.ServerAddresses })

    # 2) 系统代理状态（流氓软件常在这里下黑手）
    $reg = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings'
    $proxyEnable = (Get-ItemProperty -Path $reg -Name ProxyEnable -ErrorAction SilentlyContinue).ProxyEnable
    $proxyServer = (Get-ItemProperty -Path $reg -Name ProxyServer -ErrorAction SilentlyContinue).ProxyServer
    $result.proxy = [ordered]@{
        enabled = [bool]$proxyEnable
        server  = $proxyServer
    }

    # 3) 三级连通性测试：网关 -> 公共IP -> 域名解析
    function Test-Ping([string]$target) {
        try { return [bool](Test-Connection -ComputerName $target -Count 2 -Quiet -ErrorAction Stop) }
        catch { return $false }
    }
    $t_gateway = if ($gw) { Test-Ping $gw } else { $false }

    # 真实"能否打开网页"测试：用 HTTP 抓微软官方网络探测端点。
    # 比 ping 可靠得多 —— 很多环境/代理拦 ICMP，ping 不通≠没网。
    #
    # 关键：测两次 —— 一次直连(绕过代理)、一次走系统代理。
    # 两者对比才能区分"底层链路坏"和"代理坏"：
    #   直连通 + 走代理不通  => 代理坏了（流氓软件偷设/梯子挂了）
    #   直连不通             => 底层(Winsock/TCPIP/DNS)坏了
    function Test-Web([string]$url, [bool]$useSystemProxy) {
        try {
            $req = [System.Net.HttpWebRequest]::Create($url)
            if ($useSystemProxy) {
                # 用系统默认代理（即注册表里那个）
                $req.Proxy = [System.Net.WebRequest]::GetSystemWebProxy()
            } else {
                $req.Proxy = $null        # 绕过代理，测裸连通
            }
            $req.Timeout = 4000
            $req.Method = 'GET'
            $resp = $req.GetResponse()
            $code = [int]$resp.StatusCode
            $resp.Close()
            return ($code -ge 200 -and $code -lt 400)
        } catch { return $false }
    }
    # DNS 解析单独测（即使 HTTP 失败也能区分是不是 DNS 问题）
    $t_dns = $false
    try {
        $rr = Resolve-DnsName -Name 'www.msftconnecttest.com' -Type A -ErrorAction Stop -QuickTimeout
        $t_dns = [bool]($rr | Where-Object { $_.IPAddress })
    } catch { $t_dns = $false }

    # IP 层：直接连一个公网 IP 的 80 端口（绕过 DNS）
    $t_internet = $false
    try {
        $tcp = New-Object System.Net.Sockets.TcpClient
        $iar = $tcp.BeginConnect('114.114.114.114', 53, $null, $null)
        $t_internet = $iar.AsyncWaitHandle.WaitOne(3000) -and $tcp.Connected
        $tcp.Close()
    } catch { $t_internet = $false }

    # 整条链路测两次：直连 vs 走系统代理
    $url = 'http://www.msftconnecttest.com/connecttest.txt'
    $t_web_direct = Test-Web $url $false           # 绕过代理，测底层链路
    # 只有系统代理开着时才需要测"走代理"；没开代理时两者等价
    if ($result.proxy.enabled -and $result.proxy.server) {
        $t_web_proxy = Test-Web $url $true         # 走系统代理
    } else {
        $t_web_proxy = $t_web_direct
    }
    # "用户实际能否上网" = 系统当前生效路径的结果
    $t_web = if ($result.proxy.enabled -and $result.proxy.server) { $t_web_proxy } else { $t_web_direct }

    $result.tests.gateway_reachable  = $t_gateway
    $result.tests.internet_reachable = $t_internet      # IP 层(TCP)通不通
    $result.tests.dns_works          = $t_dns            # DNS 解析行不行
    $result.tests.web_direct         = $t_web_direct     # 直连能否打开网页
    $result.tests.web_via_proxy      = $t_web_proxy      # 走系统代理能否打开
    $result.tests.web_works          = $t_web            # 用户当前实际能否上网

    # 判断代理是否"可疑"：本地回环代理(127.x)是 Clash/V2Ray 等正常梯子。
    $proxyIsLocal = $result.proxy.server -match '^(127\.|localhost|::1)'

    # 4) 病因判断 + 建议（核心：直连 vs 走代理 的对比）
    # 单个测试站点失败无法确定是协议栈损坏，不自动推荐重置全部网络。
    $result.suggestion = 'none'
    if ($t_web) {
        $result.verdict = '测试网页可以访问。若只有某个应用打不开，请检查该应用的网络设置。'
    } elseif ($result.proxy.enabled -and $t_web_direct -and -not $t_web_proxy) {
        $result.verdict = '直连可以访问测试网页，使用代理时失败。请核对代理是否正在运行。'
        $result.suggestion = 'clear-proxy'
    } elseif ($t_internet -and -not $t_dns) {
        $result.verdict = '未能解析测试域名。先检查 DNS 设置，公司网络请咨询管理员。'
        $result.suggestion = 'set-dns'
    } elseif ($t_dns) {
        $result.verdict = '域名可以解析，但测试网页未响应。请先试用其他网站，暂不建议重置网络。'
    } else {
        $result.verdict = '未能连通测试网站。请检查网线或 Wi-Fi、路由器和网络登录状态。'
    }

    # 附加只读体检：hosts 是否被改（不改变上面的病因判断，只在结论后追加提醒）
    $result.hosts = Get-HostsFindings "$env:WINDIR\System32\drivers\etc\hosts"
    if ($result.hosts.suspicious) {
        $result.verdict += "  ⚠ 另外：系统 hosts 文件里有对主流网站的自定义指向（$($result.hosts.hits.Count) 条）——请核对是否符合预期。"
    }

    return $result
}

function Show-Diagnose($r) {
    Write-Host ""
    Write-Host "  ========== 网络体检报告 ==========" -ForegroundColor White
    Write-Host ""
    foreach ($a in $r.adapters) {
        Write-Host "  网卡: $($a.name)"
        Write-Host "    IPv4   : $($a.ipv4)"
        Write-Host "    网关   : $($a.gateway)"
        Write-Host "    DNS    : $($a.dns)"
    }
    Write-Host ""
    Write-Host "  系统代理: " -NoNewline
    if ($r.proxy.enabled) { Write-Host "已开启 -> $($r.proxy.server)" -ForegroundColor Yellow }
    else { Write-Host "未开启 (正常)" -ForegroundColor Green }
    Write-Host ""
    Write-Host "  连通性测试:"
    function mark($b) { if ($b) { "通  ✓" } else { "不通 ✗" } }
    Write-Host "    [1] 网关可达      : $(mark $r.tests.gateway_reachable)"
    Write-Host "    [2] 外网 IP 可达  : $(mark $r.tests.internet_reachable)"
    Write-Host "    [3] DNS 域名解析  : $(mark $r.tests.dns_works)"
    Write-Host "    [4] 网页能否打开  : $(mark $r.tests.web_works)"
    Write-Host ""
    Write-Host "  诊断结论:" -ForegroundColor White
    Write-Host "    $($r.verdict)" -ForegroundColor Yellow
    if ($r.suggestion -ne 'none') {
        Write-Host ""
        Write-Host "  建议执行: open365 network $($r.suggestion)" -ForegroundColor Cyan
    }
    Write-Host ""
}

# ---------- 修复动作（需要管理员） ----------

function Repair-Winsock {
    Require-Admin
    Write-Step "重置 Winsock (LSP)..."
    netsh winsock reset | Out-Null
    Write-Ok "Winsock 已重置（重启后生效）"
}

function Repair-TcpIp {
    Require-Admin
    Write-Step "重置 TCP/IP 协议栈..."
    netsh int ip reset | Out-Null
    Write-Ok "TCP/IP 已重置（重启后生效）"
}

function Flush-Dns {
    Write-Step "清空 DNS 缓存..."
    Clear-DnsClientCache
    Write-Ok "DNS 缓存已清空"
}

function Renew-Ip {
    Require-Admin
    Write-Step "释放并重新获取 IP..."
    ipconfig /release | Out-Null
    ipconfig /renew | Out-Null
    Write-Ok "IP 已重新获取"
}

function Clear-Proxy {
    # 关闭用户代理(改 HKCU)不需要管理员；只有 WinHTTP 那步需要。
    Write-Step "关闭 IE/系统局域网代理（流氓软件最爱在这下手）..."
    $reg = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings'
    Set-ItemProperty -Path $reg -Name ProxyEnable -Value 0 -Type DWord
    Set-ItemProperty -Path $reg -Name ProxyServer -Value '' -Type String -ErrorAction SilentlyContinue
    Write-Ok "用户代理已关闭"

    Write-Step "清除 WinHTTP 系统代理..."
    if (Test-Admin) {
        netsh winhttp reset proxy | Out-Null
        Write-Ok "WinHTTP 代理已清除"
    } else {
        Write-Warn2 "WinHTTP 代理需要管理员权限才能清除（已跳过）。如仍有问题，请以管理员身份重跑。"
    }
}

function Set-Dns {
    Require-Admin
    $servers = $Dns -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ }
    Write-Step "把活动网卡 DNS 设为: $($servers -join ', ')"
    $adapters = Get-NetAdapter | Where-Object { $_.Status -eq 'Up' }
    foreach ($a in $adapters) {
        try {
            Set-DnsClientServerAddress -InterfaceIndex $a.ifIndex -ServerAddresses $servers
            Write-Ok "已设置网卡: $($a.Name)"
        } catch {
            Write-Warn2 "网卡 $($a.Name) 设置失败: $($_.Exception.Message)"
        }
    }
    Clear-DnsClientCache
    Write-Ok "DNS 已切换并清空缓存"
}

function Repair-All {
    Require-Admin
    if (-not $Json) {
        Write-Host ""
        Write-Host "  ========== 一键全修复 ==========" -ForegroundColor White
        Write-Host ""
    }
    Repair-Winsock
    Repair-TcpIp
    Flush-Dns
    Renew-Ip
    Clear-Proxy
    if (-not $Json) {
        Write-Host ""
        Write-Host "  全部完成！请【重启电脑】后再试浏览器。" -ForegroundColor Green
        Write-Host "  （Winsock/TCP-IP 重置必须重启才生效）" -ForegroundColor Yellow
        Write-Host ""
    }
}

# ---------- 入口分发 ----------

$output = $null
switch ($Action) {
    'diagnose' {
        $r = Invoke-Diagnose
        if ($Json) { $output = $r } else { Show-Diagnose $r }
    }
    'repair-all'     { Repair-All;     $output = @{ ok = $true; action = 'repair-all'; reboot_required = $true } }
    'repair-winsock' { Repair-Winsock; $output = @{ ok = $true; action = 'repair-winsock'; reboot_required = $true } }
    'repair-tcpip'   { Repair-TcpIp;   $output = @{ ok = $true; action = 'repair-tcpip'; reboot_required = $true } }
    'flush-dns'      { Flush-Dns;      $output = @{ ok = $true; action = 'flush-dns' } }
    'renew-ip'       { Renew-Ip;       $output = @{ ok = $true; action = 'renew-ip' } }
    'clear-proxy'    { Clear-Proxy;    $output = @{ ok = $true; action = 'clear-proxy' } }
    'set-dns'        { Set-Dns;        $output = @{ ok = $true; action = 'set-dns'; dns = $Dns } }
    'help' {
        Write-Host @"
Open365 网络修复引擎

用法: network.ps1 <action> [-Json] [-Force] [-Dns "1.1.1.1,8.8.8.8"]

诊断 (只读，不改设置):
  diagnose        网络体检 + 自动判断病因 + 给出建议

修复 (需要管理员):
  repair-all      一键全修复 (winsock+tcpip+dns+ip+proxy)
  repair-winsock  只重置 Winsock/LSP
  repair-tcpip    只重置 TCP/IP
  flush-dns       只清 DNS 缓存
  renew-ip        重新获取 IP
  clear-proxy     清除被流氓软件设的代理
  set-dns         切换为公共 DNS (默认 223.5.5.5,114.114.114.114)

加 -Json 可输出结构化结果，供 GUI / 自动化调用。
"@
    }
}

if ($Json -and $output) {
    $output | ConvertTo-Json -Depth 6 -Compress
}
